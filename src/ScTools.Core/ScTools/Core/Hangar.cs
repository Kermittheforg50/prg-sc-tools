using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ScTools.Core;

public static class Hangar
{
	private sealed class Extra
	{
		public string Name;

		public JsonElement? Ship;

		public List<string> LoanerFrom = new List<string>();

		public List<string> IncludedFrom = new List<string>();

		public List<string> Notes = new List<string>();
	}

	public static readonly string[] ManualGroups = new string[4] { "ingame", "wikelo", "exec", "pledged" };

	public static readonly string[] GroupOrder = new string[9] { "pledged", "flight", "concept", "unknown", "extras", "fyingame", "ingame", "wikelo", "exec" };

	public static readonly Dictionary<string, string> GroupLabels = new Dictionary<string, string>
	{
		{ "flight", "Flight ready" },
		{ "concept", "Concept (not flyable yet)" },
		{ "unknown", "Status not listed" },
		{ "extras", "Loaners and included craft" },
		{ "fyingame", "In game (from FleetYards)" },
		{ "ingame", "Bought in game (aUEC)" },
		{ "wikelo", "Wikelo" },
		{ "exec", "Exec Hangar" },
		{ "pledged", "Pledged" }
	};

	public const int MaxManual = 500;

	public static ShipDb ReadShipDb(string path)
	{
		ShipDb shipDb = new ShipDb();
		if (!File.Exists(path))
		{
			shipDb.Error = "the ship data file is missing (data\\ships-snapshot.json).";
			return shipDb;
		}
		try
		{
			shipDb.Doc = J.ParseFile(path);
		}
		catch (Exception ex)
		{
			shipDb.Error = "the ship data file could not be read (" + ex.Message + ").";
			return shipDb;
		}
		JsonElement rootElement = shipDb.Doc.RootElement;
		shipDb.Date = J.Str(rootElement, "date");
		shipDb.GameVersion = J.Str(rootElement, "gameVersion");
		shipDb.Credit = J.Str(rootElement, "credit");
		shipDb.Ships = (from s in J.Arr(rootElement, "ships")
			where J.IsObj(s) && J.Str(s, "name") != ""
			select s).ToList();
		foreach (JsonElement ship in shipDb.Ships)
		{
			foreach (JsonElement item in J.Arr(ship, "codes"))
			{
				string text = J.Text(item).ToLowerInvariant();
				if (text != "" && !shipDb.ByCode.ContainsKey(text))
				{
					shipDb.ByCode[text] = ship;
				}
			}
			string text2 = Names.Key(J.Str(ship, "name"));
			if (text2 != "" && !shipDb.ByKey.ContainsKey(text2))
			{
				shipDb.ByKey[text2] = ship;
			}
		}
		foreach (JsonElement ship2 in shipDb.Ships)
		{
			List<string> list = new List<string>();
			list.Add(J.Str(ship2, "matrixName"));
			list.AddRange(J.Arr(ship2, "aliases").Select(J.Text));
			foreach (string item2 in list)
			{
				if (!(item2 == ""))
				{
					string text3 = Names.Key(item2);
					if (text3 != "" && !shipDb.ByKey.ContainsKey(text3))
					{
						shipDb.ByKey[text3] = ship2;
					}
				}
			}
		}
		shipDb.Ok = shipDb.Ships.Count > 0;
		if (!shipDb.Ok)
		{
			shipDb.Error = "the ship data file has no ships.";
		}
		return shipDb;
	}

	public static JsonElement? FindShip(ShipDb db, string name)
	{
		if (HiddenHangarShip.IsShipName(name))
		{
			return HiddenHangarShip.Ship;
		}
		if (db == null || !db.Ok)
		{
			return null;
		}
		string text = Names.Key(name);
		if (text != "" && db.ByKey.TryGetValue(text, out var value))
		{
			return value;
		}
		return null;
	}

	public static JsonElement? ResolveHangarShip(ShipDb db, HangarItem it)
	{
		if (db == null || !db.Ok || it == null)
		{
			return null;
		}
		string text = (it.Code ?? "").Trim();
		if (text != "" && db.ByCode.TryGetValue(text.ToLowerInvariant(), out var value))
		{
			return value;
		}
		string[] array = new string[3] { it.Name, it.Lookup, it.ShipName };
		foreach (string name in array)
		{
			JsonElement? result = FindShip(db, name);
			if (result.HasValue)
			{
				return result;
			}
		}
		Match match = Regex.Match(text, "^[A-Za-z]{3,5}_(.+)$");
		if (match.Success)
		{
			JsonElement? result2 = FindShip(db, match.Groups[1].Value.Replace('_', ' '));
			if (result2.HasValue)
			{
				return result2;
			}
		}
		return null;
	}

