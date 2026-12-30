using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ScTools.Core;

public static class Blueprints
{
	public const int MaxPins = 5;

	public const int MaxTargetQ = 1000;

	public const string BlueprintNotice = "Received Blueprint: %s";

	public const string BlueprintLocKey = "crafting_hud_notification_received_blueprint";

	private static readonly Regex NoticeRx = new Regex("<(?<ts>\\d{4}-\\d{2}-\\d{2}T\\d{2}:\\d{2}:\\d{2}(?:\\.\\d+)?Z)>[^\\r\\n]*?<SHUDEvent_OnNotification> Added notification \"(?<text>[^\\r\\n]*?): \" \\[\\d+\\]", RegexOptions.Compiled);

	private static readonly Regex HandleRx = new Regex("User Login Success - Handle\\[(?<h>[^\\]\\r\\n]+)\\]", RegexOptions.Compiled);

	private static Recipe ParseRecipe(JsonElement e, bool isWikelo, string origin)
	{
		string text = J.Str(e, "name").Trim();
		if (text == "")
		{
			return null;
		}
		Recipe recipe = new Recipe
		{
			Id = J.Str(e, "id"),
			Name = text,
			Type = J.Str(e, "type"),
			Contract = J.Str(e, "contract"),
			Req = J.Str(e, "req"),
			Note = J.Str(e, "note"),
			Origin = origin,
			IsWikelo = (isWikelo || string.Equals(J.Str(e, "type"), "Wikelo", StringComparison.OrdinalIgnoreCase) || J.Str(e, "id").StartsWith("wikelo-", StringComparison.OrdinalIgnoreCase)),
			IsDefault = J.Bool(e, "default").GetValueOrDefault(),
			Once = J.Bool(e, "once").GetValueOrDefault(),
			Time = J.Int(e, "time"),
			Rep = J.Int(e, "rep"),
			MoreMissions = J.Int(e, "moreMissions"),
			Missions = (from x in J.Arr(e, "missions").Select(J.Text)
				where x != ""
				select x).ToList(),
			MissionContractIds = ReadMissionContractIds(e),
			Gives = (from x in J.Arr(e, "gives").Select(J.Text)
				where x != ""
				select x).ToList(),
			Bp = (from x in J.Arr(e, "bp").Select(J.Text)
				where x != ""
				select x).ToList()
		};
		foreach (JsonElement item in J.Arr(e, "ing"))
		{
			if (!J.IsObj(item) || J.Str(item, "name").Trim() == "")
			{
				continue;
			}
			double num = J.Num(item, "scu", -1.0);
			double num2 = J.Num(item, "qty", -1.0);
			string text2 = "scu";
			double num3 = 0.0;
			if (num > 0.0)
			{
				num3 = num;
				text2 = "scu";
			}
			else
			{
				if (!(num2 > 0.0))
				{
					continue;
				}
				num3 = num2;
				text2 = "qty";
			}
			recipe.Ing.Add(new RecipeIng
			{
				Name = J.Str(item, "name").Trim(),
				Slot = J.Str(item, "slot").Trim(),
				Unit = text2,
				Amount = num3,
				MinQ = J.Int(item, "minQ")
			});
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(recipe.Name).Append(' ').Append(recipe.Type)
			.Append(' ')
			.Append(recipe.Contract);
		foreach (RecipeIng item2 in recipe.Ing)
		{
			stringBuilder.Append(' ').Append(item2.Name);
		}
		foreach (string mission in recipe.Missions)
		{
			stringBuilder.Append(' ').Append(mission);
		}
		foreach (string gife in recipe.Gives)
		{
			stringBuilder.Append(' ').Append(gife);
		}
		recipe.SearchText = NameFold.Fold(stringBuilder.ToString());
		return recipe;
	}

	public static RecipeIndex LoadRecipes(string root, string customPath = null)
	{
		RecipeIndex recipeIndex = new RecipeIndex();
		List<Recipe> list = new List<Recipe>();
		string path = SettingsStore.DataFile(root, "recipes-snapshot.json");
		if (File.Exists(path))
		{
			try
			{
				using JsonDocument jsonDocument = J.ParseFile(path);
				JsonElement e = J.Get(jsonDocument.RootElement, "_about");
				recipeIndex.GameVersion = J.Str(e, "gameVersion");
				recipeIndex.Fetched = J.Str(e, "fetched");
				foreach (JsonElement item in J.Arr(jsonDocument.RootElement, "recipes"))
				{
					Recipe recipe = ParseRecipe(item, isWikelo: false, "bundled");
					if (recipe != null)
					{
						list.Add(recipe);
					}
				}
			}
			catch (Exception ex)
			{
				recipeIndex.Error = ex.Message;
			}
		}
		string path2 = SettingsStore.DataFile(root, "wikelo-snapshot.json");
		if (File.Exists(path2))
		{
			try
			{
				using JsonDocument jsonDocument2 = J.ParseFile(path2);
				recipeIndex.WikeloFetched = J.Str(J.Get(jsonDocument2.RootElement, "_about"), "fetched");
				foreach (JsonElement item2 in J.Arr(jsonDocument2.RootElement, "recipes"))
				{
					Recipe recipe2 = ParseRecipe(item2, isWikelo: true, "bundled");
					if (recipe2 != null)
					{
						list.Add(recipe2);
					}
				}
			}
			catch
			{
			}
		}
		HashSet<string> hashSet = new HashSet<string>(list.Select((Recipe r) => NameFold.Fold(r.Name)));
		List<Recipe> list2 = new List<Recipe>();
		string path3 = customPath ?? SettingsStore.SettingsFile(root, "custom-recipes.json");
		if (File.Exists(path3))
		{
			try
			{
				using JsonDocument jsonDocument3 = J.ParseFile(path3);
				foreach (JsonElement item3 in J.Arr(jsonDocument3.RootElement, "recipes"))
				{
					Recipe recipe3 = ParseRecipe(item3, isWikelo: false, "yours");
					if (recipe3 != null)
					{
						if (hashSet.Contains(NameFold.Fold(recipe3.Name)))
						{
							recipe3.Origin = "edited";
						}
						list2.Add(recipe3);
					}
				}
			}
			catch
			{
			}
		}
		recipeIndex.Custom = list2;
		Dictionary<string, Recipe> dictionary = new Dictionary<string, Recipe>();
		foreach (Recipe item4 in list)
		{
			dictionary[NameFold.Fold(item4.Name)] = item4;
		}
		foreach (Recipe item5 in list2)
		{
			dictionary[NameFold.Fold(item5.Name)] = item5;
		}
		recipeIndex.All = dictionary.Values.OrderBy<Recipe, string>((Recipe r) => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
		recipeIndex.Crafting = recipeIndex.All.Where((Recipe r) => !r.IsWikelo).ToList();
		recipeIndex.Wikelo = recipeIndex.All.Where((Recipe r) => r.IsWikelo).ToList();
		foreach (Recipe item6 in recipeIndex.All)
		{
			recipeIndex.ByName[NameFold.Fold(item6.Name)] = item6;
			if (item6.Id != "")
			{
				recipeIndex.ById[item6.Id] = item6;
			}
		}
		recipeIndex.Matcher = new OwnedMatcher(recipeIndex.All.Select((Recipe r) => r.Name).ToArray(), recipeIndex.All.Select((Recipe r) => r.IsWikelo).ToArray(), recipeIndex.All.Select((Recipe r) => r.SearchText).ToArray());
		recipeIndex.Ok = recipeIndex.All.Count > 0;
		if (!recipeIndex.Ok && recipeIndex.Error == "")
		{
			recipeIndex.Error = "No recipes found in data\\recipes-snapshot.json.";
		}
		return recipeIndex;
	}

	public static void SaveCustomRecipes(string path, IEnumerable<Recipe> custom)
	{
		List<object> list = new List<object>();
		foreach (Recipe item in custom ?? Enumerable.Empty<Recipe>())
		{
			List<object> ing = item.Ing.Select((RecipeIng i) => (!(i.Unit == "qty")) ? ((object)new
			{
				name = i.Name,
				scu = i.Amount,
				slot = i.Slot,
				minQ = i.MinQ
			}) : ((object)new
			{
				name = i.Name,
				qty = i.Amount,
				slot = i.Slot,
				minQ = i.MinQ
			})).ToList();
			list.Add(new
			{
				id = item.Id,
				name = item.Name,
				type = item.Type,
				time = item.Time,
				note = item.Note,
				ing = ing
			});
		}
		var value = new
		{
			_help = "Your own or edited recipes for SC Tools.",
			recipes = list
		};
		SettingsStore.WriteTextSafe(path, JsonSerializer.Serialize(value, new JsonSerializerOptions
		{
			WriteIndented = true
		}) + Environment.NewLine);
	}

	public static WikeloSourceDb LoadWikeloSources(string root)
	{
		WikeloSourceDb wikeloSourceDb = new WikeloSourceDb();
		string path = SettingsStore.DataFile(root, "wikelo-items.json");
		if (File.Exists(path))
		{
			try
			{
				wikeloSourceDb.ItemsDoc = J.ParseFile(path);
				foreach (JsonElement item in J.Arr(wikeloSourceDb.ItemsDoc.RootElement, "items"))
				{
					string text = J.Str(item, "name");
					if (text != "")
					{
						wikeloSourceDb.ItemsByKey[NameFold.Fold(text)] = item;
					}
				}
				wikeloSourceDb.Ok = wikeloSourceDb.ItemsByKey.Count > 0;
			}
			catch
			{
			}
		}
		string path2 = SettingsStore.DataFile(root, "wikelo-item-sources.json");
		if (File.Exists(path2))
		{
			try
			{
				wikeloSourceDb.ProseDoc = J.ParseFile(path2);
				JsonElement e = J.Get(wikeloSourceDb.ProseDoc.RootElement, "items");
				if (J.IsObj(e))
				{
					foreach (JsonProperty item2 in e.EnumerateObject())
					{
						wikeloSourceDb.ProseByUuid[item2.Name] = item2.Value;
					}
				}
			}
			catch
			{
			}
		}
		return wikeloSourceDb;
	}

	public static List<RecipeNeed> Needs(Recipe r)
	{
		List<RecipeNeed> list = new List<RecipeNeed>();
		if (r == null)
		{
			return list;
		}
		Dictionary<string, RecipeNeed> dictionary = new Dictionary<string, RecipeNeed>();
		foreach (RecipeIng item in r.Ing)
		{
			string key = NameFold.Fold(item.Name) + "|" + item.Unit;
			if (dictionary.TryGetValue(key, out var value))
			{
				value.Need = Math.Round(value.Need + item.Amount, 4);
				if (item.MinQ > value.MinQ)
				{
					value.MinQ = item.MinQ;
				}
				if (item.Slot != "")
				{
					value.Slots = ((value.Slots != "") ? (value.Slots + ", " + item.Slot) : item.Slot);
				}
			}
			else
			{
				value = (dictionary[key] = new RecipeNeed
				{
					Name = item.Name,
					Unit = item.Unit,
					Need = Math.Round(item.Amount, 4),
					MinQ = item.MinQ,
					Slots = item.Slot
				});
				list.Add(value);
			}
		}
		return list;
	}

	public static string FormatAmount(double v, string unit)
	{
		string text = Math.Round(v, 4).ToString("0.####", CultureInfo.InvariantCulture);
		if (!(unit == "qty"))
		{
			return text + " SCU";
		}
		return text + "x";
	}

	public static string FormatCraftTime(int secs)
	{
		if (secs <= 0)
		{
			return "";
		}
		if (secs < 60)
		{
			return secs + " s";
		}
		int num = secs / 60;
		int num2 = secs % 60;
		if (num2 != 0)
		{
			return num + " min " + num2 + " s";
		}
		return num + " min";
	}

	public static List<RecipeLine> FormatRecipeText(Recipe r, WikeloSourceDb wk = null, RecipeIndex idx = null)
	{
		List<RecipeLine> list = new List<RecipeLine>();
		if (r == null)
		{
			return list;
		}
		list.Add(new RecipeLine
		{
			Text = r.Name,
			Kind = "title"
		});
		if (r.IsWikelo)
		{
			List<string> list2 = new List<string> { "Wikelo trade" };
			if (r.Contract != "")
			{
				list2.Add("contract \"" + r.Contract + "\"");
			}
			if (r.Rep > 0)
			{
				list2.Add("+" + r.Rep + " reputation");
			}
			list.Add(new RecipeLine
			{
				Text = string.Join("  -  ", list2),
				Kind = "info"
			});
			list.Add(new RecipeLine
			{
				Text = "You hand in:",
				Kind = "info"
			});
			foreach (RecipeNeed item in Needs(r))
			{
				list.Add(new RecipeLine
				{
					Text = "  " + FormatAmount(item.Need, item.Unit) + "  " + item.Name,
					Kind = "ing"
				});
				if (wk == null || !wk.Ok)
				{
					continue;
				}
				foreach (string item2 in wk.LinesFor(item.Name, idx))
				{
					list.Add(new RecipeLine
					{
						Text = "  " + item2,
						Kind = "muted"
					});
				}
			}
			if (r.Gives.Count > 0)
			{
				list.Add(new RecipeLine
				{
					Text = "You get:",
					Kind = "info"
				});
				foreach (string gife in r.Gives)
				{
					list.Add(new RecipeLine
					{
						Text = "  " + gife,
						Kind = "ing"
					});
				}
			}
			if (r.Req != "")
			{
				list.Add(new RecipeLine
				{
					Text = r.Req,
					Kind = "info"
				});
			}
			if (r.Once)
			{
				list.Add(new RecipeLine
				{
					Text = "You can only do this trade once.",
					Kind = "info"
				});
			}
			if (r.Bp.Count > 0)
			{
				list.Add(new RecipeLine
				{
					Text = "Also gives the crafting blueprint: " + string.Join(", ", r.Bp),
					Kind = "muted"
				});
			}
			if (r.Note != "")
			{
				list.Add(new RecipeLine
				{
					Text = "Note: " + r.Note,
					Kind = "muted"
				});
			}
			if (r.Origin == "bundled")
			{
				list.Add(new RecipeLine
				{
					Text = "Do the first Wikelo contract (Wikelo Arrive to System) once before any trade.",
					Kind = "muted"
				});
			}
			return list;
		}
		List<string> list3 = new List<string>();
		if (r.Type != "")
		{
			list3.Add(r.Type);
		}
		if (r.Time > 0)
		{
			list3.Add("craft time " + FormatCraftTime(r.Time));
		}
		if (r.Origin == "yours")
		{
			list3.Add("your recipe");
		}
		else if (r.Origin == "edited")
		{
			list3.Add("your edited copy");
		}
		if (list3.Count > 0)
		{
			list.Add(new RecipeLine
			{
				Text = string.Join("  -  ", list3),
				Kind = "info"
			});
		}
		list.Add(new RecipeLine
		{
			Text = "You need:",
			Kind = "info"
		});
		foreach (RecipeNeed item3 in Needs(r))
		{
			string text = "  " + FormatAmount(item3.Need, item3.Unit) + "  " + item3.Name;
			if (item3.MinQ > 0)
			{
				text = text + "  (quality " + item3.MinQ + " or better)";
			}
			if (item3.Slots != "")
			{
				text = text + "  - " + item3.Slots;
			}
			list.Add(new RecipeLine
			{
				Text = text,
				Kind = "ing"
			});
		}
		if (r.IsDefault)
		{
			list.Add(new RecipeLine
			{
				Text = "Everyone has this blueprint from the start.",
				Kind = "info"
			});
		}
		if (r.Missions.Count > 0)
		{
			list.Add(new RecipeLine
			{
				Text = "Contracts that can give the blueprint:",
				Kind = "info"
			});
			foreach (string mission in r.Missions)
			{
				list.Add(new RecipeLine
				{
					Text = "  " + mission,
					Kind = "ing"
				});
			}
			if (r.MoreMissions > 0)
			{
				list.Add(new RecipeLine
				{
					Text = "  and " + r.MoreMissions + " more",
					Kind = "muted"
				});
			}
		}
		else if (r.Origin == "bundled")
		{
			list.Add(new RecipeLine
			{
				Text = "The data lists no contract that gives this blueprint.",
				Kind = "muted"
			});
		}
		if (r.Note != "")
		{
			list.Add(new RecipeLine
			{
				Text = "Note: " + r.Note,
				Kind = "muted"
			});
		}
		return list;
	}

	private static PinItem ReadPin(JsonElement p)
	{
		if (!J.IsObj(p))
		{
			return null;
		}
		string text = J.Str(p, "recipe").Trim();
		if (text == "")
		{
			return null;
		}
		PinItem pinItem = new PinItem
		{
			Recipe = text,
			TargetQ = ClampQ(J.Int(p, "targetQuality"))
		};
		JsonElement e = J.Get(p, "have");
		if (J.IsObj(e))
		{
			foreach (JsonProperty item in e.EnumerateObject())
			{
				double num = J.NumOf(item.Value);
				if (num > 0.0)
				{
					pinItem.Have[item.Name] = num;
				}
			}
		}
		JsonElement e2 = J.Get(p, "partQuality");
		if (J.IsObj(e2))
		{
			foreach (JsonProperty item2 in e2.EnumerateObject())
			{
				if (item2.Name.Trim() != "")
				{
					pinItem.PartQ[item2.Name] = ClampQ((int)J.NumOf(item2.Value));
				}
			}
		}
		return pinItem;
	}

	public static int ClampQ(int q)
	{
		if (q > 0)
		{
			if (q <= 1000)
			{
				return q;
			}
			return 1000;
		}
		return 0;
	}

	public static BlueprintData ReadData(string path)
	{
		BlueprintData blueprintData = new BlueprintData();
		if (!File.Exists(path))
		{
			return blueprintData;
		}
		try
		{
			using JsonDocument jsonDocument = J.ParseFile(path);
			JsonElement rootElement = jsonDocument.RootElement;
			bool? flag = J.Bool(rootElement, "showPinned");
			if (flag.HasValue)
			{
				bool valueOrDefault = flag.GetValueOrDefault();
				blueprintData.ShowPinned = valueOrDefault;
			}
			flag = J.Bool(rootElement, "showWishPin");
			if (flag.HasValue)
			{
				bool valueOrDefault2 = flag.GetValueOrDefault();
				blueprintData.ShowWishPin = valueOrDefault2;
			}
			flag = J.Bool(rootElement, "showWikeloPin");
			if (flag.HasValue)
			{
				bool valueOrDefault3 = flag.GetValueOrDefault();
				blueprintData.ShowWikeloPin = valueOrDefault3;
			}
			foreach (JsonElement item in J.Arr(rootElement, "wishlist"))
			{
				if (J.IsObj(item) && !(J.Str(item, "name").Trim() == ""))
				{
					blueprintData.Wishlist.Add(new WishItem
					{
						Name = J.Str(item, "name").Trim(),
						Found = J.Bool(item, "found").GetValueOrDefault(),
						Note = J.Str(item, "note"),
						Added = J.Str(item, "added"),
						FoundOn = J.Str(item, "foundOn"),
						FoundHow = J.Str(item, "foundHow"),
						LogIgnore = J.Bool(item, "logIgnore").GetValueOrDefault()
					});
				}
			}
			foreach (JsonElement item2 in J.Arr(rootElement, "pins"))
			{
				PinItem pinItem = ReadPin(item2);
				if (pinItem != null)
				{
					blueprintData.Pins.Add(pinItem);
				}
			}
			foreach (JsonElement item3 in J.Arr(rootElement, "wikeloPins"))
			{
				PinItem pinItem2 = ReadPin(item3);
				if (pinItem2 != null)
				{
					blueprintData.WikeloPins.Add(pinItem2);
				}
			}
			foreach (JsonElement item4 in J.Arr(rootElement, "owned"))
			{
				if (J.IsObj(item4) && !(J.Str(item4, "name").Trim() == ""))
				{
					blueprintData.Owned.Add(new OwnedItem
					{
						Name = J.Str(item4, "name").Trim(),
						First = J.Str(item4, "first"),
						Source = J.Str(item4, "source"),
						Raw = J.Str(item4, "raw")
					});
				}
			}
			JsonElement e = J.Get(rootElement, "logScan");
			if (J.IsObj(e))
			{
				blueprintData.LastScan = J.Str(e, "last");
				JsonElement e2 = J.Get(e, "files");
				if (J.IsObj(e2))
				{
					foreach (JsonProperty item5 in e2.EnumerateObject())
					{
						blueprintData.LogFiles[item5.Name] = J.Text(item5.Value);
					}
				}
			}
		}
		catch
		{
		}
		return blueprintData;
	}

	private static object PinToObj(PinItem p)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>
		{
			["recipe"] = p.Recipe,
			["have"] = p.Have.OrderBy((KeyValuePair<string, double> k) => k.Key).ToDictionary((KeyValuePair<string, double> k) => k.Key, (KeyValuePair<string, double> k) => k.Value)
		};
		if (p.TargetQ > 0)
		{
			dictionary["targetQuality"] = p.TargetQ;
		}
		if (p.PartQ.Count > 0)
		{
			dictionary["partQuality"] = p.PartQ.OrderBy((KeyValuePair<string, int> k) => k.Key).ToDictionary((KeyValuePair<string, int> k) => k.Key, (KeyValuePair<string, int> k) => k.Value);
		}
		return dictionary;
	}

	public static void SaveData(string path, BlueprintData data)
	{
		List<Dictionary<string, object>> value = data.Wishlist.Select(delegate(WishItem w)
		{
			Dictionary<string, object> dictionary2 = new Dictionary<string, object>
			{
				["name"] = w.Name,
				["found"] = w.Found
			};
			if (w.Note != "")
			{
				dictionary2["note"] = w.Note;
			}
			if (w.Added != "")
			{
				dictionary2["added"] = w.Added;
			}
			if (w.FoundOn != "")
			{
				dictionary2["foundOn"] = w.FoundOn;
			}
			if (w.FoundHow != "")
			{
				dictionary2["foundHow"] = w.FoundHow;
			}
			if (w.LogIgnore)
			{
				dictionary2["logIgnore"] = true;
			}
			return dictionary2;
		}).ToList();
		List<Dictionary<string, object>> value2 = data.Owned.Select(delegate(OwnedItem o)
		{
			Dictionary<string, object> dictionary = new Dictionary<string, object>
			{
				["name"] = o.Name,
				["first"] = o.First,
				["source"] = o.Source
			};
			if (o.Raw != "")
			{
				dictionary["raw"] = o.Raw;
			}
			return dictionary;
		}).ToList();
		Dictionary<string, object> value3 = new Dictionary<string, object>
		{
			["_help"] = "Your blueprint wishlist and pinned recipes. SC Tools keeps this up to date; you do not need to edit it.",
			["showPinned"] = data.ShowPinned,
			["showWishPin"] = data.ShowWishPin,
			["showWikeloPin"] = data.ShowWikeloPin,
			["wishlist"] = value,
			["pins"] = data.Pins.Select(PinToObj).ToList(),
			["wikeloPins"] = data.WikeloPins.Select(PinToObj).ToList(),
			["owned"] = value2,
			["logScan"] = new Dictionary<string, object>
			{
				["last"] = data.LastScan,
				["files"] = data.LogFiles.OrderBy((KeyValuePair<string, string> k) => k.Key).ToDictionary((KeyValuePair<string, string> k) => k.Key, (KeyValuePair<string, string> k) => k.Value)
			}
		};
		SettingsStore.WriteTextSafe(path, JsonSerializer.Serialize(value3, new JsonSerializerOptions
		{
			WriteIndented = true
		}) + Environment.NewLine);
	}

	public static bool AddWish(BlueprintData data, string name, string note = "")
	{
		string nm = (name ?? "").Trim();
		if (nm == "" || data.Wishlist.Any((WishItem w) => NameFold.Fold(w.Name) == NameFold.Fold(nm)))
		{
			return false;
		}
		data.Wishlist.Add(new WishItem
		{
			Name = nm,
			Note = (note ?? "").Trim(),
			Added = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
		});
		return true;
	}

	public static bool RemoveWish(BlueprintData data, string name)
	{
		string i = NameFold.Fold(name);
		return data.Wishlist.RemoveAll((WishItem w) => NameFold.Fold(w.Name) == i) > 0;
	}

	public static bool AddPin(BlueprintData data, string recipeName, bool wikelo = false)
	{
		string nm = (recipeName ?? "").Trim();
		List<PinItem> list = (wikelo ? data.WikeloPins : data.Pins);
		if (nm == "" || list.Count >= 5 || list.Any((PinItem p) => NameFold.Fold(p.Recipe) == NameFold.Fold(nm)))
		{
			return false;
		}
		list.Add(new PinItem
		{
			Recipe = nm
		});
		return true;
	}

	public static bool RemovePin(BlueprintData data, string recipeName, bool wikelo = false)
	{
		List<PinItem> obj = (wikelo ? data.WikeloPins : data.Pins);
		string i = NameFold.Fold(recipeName);
		return obj.RemoveAll((PinItem p) => NameFold.Fold(p.Recipe) == i) > 0;
	}

	public static void SetPinHave(PinItem pin, string matName, double value)
	{
		if (pin != null && !string.IsNullOrEmpty(matName))
		{
			if (value <= 0.0)
			{
				pin.Have.Remove(matName);
			}
			else
			{
				pin.Have[matName] = Math.Round(value, 4);
			}
		}
	}

	public static Tuple<int, int> PinProgress(PinItem pin, Recipe recipe)
	{
		List<RecipeNeed> list = Needs(recipe);
		int num = 0;
		foreach (RecipeNeed item in list)
		{
			if ((pin.Have.TryGetValue(item.Name, out var value) ? value : 0.0) + 0.0001 >= item.Need)
			{
				num++;
			}
		}
		return Tuple.Create(num, list.Count);
	}

	public static bool AddOwnedManual(BlueprintData data, string name)
	{
		string nm = (name ?? "").Trim();
		if (nm == "" || data.Owned.Any((OwnedItem o) => NameFold.Fold(o.Name) == NameFold.Fold(nm)))
		{
			return false;
		}
		data.Owned.Add(new OwnedItem
		{
			Name = nm,
			First = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
			Source = "manual"
		});
		return true;
	}

	public static bool RemoveOwned(BlueprintData data, string name)
	{
		string i = NameFold.Fold(name);
		return data.Owned.RemoveAll((OwnedItem o) => NameFold.Fold(o.Name) == i) > 0;
	}

	public static bool IsOwned(BlueprintData data, string name)
	{
		if (data == null || string.IsNullOrWhiteSpace(name))
		{
			return false;
		}
		string i = NameFold.Fold(name);
		return data.Owned.Any((OwnedItem o) => NameFold.Fold(o.Name) == i);
	}

	public static List<string> ClearOwnedFromWishlist(BlueprintData data)
	{
		List<string> list = new List<string>();
		if (data == null || data.Wishlist.Count == 0 || data.Owned.Count == 0)
		{
			return list;
		}
		HashSet<string> hashSet = new HashSet<string>(from o in data.Owned
			select NameFold.Fold(o.Name) into k
			where k != ""
			select k);
		if (hashSet.Count == 0)
		{
			return list;
		}
		List<WishItem> list2 = new List<WishItem>();
		foreach (WishItem item in data.Wishlist)
		{
			if (hashSet.Contains(NameFold.Fold(item.Name)))
			{
				list.Add(item.Name);
			}
			else
			{
				list2.Add(item);
			}
		}
		if (list.Count > 0)
		{
			data.Wishlist = list2;
		}
		return list;
	}

	public static int AddOwnedFromEvents(BlueprintData data, IEnumerable<LogBlueprintEvent> events, RecipeIndex idx = null)
	{
		int num = 0;
		HashSet<string> hashSet = new HashSet<string>(data.Owned.Select((OwnedItem o) => NameFold.Fold(o.Name)));
		foreach (LogBlueprintEvent item2 in events ?? Enumerable.Empty<LogBlueprintEvent>())
		{
			if (item2 == null || string.IsNullOrWhiteSpace(item2.Name))
			{
				continue;
			}
			string text = item2.Name.Trim();
			if (idx != null && idx.Matcher != null)
			{
				int[] array = idx.Matcher.Match(text);
				if (array.Length == 1)
				{
					text = idx.All[array[0]].Name;
				}
			}
			string item = NameFold.Fold(text);
			if (!hashSet.Contains(item))
			{
				hashSet.Add(item);
				data.Owned.Add(new OwnedItem
				{
					Name = text,
					First = item2.Time,
					Source = "log",
					Raw = ((item2.Name.Trim() == text) ? "" : item2.Name.Trim())
				});
				num++;
			}
		}
		return num;
	}

	public static List<Regex> BuildNoticePatterns(IEnumerable<string> templates)
	{
		List<Tuple<int, Regex>> list = new List<Tuple<int, Regex>>();
		foreach (string item in templates ?? new string[1] { "Received Blueprint: %s" })
		{
			string text = (item ?? "").Trim();
			string[] array = text.Split(new string[1] { "%s" }, StringSplitOptions.None);
			if (array.Length == 2 && Regex.IsMatch(array[0] + array[1], "[\\p{L}\\p{N}]"))
			{
				string pattern = "^" + Regex.Escape(array[0]) + "(?<name>.+?)" + Regex.Escape(array[1]) + "$";
				list.Add(Tuple.Create(text.Length - 2, new Regex(pattern, RegexOptions.Compiled)));
			}
		}
		return (from x in list
			orderby x.Item1 descending
			select x.Item2).ToList();
	}

	public static List<string> GetNoticeTemplates(string folder)
	{
		List<string> list = new List<string> { "Received Blueprint: %s" };
		if (string.IsNullOrEmpty(folder))
		{
			return list;
		}
		string path = Path.Combine(folder, "data", "Localization");
		if (!Directory.Exists(path))
		{
			return list;
		}
		Regex regex = new Regex("(?im)^\\s*" + Regex.Escape("crafting_hud_notification_received_blueprint") + "(?:,[^=\\r\\n]*)?\\s*=([^\\r\\n]*)\\r?$");
		string[] directories = Directory.GetDirectories(path);
		for (int i = 0; i < directories.Length; i++)
		{
			string path2 = Path.Combine(directories[i], "global.ini");
			if (!File.Exists(path2))
			{
				continue;
			}
			try
			{
				Match match = regex.Match(ReadSharedText(path2));
				if (match.Success)
				{
					string text = match.Groups[1].Value.Trim();
					if (text != "" && !list.Contains(text))
					{
						list.Add(text);
					}
				}
			}
			catch
			{
			}
		}
		return list;
	}

	public static string ReadSharedText(string path)
	{
		using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
		using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
		return streamReader.ReadToEnd();
	}

	public static string GetLogHandle(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		Match match = HandleRx.Match(text);
		if (!match.Success)
		{
			return "";
		}
		return match.Groups["h"].Value.Trim();
	}

	public static List<LogBlueprintEvent> ParseBlueprintEvents(string text, List<Regex> patterns = null)
	{
		List<LogBlueprintEvent> list = new List<LogBlueprintEvent>();
		if (string.IsNullOrEmpty(text) || text.IndexOf("<SHUDEvent_OnNotification> Added notification", StringComparison.Ordinal) < 0)
		{
			return list;
		}
		List<Regex> list2 = patterns ?? BuildNoticePatterns(new string[1] { "Received Blueprint: %s" });
		foreach (Match item in NoticeRx.Matches(text))
		{
			string input = item.Groups["text"].Value.Trim();
			foreach (Regex item2 in list2)
			{
				Match match2 = item2.Match(input);
				if (match2.Success)
				{
					string text2 = match2.Groups["name"].Value.Trim();
					if (text2 != "")
					{
						list.Add(new LogBlueprintEvent
						{
							Time = item.Groups["ts"].Value,
							Name = text2
						});
					}
					break;
				}
			}
		}
		return list;
	}

	public static List<string> GetGameLogFiles(string folder)
	{
		List<string> list = new List<string>();
		if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
		{
			return list;
		}
		string path = Path.Combine(folder, "logbackups");
		if (Directory.Exists(path))
		{
			list.AddRange(Directory.GetFiles(path, "*.log").OrderBy<string, string>((string f) => f, StringComparer.OrdinalIgnoreCase));
		}
		string text = Path.Combine(folder, "Game.log");
		if (File.Exists(text))
		{
			list.Add(text);
		}
		return list;
	}

	public static LogScanResult ScanGameLogs(string folder, Dictionary<string, string> known = null, bool full = false, string onlyHandle = "")
	{
		LogScanResult logScanResult = new LogScanResult
		{
			Folder = (folder ?? "")
		};
		if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
		{
			logScanResult.Error = "The game folder does not exist: " + folder;
			return logScanResult;
		}
		logScanResult.Templates = GetNoticeTemplates(folder);
		List<Regex> patterns = BuildNoticePatterns(logScanResult.Templates);
		string text = (onlyHandle ?? "").Trim();
		foreach (string gameLogFile in GetGameLogFiles(folder))
		{
			string fileName = Path.GetFileName(gameLogFile);
			bool flag = string.Equals(fileName, "Game.log", StringComparison.OrdinalIgnoreCase) && !string.Equals(Path.GetFileName(Path.GetDirectoryName(gameLogFile)), "logbackups", StringComparison.OrdinalIgnoreCase);
			LogFileResult logFileResult = new LogFileResult
			{
				Name = fileName,
				Live = flag
			};
			try
			{
				FileInfo fileInfo = new FileInfo(gameLogFile);
				logFileResult.Stamp = fileInfo.Length + ":" + fileInfo.LastWriteTimeUtc.Ticks;
				if (!full && !flag && known != null && known.TryGetValue(fileName, out var value) && value == logFileResult.Stamp)
				{
					logFileResult.Status = "known";
					logScanResult.Files.Add(logFileResult);
					continue;
				}
				string text2 = ReadSharedText(gameLogFile);
				logFileResult.Handle = GetLogHandle(text2);
				if (text != "" && logFileResult.Handle != "" && !string.Equals(logFileResult.Handle, text, StringComparison.OrdinalIgnoreCase))
				{
					logFileResult.Status = "other";
					logScanResult.Files.Add(logFileResult);
					continue;
				}
				foreach (LogBlueprintEvent item in ParseBlueprintEvents(text2, patterns))
				{
					item.File = fileName;
					logScanResult.Events.Add(item);
					logFileResult.Count++;
				}
			}
			catch (Exception ex)
			{
				logFileResult.Status = "error";
				logFileResult.Error = ex.Message;
			}
			logScanResult.Files.Add(logFileResult);
		}
		logScanResult.Ok = true;
		return logScanResult;
	}

	public static List<string> MatchingWikeloIngredients(Recipe r, string query)
	{
		List<string> list = new List<string>();
		if (r == null)
		{
			return list;
		}
		string text = NameFold.Fold(query ?? "");
		if (text == "")
		{
			return list;
		}
		foreach (RecipeNeed item in Needs(r))
		{
			if (NameFold.Fold(item.Name).Contains(text))
			{
				list.Add(item.Name);
			}
		}
		return list;
	}

	public static List<Recipe> FilterWikelo(RecipeIndex recipes, string query)
	{
		if (recipes == null || recipes.Wikelo == null)
		{
			return new List<Recipe>();
		}
		string q = NameFold.Fold(query ?? "");
		return recipes.Wikelo.Where(delegate(Recipe r)
		{
			if (q == "")
			{
				return true;
			}
			if (NameFold.Fold(r.Name + " " + r.Contract).Contains(q))
			{
				return true;
			}
			if (r.Gives != null && r.Gives.Any((string g) => NameFold.Fold(g).Contains(q)))
			{
				return true;
			}
			return (r.Bp != null && r.Bp.Any((string b) => NameFold.Fold(b).Contains(q))) || Needs(r).Any((RecipeNeed n) => NameFold.Fold(n.Name).Contains(q));
		}).OrderBy<Recipe, string>((Recipe r) => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private static List<List<string>> ReadMissionContractIds(JsonElement e)
	{
		var result = new List<List<string>>();
		foreach (JsonElement row in J.Arr(e, "missionContractIds"))
		{
			var ids = new List<string>();
			if (row.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement id in row.EnumerateArray())
				{
					string t = J.Text(id);
					if (t != "") ids.Add(t);
				}
			}
			else
			{
				string t = J.Text(row);
				if (t != "") ids.Add(t);
			}
			result.Add(ids);
		}
		return result;
	}
}
