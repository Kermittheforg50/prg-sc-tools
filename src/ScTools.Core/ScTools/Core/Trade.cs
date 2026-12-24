using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ScTools.Core;

public static class Trade
{
	public sealed class HaulLeg
	{
		public TradePair Pair;

		public int Scu;

		public double Cost;

		public double Sale;

		public double Profit;

		public double PerScu;

		public string Limit = "";

		public double CapitalBefore;

		public double CapitalAfter;
	}

	public sealed class HaulPlan
	{
		public List<HaulLeg> Legs = new List<HaulLeg>();

		public double Profit;

		public double FinalCapital;

		public double Start;

		public double Scu;
	}

	public sealed class HaulOptions
	{
		public int MaxLegs = 1;

		public int StartTerminalId;

		public int Top = 5;

		public bool AutoLoadOnly;
	}

	public const int HaulPlanMaxLegs = 5;

	public static TradeDb ReadTradeDb(string path)
	{
		TradeDb tradeDb = new TradeDb();
		if (!File.Exists(path))
		{
			tradeDb.Error = "the trade price file is missing (data\\uex-trade-prices.json).";
			return tradeDb;
		}
		JsonDocument jsonDocument;
		try
		{
			jsonDocument = J.ParseFile(path);
		}
		catch (Exception ex)
		{
			tradeDb.Error = "the trade price file could not be read (" + ex.Message + ").";
			return tradeDb;
		}
		using (jsonDocument)
		{
			JsonElement rootElement = jsonDocument.RootElement;
			tradeDb.Date = J.Str(rootElement, "date");
			tradeDb.FetchedUtc = J.Str(rootElement, "fetchedUtc");
			tradeDb.NewestUtc = J.Str(rootElement, "newestReportUtc");
			tradeDb.Credit = J.Str(rootElement, "credit");
			foreach (JsonElement item2 in J.Arr(rootElement, "commodities"))
			{
				if (J.IsObj(item2) && !(J.Str(item2, "name") == ""))
				{
					int id = J.Int(item2, "id");
					tradeDb.Commodities[id.ToString(CultureInfo.InvariantCulture)] = new TradeCommodity
					{
						Id = id,
						Name = J.Str(item2, "name"),
						Illegal = (J.Int(item2, "ill") != 0)
					};
				}
			}
			foreach (JsonElement item3 in J.Arr(rootElement, "terminals"))
			{
				if (J.IsObj(item3) && !(J.Str(item3, "name") == ""))
				{
					int id2 = J.Int(item3, "id");
					string text = J.Str(item3, "system");
					string text2 = J.Str(item3, "place");
					string key = Names.Key(text) + "|" + ((text2 != "") ? Names.Key(text2) : ("#" + id2.ToString(CultureInfo.InvariantCulture)));
					tradeDb.Terminals[id2.ToString(CultureInfo.InvariantCulture)] = new TradeTerminal
					{
						Id = id2,
						Name = J.Str(item3, "name"),
						System = text,
						Place = text2,
						Key = key,
						AutoLoad = AutoLoadStations.IsAutoLoad(item3, id2)
					};
				}
			}
			Dictionary<string, List<Tuple<TradeTerminal, double, double, long>>> dictionary = new Dictionary<string, List<Tuple<TradeTerminal, double, double, long>>>();
			Dictionary<string, List<Tuple<TradeTerminal, double, long>>> dictionary2 = new Dictionary<string, List<Tuple<TradeTerminal, double, long>>>();
			foreach (JsonElement item4 in J.Arr(rootElement, "rows"))
			{
				if (item4.ValueKind != JsonValueKind.Array)
				{
					continue;
				}
				JsonElement[] array = item4.EnumerateArray().ToArray();
				if (array.Length < 6)
				{
					continue;
				}
				string key2 = ((int)J.NumOf(array[0])).ToString(CultureInfo.InvariantCulture);
				string key3 = ((int)J.NumOf(array[1])).ToString(CultureInfo.InvariantCulture);
				if (!tradeDb.Commodities.ContainsKey(key2) || !tradeDb.Terminals.ContainsKey(key3))
				{
					continue;
				}
				tradeDb.Rows++;
				double num = J.NumOf(array[2]);
				double num2 = J.NumOf(array[3]);
				double num3 = J.NumOf(array[4]);
				long num4 = (long)J.NumOf(array[5]);
				if (num > 0.0 && num2 > 0.0)
				{
					if (!dictionary.ContainsKey(key2))
					{
						dictionary[key2] = new List<Tuple<TradeTerminal, double, double, long>>();
					}
					dictionary[key2].Add(Tuple.Create(tradeDb.Terminals[key3], num, num2, num4));
				}
				if (num3 > 0.0)
				{
					if (!dictionary2.ContainsKey(key2))
					{
						dictionary2[key2] = new List<Tuple<TradeTerminal, double, long>>();
					}
					dictionary2[key2].Add(Tuple.Create(tradeDb.Terminals[key3], num3, num4));
				}
			}
			Dictionary<int, TradeTerminal> dictionary3 = new Dictionary<int, TradeTerminal>();
			foreach (string item5 in dictionary.Keys.ToList())
			{
				TradeCommodity tradeCommodity = tradeDb.Commodities[item5];
				if (tradeCommodity.Illegal || !dictionary2.ContainsKey(item5))
				{
					continue;
				}
				foreach (Tuple<TradeTerminal, double, double, long> item6 in dictionary[item5])
				{
					foreach (Tuple<TradeTerminal, double, long> item7 in dictionary2[item5])
					{
						if (item7.Item1.Id != item6.Item1.Id && !(item7.Item1.System != item6.Item1.System) && !(item7.Item2 <= item6.Item2))
						{
							TradePair item = new TradePair
							{
								Com = tradeCommodity.Name,
								BuyT = item6.Item1,
								SellT = item7.Item1,
								Buy = item6.Item2,
								Sell = item7.Item2,
								Stock = item6.Item3,
								BuyTs = item6.Item4,
								SellTs = item7.Item3
							};
							tradeDb.Pairs.Add(item);
							dictionary3[item6.Item1.Id] = item6.Item1;
							if (!tradeDb.ByPlace.ContainsKey(item6.Item1.Key))
							{
								tradeDb.ByPlace[item6.Item1.Key] = new List<TradePair>();
							}
							tradeDb.ByPlace[item6.Item1.Key].Add(item);
						}
					}
				}
			}
			tradeDb.BuyTerminals = dictionary3.Values.OrderBy<TradeTerminal, string>((TradeTerminal x) => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
			tradeDb.Ok = tradeDb.Pairs.Count > 0;
			if (!tradeDb.Ok)
			{
				tradeDb.Error = "the trade price file has no buy and sell pairs.";
			}
		}
		return tradeDb;
	}

	public static HaulLeg Leg(TradePair pair, double capital, int capacity)
	{
		if (pair == null || capacity < 1 || capital < pair.Buy)
		{
			return null;
		}
		double num = Math.Floor(capital / pair.Buy);
		double val = Math.Floor(pair.Stock);
		double num2 = Math.Min(capacity, Math.Min(num, val));
		if (num2 < 1.0)
		{
			return null;
		}
		string limit = "cargo space";
		if (num2 < (double)capacity)
		{
			limit = ((num2 == num) ? "your money" : "the terminal stock");
		}
		double num3 = num2 * pair.Buy;
		double num4 = num2 * pair.Sell;
		return new HaulLeg
		{
			Pair = pair,
			Scu = (int)num2,
			Cost = num3,
			Sale = num4,
			Profit = num4 - num3,
			PerScu = pair.Sell - pair.Buy,
			Limit = limit,
			CapitalBefore = capital,
			CapitalAfter = capital + num4 - num3
		};
	}

	private static bool LegAllowed(TradePair p, HaulOptions o)
	{
		if (o.AutoLoadOnly)
		{
			if (p.BuyT.AutoLoad)
			{
				return p.SellT.AutoLoad;
			}
			return false;
		}
		return true;
	}

	public static List<HaulPlan> Plans(TradeDb db, double capital, int capacity, HaulOptions opt = null)
	{
		HaulOptions haulOptions = opt ?? new HaulOptions();
		List<HaulPlan> list = new List<HaulPlan>();
		if (db == null || !db.Ok || capital <= 0.0 || capacity < 1)
		{
			return list;
		}
		int num = Math.Max(1, Math.Min(5, haulOptions.MaxLegs));
		List<HaulLeg> list2 = new List<HaulLeg>();
		foreach (TradePair pair in db.Pairs)
		{
			if ((haulOptions.StartTerminalId <= 0 || pair.BuyT.Id == haulOptions.StartTerminalId) && LegAllowed(pair, haulOptions))
			{
				HaulLeg haulLeg = Leg(pair, capital, capacity);
				if (haulLeg != null && haulLeg.Profit > 0.0)
				{
					list2.Add(haulLeg);
				}
			}
		}
		list2 = list2.OrderByDescending((HaulLeg x) => x.Profit).Take(40).ToList();
		List<HaulPlan> list3 = new List<HaulPlan>();
		foreach (HaulLeg item in list2)
		{
			List<HaulLeg> list4 = new List<HaulLeg> { item };
			double capitalAfter = item.CapitalAfter;
			string key = item.Pair.SellT.Key;
			for (int i = 2; i <= num; i++)
			{
				if (!db.ByPlace.ContainsKey(key))
				{
					break;
				}
				HaulLeg haulLeg2 = null;
				foreach (TradePair item2 in db.ByPlace[key])
				{
					if (LegAllowed(item2, haulOptions))
					{
						HaulLeg haulLeg3 = Leg(item2, capitalAfter, capacity);
						if (haulLeg3 != null && (haulLeg2 == null || haulLeg3.Profit > haulLeg2.Profit))
						{
							haulLeg2 = haulLeg3;
						}
					}
				}
				if (haulLeg2 == null || haulLeg2.Profit <= 0.0)
				{
					break;
				}
				list4.Add(haulLeg2);
				capitalAfter = haulLeg2.CapitalAfter;
				key = haulLeg2.Pair.SellT.Key;
			}
			list3.Add(new HaulPlan
			{
				Legs = list4,
				Profit = capitalAfter - capital,
				FinalCapital = capitalAfter,
				Start = capital,
				Scu = ((IEnumerable<HaulLeg>)list4).Sum((Func<HaulLeg, double>)((HaulLeg x) => x.Scu))
			});
		}
		List<HashSet<string>> list5 = new List<HashSet<string>>();
		foreach (HaulPlan item3 in list3.OrderByDescending((HaulPlan x) => x.Profit))
		{
			if (list.Count >= haulOptions.Top)
			{
				break;
			}
			HashSet<string> set = new HashSet<string>(item3.Legs.Select((HaulLeg x) => x.Pair.Com + "|" + x.Pair.BuyT.Id + "|" + x.Pair.SellT.Id));
			if (!list5.Any((HashSet<string> ks) => set.All(ks.Contains)))
			{
				list.Add(item3);
				list5.Add(set);
			}
		}
		return list;
	}

	public static string Place(TradeTerminal t)
	{
		string name = t.Name;
		string text = t.System;
		if (!string.IsNullOrEmpty(t.Place) && name.IndexOf(t.Place, StringComparison.Ordinal) < 0)
		{
			text = t.System + ", " + t.Place;
		}
		else if (!string.IsNullOrEmpty(t.Place))
		{
			text = t.System;
		}
		if (!(text != ""))
		{
			return name;
		}
		return name + " (" + text + ")";
	}

	private static string AutoTag(TradeTerminal t)
	{
		if (!t.AutoLoad)
		{
			return "";
		}
		return " [auto-load]";
	}

	public static string Disclaimer(TradeDb db)
	{
		string text = ((db != null && db.Date != "") ? db.Date : "unknown date");
		return "These are UEX prices from a snapshot taken " + text + ". Players report them, so they may have changed in game: check the terminal before you buy. Sell prices are what players saw; a big load can push the price down. Travel time is not counted, so a close pair may beat a far one. Illegal goods and trips between star systems are left out.";
	}

	public static List<string> PlanLines(TradeDb db, List<HaulPlan> plans, double capital, int capacity, int maxLegs, bool autoLoadOnly = false)
	{
		List<string> list = new List<string>();
		if (db == null || !db.Ok)
		{
			list.Add("The UEX trade prices could not be read: " + ((db != null) ? db.Error : "not loaded."));
			return list;
		}
		string text = (autoLoadOnly ? " Auto-load stations only." : "");
		if (plans.Count == 0)
		{
			list.Add("No profitable haul found for " + Fmt.Auec(capital) + " aUEC and " + capacity + " SCU in the " + db.Date + " UEX prices." + text);
			list.Add(autoLoadOnly ? "Try more money, a bigger ship, another start place, Anywhere, or turn off Auto-load stations only." : "Try more money, a bigger ship, another start place or Anywhere.");
		}
		else
		{
			list.Add("Best hauls for " + Fmt.Auec(capital) + " aUEC and " + capacity + " SCU, up to " + maxLegs + " leg(s)." + text + " UEX prices of " + db.Date + ":");
		}
		int num = 0;
		foreach (HaulPlan plan in plans)
		{
			num++;
			list.Add("");
			string text2 = ((plan.Start > 0.0) ? (" (" + Math.Round(100.0 * plan.Profit / plan.Start, 0, MidpointRounding.ToEven).ToString(CultureInfo.InvariantCulture) + "% on your money)") : "");
			list.Add("PLAN " + num + ": " + Fmt.Auec(plan.Profit, sign: true) + " aUEC in " + plan.Legs.Count + " leg(s)" + text2 + ". You end with " + Fmt.Auec(plan.FinalCapital) + " aUEC.");
			int num2 = 0;
			foreach (HaulLeg leg in plan.Legs)
			{
				num2++;
				list.Add("  Leg " + num2 + ": buy " + leg.Scu + " SCU " + leg.Pair.Com + " at " + Place(leg.Pair.BuyT) + AutoTag(leg.Pair.BuyT) + " for " + Fmt.Auec(leg.Pair.Buy) + " each = " + Fmt.Auec(leg.Cost) + " aUEC");
				list.Add("         sell at " + Place(leg.Pair.SellT) + AutoTag(leg.Pair.SellT) + " for " + Fmt.Auec(leg.Pair.Sell) + " each = " + Fmt.Auec(leg.Sale) + " aUEC");
				list.Add("         profit " + Fmt.Auec(leg.Profit, sign: true) + " aUEC, " + Fmt.Auec(leg.PerScu) + " per SCU. Limited by " + leg.Limit + ". Prices seen: buy " + Fmt.TradeDay(leg.Pair.BuyTs) + ", sell " + Fmt.TradeDay(leg.Pair.SellTs) + ".");
			}
		}
		list.Add("");
		list.Add(Disclaimer(db));
		return list;
	}
}