	public static string ShipGroup(JsonElement? ship)
	{
		if (!ship.HasValue || !J.Has(ship.Value, "status"))
		{
			return "unknown";
		}
		string text = J.Str(ship.Value, "status");
		if (text == "flight-ready")
		{
			return "flight";
		}
		if (text == "in-concept")
		{
			return "concept";
		}
		return "unknown";
	}

	private static string JsonText(JsonElement x, params string[] names)
	{
		foreach (string name in names)
		{
			JsonElement v = J.Get(x, name);
			if (v.ValueKind != 0 && v.ValueKind != JsonValueKind.Null && J.Text(v).Trim() != "")
			{
				return J.Text(v).Trim();
			}
		}
		return "";
	}

	private static bool? JsonFlag(JsonElement x, params string[] names)
	{
		foreach (string name in names)
		{
			bool? result = J.Bool(x, name);
			if (result.HasValue)
			{
				return result;
			}
		}
		return null;
	}

	public static ExportResult ParseExport(string text, ShipDb db = null)
	{
		ExportResult exportResult = new ExportResult();
		string text2 = text ?? "";
		if (text2.Length > 0 && text2[0] == '\ufeff')
		{
			text2 = text2.Substring(1);
		}
		if (text2.Trim() == "")
		{
			exportResult.Error = "The file is empty.";
			return exportResult;
		}
		JsonDocument jsonDocument;
		try
		{
			jsonDocument = J.ParseText(text2);
		}
		catch (Exception ex)
		{
			exportResult.Error = "The file is not JSON (" + ex.Message + ").";
			return exportResult;
		}
		using (jsonDocument)
		{
			List<JsonElement> list = new List<JsonElement>();
			if (jsonDocument.RootElement.ValueKind == JsonValueKind.Array)
			{
				list.AddRange(jsonDocument.RootElement.EnumerateArray());
			}
			else
			{
				list.Add(jsonDocument.RootElement.Clone());
			}
			if (list.Count == 1 && J.IsObj(list[0]) && !J.Has(list[0], "ship_code") && !J.Has(list[0], "name"))
			{
				string[] array = new string[4] { "ships", "vehicles", "items", "hangar" };
				foreach (string name in array)
				{
					JsonElement jsonElement = J.Get(list[0], name);
					if (jsonElement.ValueKind == JsonValueKind.Array)
					{
						list = jsonElement.EnumerateArray().ToList();
						break;
					}
				}
			}
			foreach (JsonElement item in list)
			{
				if (!J.IsObj(item))
				{
					exportResult.Skipped++;
					continue;
				}
				if (J.Has(item, "ship_code") || J.Has(item, "entity_type") || J.Has(item, "pledge_id"))
				{
					if (exportResult.Format == "")
					{
						exportResult.Format = "HangarXPLOR";
					}
					string text3 = J.Str(item, "entity_type");
					if (text3 != "" && text3 != "ship")
					{
						exportResult.Skipped++;
						continue;
					}
					string text4 = JsonText(item, "name", "ship_name");
					if (text4 == "")
					{
						exportResult.Skipped++;
						continue;
					}
					string text5 = JsonText(item, "ship_name");
					HangarItem hangarItem = new HangarItem();
					hangarItem.Source = "HangarXPLOR";
					hangarItem.Code = JsonText(item, "ship_code");
					hangarItem.Name = text4;
					hangarItem.ShipName = text5;
					hangarItem.Mfr = JsonText(item, "manufacturer_name", "manufacturer_code");
					hangarItem.Lti = JsonFlag(item, "lti");
					hangarItem.Warbond = JsonFlag(item, "warbond");
					hangarItem.PledgeId = JsonText(item, "pledge_id");
					hangarItem.PledgeName = JsonText(item, "pledge_name");
					hangarItem.PledgeDate = JsonText(item, "pledge_date");
					hangarItem.PledgeCost = JsonText(item, "pledge_cost");
					hangarItem.Lookup = JsonText(item, "lookup");
					hangarItem.Unidentified = JsonText(item, "unidentified");
					HangarItem hangarItem2 = hangarItem;
					if (text5 != "" && Names.Key(text5) != Names.Key(text4) && !FindShip(db, text5).HasValue)
					{
						hangarItem2.CustomName = text5;
					}
					exportResult.Items.Add(hangarItem2);
					continue;
				}
				string text6 = JsonText(item, "name", "model", "modelName", "model_name");
				if (text6 == "")
				{
					exportResult.Skipped++;
					continue;
				}
				if (exportResult.Format == "")
				{
					exportResult.Format = "FleetYards";
				}
				if (JsonFlag(item, "wanted").GetValueOrDefault() || JsonFlag(item, "purchased") == false)
				{
					exportResult.Skipped++;
					continue;
				}
				string text7 = JsonText(item, "boughtVia", "bought_via").ToLowerInvariant();
				exportResult.Items.Add(new HangarItem
				{
					Source = "FleetYards",
					Code = JsonText(item, "shipCode", "ship_code"),
					Name = text6,
					CustomName = JsonText(item, "shipName", "ship_name", "customName", "custom_name"),
					Mfr = JsonText(item, "manufacturerName", "manufacturer_name"),
					InGame = (text7 == "ingame" || text7 == "reward_or_loot"),
					Lookup = JsonText(item, "slug")
				});
			}
		}
		if (exportResult.Items.Count == 0)
		{
			exportResult.Error = "No ships found. SC Tools reads hangar exports from HangarXPLOR (a .json list of your ships) and, best effort, FleetYards.";
			return exportResult;
		}
		if (exportResult.Format == "FleetYards")
		{
			exportResult.Note = "FleetYards support is best effort (built from FleetYards' source code, not checked with a real export). It has no LTI or pledge details.";
		}
		exportResult.Ok = true;
		return exportResult;
	}

