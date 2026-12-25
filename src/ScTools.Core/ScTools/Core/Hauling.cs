using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ScTools.Core;

public static class Hauling
{
	public sealed class MoneyTotals
	{
		public double Paid;

		public double Payout;

		public double Profit;

		public int PaidCount;

		public int KnownCount;

		public int ProfitCount;

		public int Unknown;
	}

	public const int MaxScu = 1000000;

	public static UexPriceDb ReadUexPrices(string path)
	{
		UexPriceDb uexPriceDb = new UexPriceDb();
		if (!File.Exists(path))
		{
			uexPriceDb.Error = "the price file is missing (data\\uex-prices.json).";
			return uexPriceDb;
		}
		JsonDocument jsonDocument;
		try
		{
			jsonDocument = J.ParseFile(path);
		}
		catch (Exception ex)
		{
			uexPriceDb.Error = ex.Message;
			return uexPriceDb;
		}
		using (jsonDocument)
		{
			JsonElement rootElement = jsonDocument.RootElement;
			uexPriceDb.Date = J.Str(rootElement, "date");
			uexPriceDb.Credit = J.Str(rootElement, "credit");
			foreach (JsonElement item in J.Arr(rootElement, "commodities"))
			{
				if (!J.IsObj(item) || J.Str(item, "name") == "")
				{
					continue;
				}
				UexCommodity uexCommodity = new UexCommodity
				{
					Id = J.Int(item, "id"),
					Name = J.Str(item, "name"),
					Code = J.Str(item, "code")
				};
				uexPriceDb.Commodities.Add(uexCommodity);
				string[] array = new string[2]
				{
					Names.Key(uexCommodity.Name),
					Names.Key(uexCommodity.Code)
				};
				foreach (string text in array)
				{
					if (text != "" && !uexPriceDb.ComByKey.ContainsKey(text))
					{
						uexPriceDb.ComByKey[text] = uexCommodity;
					}
				}
			}
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			foreach (JsonElement item2 in J.Arr(rootElement, "terminals"))
			{
				if (!J.IsObj(item2) || J.Str(item2, "name") == "")
				{
					continue;
				}
				string text2 = J.Str(item2, "nick");
				if (text2 == "")
				{
					text2 = J.Str(item2, "name");
				}
				UexTerminal uexTerminal = new UexTerminal
				{
					Id = J.Int(item2, "id"),
					Name = J.Str(item2, "name"),
					Nick = text2,
					Display = J.Str(item2, "display"),
					System = J.Str(item2, "system")
				};
				uexPriceDb.Terminals.Add(uexTerminal);
				string[] array = new string[3]
				{
					Names.Key(uexTerminal.Name),
					Names.Key(uexTerminal.Nick),
					Names.Key(uexTerminal.Display)
				};
				foreach (string text3 in array)
				{
					if (!(text3 == ""))
					{
						if (dictionary.ContainsKey(text3) && dictionary[text3] != uexTerminal.Id)
						{
							uexPriceDb.TermAmbiguous.Add(text3);
						}
						else if (!dictionary.ContainsKey(text3))
						{
							dictionary[text3] = uexTerminal.Id;
							uexPriceDb.TermByKey[text3] = uexTerminal;
						}
					}
				}
			}
			foreach (string termAmbiguou in uexPriceDb.TermAmbiguous)
			{
				uexPriceDb.TermByKey.Remove(termAmbiguou);
			}
			foreach (JsonElement item3 in J.Arr(rootElement, "prices"))
			{
				if (item3.ValueKind == JsonValueKind.Array)
				{
					JsonElement[] array2 = item3.EnumerateArray().ToArray();
					if (array2.Length >= 4)
					{
						uexPriceDb.Prices[(int)J.NumOf(array2[0]) + "|" + (int)J.NumOf(array2[1])] = new double[2]
						{
							J.NumOf(array2[2]),
							J.NumOf(array2[3])
						};
					}
				}
			}
			uexPriceDb.Ok = uexPriceDb.Commodities.Count > 0 && uexPriceDb.Terminals.Count > 0;
			if (!uexPriceDb.Ok)
			{
				uexPriceDb.Error = "the price file has no commodities or terminals.";
			}
		}
		return uexPriceDb;
	}

	public static UexCommodity FindCommodity(UexPriceDb px, string text)
	{
		if (px == null || !px.Ok)
		{
			return null;
		}
		string text2 = Names.Key(text);
		if (text2 == "")
		{
			return null;
		}
		if (!px.ComByKey.TryGetValue(text2, out var value))
		{
			return null;
		}
		return value;
	}