	public static HangarData ReadHangar(string path, out string error)
	{
		error = "";
		HangarData hangarData = new HangarData();
		if (!File.Exists(path))
		{
			return hangarData;
		}
		JsonDocument jsonDocument;
		try
		{
			jsonDocument = J.ParseFile(path);
		}
		catch (Exception ex)
		{
			error = "hangar.json could not be read (" + ex.Message + ")";
			return hangarData;
		}
		using (jsonDocument)
		{
			JsonElement rootElement = jsonDocument.RootElement;
			bool? flag = J.Bool(rootElement, "showCost");
			if (flag.HasValue)
			{
				bool valueOrDefault = flag.GetValueOrDefault();
				hangarData.ShowCost = valueOrDefault;
			}
			JsonElement e = J.Get(rootElement, "import");
			if (J.IsObj(e))
			{
				HangarImport hangarImport = new HangarImport
				{
					Format = J.Str(e, "format"),
					File = J.Str(e, "file"),
					ImportedUtc = J.Str(e, "importedUtc")
				};
				foreach (JsonElement item in J.Arr(e, "items"))
				{
					if (J.IsObj(item) && !(J.Str(item, "name") == ""))
					{
						hangarImport.Items.Add(new HangarItem
						{
							Source = hangarImport.Format,
							Code = J.Str(item, "code"),
							Name = J.Str(item, "name"),
							ShipName = J.Str(item, "shipName"),
							CustomName = J.Str(item, "customName"),
							Mfr = J.Str(item, "mfr"),
							Lti = JsonFlag(item, "lti"),
							Warbond = JsonFlag(item, "warbond"),
							PledgeId = J.Str(item, "pledgeId"),
							PledgeName = J.Str(item, "pledgeName"),
							PledgeDate = J.Str(item, "pledgeDate"),
							PledgeCost = J.Str(item, "pledgeCost"),
							InGame = J.Bool(item, "inGame").GetValueOrDefault(),
							Lookup = J.Str(item, "lookup"),
							Unidentified = J.Str(item, "unidentified")
						});
					}
				}
				hangarData.Import = hangarImport;
			}
			JsonElement e2 = J.Get(rootElement, "manual");
			if (J.IsObj(e2))
			{
				string[] manualGroups = ManualGroups;
				foreach (string text in manualGroups)
				{
					foreach (JsonElement item2 in J.Arr(e2, text))
					{
						if (J.IsObj(item2) && !(J.Str(item2, "name") == ""))
						{
							string text2 = J.Str(item2, "id");
							if (text2 == "")
							{
								text2 = Guid.NewGuid().ToString("N").Substring(0, 12);
							}
							hangarData.Manual[text].Add(new HangarManual
							{
								Id = text2,
								Name = J.Str(item2, "name").Trim(),
								CustomName = J.Str(item2, "customName").Trim(),
								PledgeDate = J.Str(item2, "pledgeDate").Trim(),
								Lti = JsonFlag(item2, "lti"),
								Notes = J.Str(item2, "notes").Trim()
							});
						}
					}
				}
			}
		}
		NormalizeHiddenShip(hangarData);
		return hangarData;
	}

	private static void NormalizeHiddenShip(HangarData data)
	{
		if (data == null || !data.Manual.ContainsKey("pledged"))
		{
			return;
		}
		List<HangarManual> moved = new List<HangarManual>();
		foreach (string key in ManualGroups)
		{
			if (key == "pledged")
			{
				continue;
			}
			List<HangarManual> keep = new List<HangarManual>();
			foreach (HangarManual item in data.Manual[key])
			{
				if (item != null && HiddenHangarShip.IsShipName(item.Name))
				{
					moved.Add(item);
				}
				else
				{
					keep.Add(item);
				}
			}
			data.Manual[key] = keep;
		}
		foreach (HangarManual item in moved)
		{
			data.Manual["pledged"].Add(item);
		}
		foreach (HangarManual item in data.Manual["pledged"])
		{
			if (item != null && HiddenHangarShip.IsShipName(item.Name))
			{
				item.Name = HiddenHangarShip.Name;
				if (string.IsNullOrEmpty(item.CustomName))
				{
					item.CustomName = HiddenHangarShip.CustomName;
				}
				if (string.IsNullOrEmpty(item.PledgeDate))
				{
					item.PledgeDate = HiddenHangarShip.PledgeDate;
				}
				if (!item.Lti.HasValue)
				{
					item.Lti = true;
				}
				if (string.IsNullOrEmpty(item.Notes))
				{
					item.Notes = HiddenHangarShip.Notes;
				}
			}
		}
	}

	private static string Q(string s)
	{
		return JsonSerializer.Serialize(s ?? "");
	}