	public static UexTerminal FindTerminal(UexPriceDb px, string text)
	{
		if (px == null || !px.Ok)
		{
			return null;
		}
		string text2 = Names.Key(text);
		if (text2 == "" || px.TermAmbiguous.Contains(text2))
		{
			return null;
		}
		if (px.TermByKey.TryGetValue(text2, out var value))
		{
			return value;
		}
		if (text2.Length < 4)
		{
			return null;
		}
		Dictionary<int, UexTerminal> dictionary = new Dictionary<int, UexTerminal>();
		foreach (UexTerminal terminal in px.Terminals)
		{
			string[] array = new string[3] { terminal.Name, terminal.Nick, terminal.Display };
			foreach (string text3 in array)
			{
				if ((" " + Names.Key(text3) + " ").Contains(" " + text2 + " "))
				{
					dictionary[terminal.Id] = terminal;
				}
			}
		}
		if (dictionary.Count != 1)
		{
			return null;
		}
		return dictionary.Values.First();
	}

	public static List<string> Destinations(UexPriceDb px)
	{
		if (px == null || !px.Ok)
		{
			return new List<string>();
		}
		return px.Terminals.Select((UexTerminal t) => t.Nick).Distinct().OrderBy<string, string>((string x) => x, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	public static List<string> Commodities(UexPriceDb px)
	{
		if (px == null || !px.Ok)
		{
			return new List<string>();
		}
		return (from c in px.Commodities
			select c.Name into x
			where !string.IsNullOrWhiteSpace(x)
			select x).Distinct<string>(StringComparer.OrdinalIgnoreCase).OrderBy<string, string>((string x) => x, StringComparer.OrdinalIgnoreCase).ToList();
	}

	public static bool TryMoney(string value, out double? result)
	{
		result = null;
		if (value == null)
		{
			return true;
		}
		string text = value.Trim();
		if (text == "")
		{
			return true;
		}
		text = text.Replace(",", "").Replace("aUEC", "").Replace("auec", "")
			.Trim();
		if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) || result2 < 0.0)
		{
			return false;
		}
		result = result2;
		return true;
	}

	public static HaulEstimate Estimate(UexPriceDb px, HaulLoad load)
	{
		HaulEstimate haulEstimate = new HaulEstimate();
		if (load == null)
		{
			return haulEstimate;
		}
		haulEstimate.Paid = load.Paid;
		haulEstimate.AutoFees = load.AutoLoadCost.GetValueOrDefault() + load.AutoUnloadCost.GetValueOrDefault();
		if (load.SellPrice.HasValue)
		{
			haulEstimate.Known = true;
			haulEstimate.PerScu = load.SellPrice.Value;
			haulEstimate.From = "yours";
		}
		else if (px == null || !px.Ok)
		{
			haulEstimate.Note = "No price list.";
		}
		else
		{
			UexTerminal uexTerminal = FindTerminal(px, load.Destination);
			UexCommodity uexCommodity = FindCommodity(px, load.Commodity);
			if (uexTerminal != null)
			{
				haulEstimate.Terminal = uexTerminal.Nick;
			}
			if (uexCommodity == null)
			{
				haulEstimate.Note = load.Commodity + " is not in the UEX commodity list.";
			}
			else if (uexTerminal == null)
			{
				haulEstimate.Note = "\"" + load.Destination + "\" is not a UEX terminal name (pick one from the list for a price).";
			}
			else
			{
				double[] value = null;
				px.Prices.TryGetValue(uexCommodity.Id + "|" + uexTerminal.Id, out value);
				if (value != null && value[0] > 0.0)
				{
					haulEstimate.Known = true;
					haulEstimate.PerScu = value[0];
					haulEstimate.From = "sell";
				}
				else if (value != null && value[1] > 0.0)
				{
					haulEstimate.Known = true;
					haulEstimate.PerScu = value[1];
					haulEstimate.From = "average";
				}
				else
				{
					haulEstimate.Note = "No UEX sell price for " + uexCommodity.Name + " at " + uexTerminal.Nick + ".";
				}
			}
		}
		if (haulEstimate.Known)
		{
			haulEstimate.Payout = Math.Round(haulEstimate.PerScu * (double)load.Scu, 2, MidpointRounding.ToEven);
			double num = load.AutoLoadCost.GetValueOrDefault() + load.AutoUnloadCost.GetValueOrDefault();
			if (haulEstimate.Paid.HasValue || num > 0.0)
			{
				haulEstimate.Profit = Math.Round(haulEstimate.Payout - haulEstimate.Paid.GetValueOrDefault() - num, 2, MidpointRounding.ToEven);
			}
		}
		return haulEstimate;
	}