	public static string ToJson(HangarData data)
	{
		string newLine = Environment.NewLine;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("{").Append(newLine).Append("  \"_help\": ")
			.Append(Q("Your hangar for the SC Tools Hangar tab (v1.3.1): the last hangar export you imported, and the ships you added yourself. Change it on the Hangar tab."))
			.Append(",")
			.Append(newLine);
		stringBuilder.Append("  \"showCost\": ").Append(data.ShowCost ? "true" : "false").Append(",")
			.Append(newLine);
		if (data.Import != null)
		{
			List<string> list = new List<string>();
			foreach (HangarItem item in data.Import.Items)
			{
				if (item == null)
				{
					continue;
				}
				StringBuilder stringBuilder2 = new StringBuilder("{\"code\":" + Q(item.Code) + ",\"name\":" + Q(item.Name));
				Tuple<string, string>[] array = new Tuple<string, string>[9]
				{
					Tuple.Create("shipName", item.ShipName),
					Tuple.Create("customName", item.CustomName),
					Tuple.Create("mfr", item.Mfr),
					Tuple.Create("pledgeId", item.PledgeId),
					Tuple.Create("pledgeName", item.PledgeName),
					Tuple.Create("pledgeDate", item.PledgeDate),
					Tuple.Create("pledgeCost", item.PledgeCost),
					Tuple.Create("lookup", item.Lookup),
					Tuple.Create("unidentified", item.Unidentified)
				};
				foreach (Tuple<string, string> tuple in array)
				{
					if (!string.IsNullOrEmpty(tuple.Item2))
					{
						stringBuilder2.Append(",\"").Append(tuple.Item1).Append("\":")
							.Append(Q(tuple.Item2));
					}
				}
				if (item.Lti.HasValue)
				{
					stringBuilder2.Append(",\"lti\":").Append(item.Lti.Value ? "true" : "false");
				}
				if (item.Warbond.HasValue)
				{
					stringBuilder2.Append(",\"warbond\":").Append(item.Warbond.Value ? "true" : "false");
				}
				if (item.InGame)
				{
					stringBuilder2.Append(",\"inGame\":true");
				}
				stringBuilder2.Append("}");
				list.Add(stringBuilder2.ToString());
			}
			string value = ((list.Count > 0) ? (newLine + "      " + string.Join("," + newLine + "      ", list) + newLine + "    ") : "");
			stringBuilder.Append("  \"import\": {").Append(newLine).Append("    \"format\": ")
				.Append(Q(data.Import.Format))
				.Append(",")
				.Append(newLine)
				.Append("    \"file\": ")
				.Append(Q(data.Import.File))
				.Append(",")
				.Append(newLine)
				.Append("    \"importedUtc\": ")
				.Append(Q(data.Import.ImportedUtc))
				.Append(",")
				.Append(newLine)
				.Append("    \"items\": [")
				.Append(value)
				.Append("]")
				.Append(newLine)
				.Append("  },")
				.Append(newLine);
		}
		List<string> list2 = new List<string>();
		string[] manualGroups = ManualGroups;
		foreach (string text in manualGroups)
		{
			List<string> list3 = new List<string>();
			foreach (HangarManual item2 in data.Manual[text])
			{
				if (item2 != null)
				{
					string text2 = "{\"id\":" + Q(item2.Id) + ",\"name\":" + Q(item2.Name);
					if (!string.IsNullOrEmpty(item2.CustomName))
					{
						text2 = text2 + ",\"customName\":" + Q(item2.CustomName);
					}
					if (!string.IsNullOrEmpty(item2.PledgeDate))
					{
						text2 = text2 + ",\"pledgeDate\":" + Q(item2.PledgeDate);
					}
					if (item2.Lti.HasValue)
					{
						text2 = text2 + ",\"lti\":" + (item2.Lti.Value ? "true" : "false");
					}
					if (!string.IsNullOrEmpty(item2.Notes))
					{
						text2 = text2 + ",\"notes\":" + Q(item2.Notes);
					}
					list3.Add(text2 + "}");
				}
			}
			string text3 = ((list3.Count > 0) ? (newLine + "      " + string.Join("," + newLine + "      ", list3) + newLine + "    ") : "");
			list2.Add("    \"" + text + "\": [" + text3 + "]");
		}
		stringBuilder.Append("  \"manual\": {").Append(newLine).Append(string.Join("," + newLine, list2))
			.Append(newLine)
			.Append("  }")
			.Append(newLine)
			.Append("}")
			.Append(newLine);
		return stringBuilder.ToString();
	}

	private static string Collapse(string s)
	{
		return Regex.Replace((s ?? "").Trim(), "\\s+", " ");
	}

	public static bool AddManual(HangarData data, string group, string name, out string error, string customName = "", int count = 1)
	{
		error = "";
		if (!ManualGroups.Contains(group))
		{
			error = "Pick a group.";
			return false;
		}
		string text = Collapse(name);
		string text2 = Collapse(customName);
		bool hidden = HiddenHangarShip.IsAddName(text);
		if (hidden)
		{
			text = HiddenHangarShip.Name;
			text2 = HiddenHangarShip.CustomName;
			group = "pledged";
		}
		if (text == "")
		{
			error = "Pick or type a ship.";
			return false;
		}
		if (text.Length > 80 || text2.Length > 80)
		{
			error = "Names are 80 characters at most.";
			return false;
		}
		if (count < 1 || count > 50)
		{
			error = "Add 1 to 50 at a time.";
			return false;
		}
		if (data.Manual[group].Count + count > 500)
		{
			error = "A group holds " + 500 + " ships at most.";
			return false;
		}
		for (int i = 0; i < count; i++)
		{
			HangarManual manual = new HangarManual
			{
				Id = Guid.NewGuid().ToString("N").Substring(0, 12),
				Name = text,
				CustomName = text2
			};
			if (hidden)
			{
				manual.PledgeDate = HiddenHangarShip.PledgeDate;
				manual.Lti = true;
				manual.Notes = HiddenHangarShip.Notes;
			}
			data.Manual[group].Add(manual);
		}
		return true;
	}

	public static bool RemoveManual(HangarData data, string id)
	{
		string[] manualGroups = ManualGroups;
		foreach (string key in manualGroups)
		{
			if (data.Manual[key].RemoveAll((HangarManual m) => m.Id == id) > 0)
			{
				return true;
			}
		}
		return false;
	}

	private static List<Extra> Extras(ShipDb db, JsonElement? matrix, JsonElement? comes, List<HangarItem> items)
	{
		Dictionary<string, Extra> ex = new Dictionary<string, Extra>();
		List<Extra> order = new List<Extra>();
		Action<string, string, string, string> action = delegate(string exName, string from, string kind, string note)
		{
			JsonElement? ship = FindShip(db, exName);
			string text7 = (ship.HasValue ? J.Str(ship.Value, "name") : exName);
			string key = Names.Key(text7);
			if (!ex.TryGetValue(key, out var value))
			{
				value = new Extra
				{
					Name = text7,
					Ship = ship
				};
				ex[key] = value;
				order.Add(value);
			}
			List<string> list = ((kind == "loaner") ? value.LoanerFrom : value.IncludedFrom);
			if (!list.Contains(from))
			{
				list.Add(from);
			}
			if (!string.IsNullOrEmpty(note) && !value.Notes.Contains(note))
			{
				value.Notes.Add(note);
			}
		};
		foreach (HangarItem item in items)
		{
			if (item == null || item.InGame)
			{
				continue;
			}
			JsonElement? jsonElement = ResolveHangarShip(db, item);
			List<string> names = new List<string>();
			string[] array = new string[2] { item.Name, item.ShipName };
			foreach (string text in array)
			{
				if (!string.IsNullOrEmpty(text))
				{
					names.Add(Names.Key(text));
				}
			}
			if (jsonElement.HasValue)
			{
				names.Add(Names.Key(J.Str(jsonElement.Value, "name")));
				names.Add(Names.Key(J.Str(jsonElement.Value, "matrixName")));
			}
			names = names.Where((string n) => n != "").Distinct().ToList();
			string arg = (jsonElement.HasValue ? J.Str(jsonElement.Value, "name") : item.Name);
			string text2 = " " + Names.Key(item.Name + " " + item.ShipName + " " + item.PledgeName) + " ";
			if (matrix.HasValue)
			{
				foreach (JsonElement item2 in J.Arr(matrix.Value, "rows"))
				{
					if (!J.IsObj(item2))
					{
						continue;
					}
					bool flag = J.Arr(item2, "ships").Any(delegate(JsonElement n)
					{
						string text6 = Names.Key(J.Text(n));
						return text6 != "" && names.Contains(text6);
					});
					foreach (JsonElement item3 in J.Arr(item2, "prefix"))
					{
						string pk = Names.Key(J.Text(item3));
						if (pk != "" && names.Any((string nk) => nk == pk || nk.StartsWith(pk + " ")))
						{
							flag = true;
						}
					}
					if (!flag)
					{
						continue;
					}
					string text3 = J.Str(item2, "requires");
					if (text3 != "" && !text2.Contains(" " + Names.Key(text3) + " "))
					{
						continue;
					}
					string text4 = J.Str(item2, "unless");
					if (text4 != "" && text2.Contains(" " + Names.Key(text4) + " "))
					{
						continue;
					}
					foreach (JsonElement item4 in J.Arr(item2, "extras"))
					{
						if (J.Text(item4) != "")
						{
							action(J.Text(item4), arg, "loaner", J.Str(item2, "note"));
						}
					}
				}
			}
			if (!comes.HasValue)
			{
				continue;
			}
			foreach (JsonElement item5 in J.Arr(comes.Value, "rows"))
			{
				if (!J.IsObj(item5) || !J.Arr(item5, "ships").Any(delegate(JsonElement n)
				{
					string text5 = Names.Key(J.Text(n));
					return text5 != "" && names.Contains(text5);
				}))
				{
					continue;
				}
				foreach (JsonElement item6 in J.Arr(item5, "extras"))
				{
					if (J.Text(item6) != "")
					{
						action(J.Text(item6), arg, "included", "");
					}
				}
			}
		}
		return order;
	}