	public static string EstimateText(HaulEstimate e)
	{
		List<string> list = new List<string>();
		if (e.Paid.HasValue)
		{
			list.Add("Paid " + Fmt.Auec(e.Paid.Value));
		}
		if (e.Known)
		{
			string text = ((e.From == "yours") ? "your price" : ((e.From == "average") ? "UEX 15-day avg" : "UEX"));
			list.Add("est. " + Fmt.Auec(e.Payout) + " (" + text + " " + Fmt.Auec(e.PerScu) + "/SCU)");
			if (e.Profit.HasValue)
			{
				list.Add("profit " + Fmt.Auec(e.Profit.Value, sign: true));
			}
		}
		if (e.AutoFees > 0.0)
		{
			list.Insert(Math.Min(list.Count, e.Paid.HasValue ? 1 : 0), "auto-load/unload " + Fmt.Auec(e.AutoFees));
		}
		else if (e.Note != "")
		{
			list.Add(e.Note);
		}
		return string.Join(" | ", list);
	}

	public static MoneyTotals Totals(UexPriceDb px, IEnumerable<HaulLoad> loads)
	{
		MoneyTotals moneyTotals = new MoneyTotals();
		foreach (HaulLoad item in loads ?? Enumerable.Empty<HaulLoad>())
		{
			if (item != null)
			{
				HaulEstimate haulEstimate = Estimate(px, item);
				if (haulEstimate.Paid.HasValue)
				{
					moneyTotals.Paid += haulEstimate.Paid.Value;
					moneyTotals.PaidCount++;
				}
				if (haulEstimate.Known)
				{
					moneyTotals.Payout += haulEstimate.Payout;
					moneyTotals.KnownCount++;
				}
				else
				{
					moneyTotals.Unknown++;
				}
				if (haulEstimate.Profit.HasValue)
				{
					moneyTotals.Profit += haulEstimate.Profit.Value;
					moneyTotals.ProfitCount++;
				}
			}
		}
		return moneyTotals;
	}

	private static string Collapse(string s)
	{
		return Regex.Replace((s ?? "").Trim(), "\\s+", " ");
	}