	public static List<HangarRow> Rows(ShipDb db, JsonElement? matrix, JsonElement? comes, HangarData data, string filter = "all")
	{
		Dictionary<string, HangarRow> rows = new Dictionary<string, HangarRow>();
		List<HangarRow> orderList = new List<HangarRow>();
		Func<string, string, JsonElement?, HangarItem, string, string, HangarRow> func = delegate(string group, string name, JsonElement? ship, HangarItem item, string manualId, string customName)
		{
			string text2 = (ship.HasValue ? J.Str(ship.Value, "name") : name);
			string key = group + "|" + Names.Key(text2);
			if (!rows.TryGetValue(key, out var value))
			{
				value = new HangarRow
				{
					Group = group,
					GroupLabel = (GroupLabels.ContainsKey(group) ? GroupLabels[group] : group),
					Name = text2,
					Title = text2,
					Ship = ship
				};
				rows[key] = value;
				orderList.Add(value);
			}
			value.Count++;
			if (!string.IsNullOrEmpty(customName) && !value.CustomNames.Contains(customName))
			{
				value.CustomNames.Add(customName);
			}
			if (!string.IsNullOrEmpty(manualId))
			{
				value.ManualIds.Add(manualId);
			}
			if (item != null)
			{
				value.Items.Add(item);
				if (item.Lti.HasValue)
				{
					value.LtiKnown++;
					if (item.Lti.Value)
					{
						value.LtiYes++;
					}
				}
				if (item.Warbond.GetValueOrDefault())
				{
					value.Warbond++;
				}
				if (!string.IsNullOrEmpty(item.PledgeId) && !value.Pledges.ContainsKey(item.PledgeId))
				{
					value.Pledges[item.PledgeId] = item;
				}
				if (!string.IsNullOrEmpty(item.Unidentified) && !value.Notes.Contains("HangarXPLOR could not identify this ship for sure; check it on the RSI site."))
				{
					value.Notes.Add("HangarXPLOR could not identify this ship for sure; check it on the RSI site.");
				}
			}
			return value;
		};
		List<HangarItem> list = ((data.Import != null) ? data.Import.Items : new List<HangarItem>());
		foreach (HangarItem item in list)
		{
			if (item != null)
			{
				JsonElement? jsonElement = ResolveHangarShip(db, item);
				string arg = (item.InGame ? "fyingame" : ShipGroup(jsonElement));
				func(arg, item.Name, jsonElement, item, "", item.CustomName);
			}
		}
		foreach (Extra item2 in Extras(db, matrix, comes, list))
		{
			HangarRow hangarRow = func("extras", item2.Name, item2.Ship, null, "", "");
			hangarRow.LoanerFrom = item2.LoanerFrom;
			hangarRow.IncludedFrom = item2.IncludedFrom;
			hangarRow.Notes = item2.Notes;
		}
		string[] manualGroups = ManualGroups;
		foreach (string text in manualGroups)
		{
			foreach (HangarManual item3 in data.Manual[text])
			{
				if (item3 != null)
				{
					HangarRow manualRow = func(text, item3.Name, FindShip(db, item3.Name), null, item3.Id, item3.CustomName);
					if (!string.IsNullOrEmpty(item3.PledgeDate) && !manualRow.PledgeDates.Contains(item3.PledgeDate))
					{
						manualRow.PledgeDates.Add(item3.PledgeDate);
					}
					if (item3.Lti.HasValue)
					{
						manualRow.LtiKnown++;
						if (item3.Lti.Value)
						{
							manualRow.LtiYes++;
						}
					}
					if (!string.IsNullOrEmpty(item3.Notes) && !manualRow.Notes.Contains(item3.Notes))
					{
						manualRow.Notes.Add(item3.Notes);
					}
				}
			}
		}
		List<HangarRow> list2 = new List<HangarRow>();
		manualGroups = GroupOrder;
		foreach (string g in manualGroups)
		{
			if (!string.IsNullOrEmpty(filter) && filter != "all")
			{
				if (filter == "ingame")
				{
					if (g != "ingame" && g != "fyingame")
					{
						continue;
					}
				}
				else if (g != filter)
				{
					continue;
				}
			}
			foreach (HangarRow item4 in orderList.Where((HangarRow r) => r.Group == g).OrderBy<HangarRow, string>((HangarRow r) => r.Name, StringComparer.OrdinalIgnoreCase))
			{
				if (item4.Count > 1)
				{
					item4.Title = item4.Name + " ×" + item4.Count;
				}
				if (HiddenHangarShip.IsShipName(item4.Name) && item4.CustomNames.Count > 0)
				{
					item4.Title = item4.Title + " — " + string.Join(", ", item4.CustomNames);
				}
				list2.Add(item4);
			}
		}
		return list2;
	}
}