	public static HaulLoad NewLoad(string commodity, string scu, string destination, out string error, string id = "", bool delivered = false, string paid = null, string sellPrice = null, string origin = null, string autoLoadCost = null, string autoUnloadCost = null)
	{
		error = "";
		string text = Collapse(commodity);
		string text2 = Collapse(destination);
		if (text == "")
		{
			error = "Type what you are hauling (the commodity).";
			return null;
		}
		if (text.Length > 60)
		{
			error = "The commodity is too long (60 characters at most).";
			return null;
		}
		if (text2 == "")
		{
			error = "Type where it goes (the destination).";
			return null;
		}
		if (text2.Length > 80)
		{
			error = "The destination is too long (80 characters at most).";
			return null;
		}
		if (!double.TryParse((scu ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			error = "SCU must be a number.";
			return null;
		}
		if (result != Math.Floor(result) || result < 1.0 || result > 1000000.0)
		{
			error = "SCU must be a whole number from 1 to 1,000,000.";
			return null;
		}
		if (!TryMoney(paid, out var result2))
		{
			error = "Paid must be a number (aUEC), not negative.";
			return null;
		}
		if (!TryMoney(sellPrice, out var result3))
		{
			error = "The sell price must be a number (aUEC), not negative.";
			return null;
		}
		string text3 = Collapse(origin);
		if (text3.Length > 80)
		{
			error = "The starting point is too long (80 characters at most).";
			return null;
		}
		if (!TryMoney(autoLoadCost, out var result4))
		{
			error = "Auto-load cost must be a number (aUEC), not negative.";
			return null;
		}
		if (!TryMoney(autoUnloadCost, out var result5))
		{
			error = "Auto-unload cost must be a number (aUEC), not negative.";
			return null;
		}
		if (id == "")
		{
			id = Guid.NewGuid().ToString("N").Substring(0, 12);
		}
		return new HaulLoad
		{
			Id = id,
			Commodity = text,
			Scu = (int)result,
			Destination = text2,
			Delivered = delivered,
			Paid = result2,
			SellPrice = result3,
			Origin = text3,
			AutoLoadCost = result4,
			AutoUnloadCost = result5
		};
	}

	public static List<HaulLoad> ReadHauling(string path, out int skipped)
	{
		skipped = 0;
		List<HaulLoad> list = new List<HaulLoad>();
		if (!File.Exists(path))
		{
			return list;
		}
		JsonDocument jsonDocument;
		try
		{
			jsonDocument = J.ParseFile(path);
		}
		catch
		{
			return list;
		}
		using (jsonDocument)
		{
			HashSet<string> hashSet = new HashSet<string>();
			foreach (JsonElement item in J.Arr(jsonDocument.RootElement, "loads"))
			{
				if (J.IsObj(item))
				{
					string text = J.Str(item, "id");
					if (hashSet.Contains(text))
					{
						text = "";
					}
					string text2 = (J.Has(item, "paid") ? J.Str(item, "paid") : null);
					string text3 = (J.Has(item, "sellPrice") ? J.Str(item, "sellPrice") : null);
					if (text2 != null && !TryMoney(text2, out var result))
					{
						text2 = null;
					}
					if (text3 != null && !TryMoney(text3, out result))
					{
						text3 = null;
					}
					string text4 = (J.Has(item, "autoLoadCost") ? J.Str(item, "autoLoadCost") : null);
					string text5 = (J.Has(item, "autoUnloadCost") ? J.Str(item, "autoUnloadCost") : null);
					if (text4 != null && !TryMoney(text4, out result))
					{
						text4 = null;
					}
					if (text5 != null && !TryMoney(text5, out result))
					{
						text5 = null;
					}
					string error;
					HaulLoad haulLoad = NewLoad(J.Str(item, "commodity"), J.Str(item, "scu"), J.Str(item, "destination"), out error, text, J.Bool(item, "delivered").GetValueOrDefault(), text2, text3, J.Str(item, "origin"), text4, text5);
					if (haulLoad == null)
					{
						skipped++;
						continue;
					}
					hashSet.Add(haulLoad.Id);
					list.Add(haulLoad);
				}
			}
			return list;
		}
	}

	private static string Q(string s)
	{
		return JsonSerializer.Serialize(s ?? "");
	}

	private static string N(double v)
	{
		return v.ToString(CultureInfo.InvariantCulture);
	}

	public static string ToJson(IEnumerable<HaulLoad> loads)
	{
		List<string> list = new List<string>();
		foreach (HaulLoad item in loads ?? Enumerable.Empty<HaulLoad>())
		{
			if (item != null)
			{
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.Append("{\"id\":").Append(Q(item.Id)).Append(",\"commodity\":")
					.Append(Q(item.Commodity))
					.Append(",\"scu\":")
					.Append(item.Scu)
					.Append(",\"destination\":")
					.Append(Q(item.Destination))
					.Append(",\"delivered\":")
					.Append(item.Delivered ? "true" : "false");
				if (item.Paid.HasValue)
				{
					stringBuilder.Append(",\"paid\":").Append(N(item.Paid.Value));
				}
				if (item.SellPrice.HasValue)
				{
					stringBuilder.Append(",\"sellPrice\":").Append(N(item.SellPrice.Value));
				}
				if (!string.IsNullOrWhiteSpace(item.Origin))
				{
					stringBuilder.Append(",\"origin\":").Append(Q(item.Origin));
				}
				if (item.AutoLoadCost.HasValue)
				{
					stringBuilder.Append(",\"autoLoadCost\":").Append(N(item.AutoLoadCost.Value));
				}
				if (item.AutoUnloadCost.HasValue)
				{
					stringBuilder.Append(",\"autoUnloadCost\":").Append(N(item.AutoUnloadCost.Value));
				}
				stringBuilder.Append("}");
				list.Add(stringBuilder.ToString());
			}
		}
		string newLine = Environment.NewLine;
		string text = ((list.Count > 0) ? (newLine + "    " + string.Join("," + newLine + "    ", list) + newLine + "  ") : "");
		return "{" + newLine + "  \"_help\": " + Q("Your hauling loads (SC Tools v1.3.1). Change them in the hauling manager (drawer, Hauling page, or its hotkey). paid = aUEC paid for the whole load; sellPrice = your own sell price per SCU (both optional).") + "," + newLine + "  \"loads\": [" + text + "]" + newLine + "}" + newLine;
	}
}
