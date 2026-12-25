using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ScTools.Core;

public static class ShipPrices
{
	public static ShipPriceDb Read(string path)
	{
		ShipPriceDb shipPriceDb = new ShipPriceDb();
		if (!File.Exists(path))
		{
			shipPriceDb.Error = "the ship price file is missing (data\\uex-ship-prices.json).";
			return shipPriceDb;
		}
		try
		{
			shipPriceDb.Doc = J.ParseFile(path);
		}
		catch (Exception ex)
		{
			shipPriceDb.Error = "the ship price file could not be read (" + ex.Message + ").";
			return shipPriceDb;
		}
		JsonElement rootElement = shipPriceDb.Doc.RootElement;
		shipPriceDb.Date = J.Str(rootElement, "date");
		shipPriceDb.FetchedUtc = J.Str(rootElement, "fetchedUtc");
		shipPriceDb.NewestUtc = J.Str(rootElement, "newestReportUtc");
		shipPriceDb.Credit = J.Str(rootElement, "credit");
		shipPriceDb.Ships = (from s in J.Arr(rootElement, "ships")
			where J.IsObj(s) && J.Str(s, "name") != ""
			select s).ToList();
		foreach (JsonElement ship in shipPriceDb.Ships)
		{
			shipPriceDb.ById[J.Str(ship, "id")] = ship;
			string[] array = new string[2]
			{
				J.Str(ship, "full"),
				J.Str(ship, "name")
			};
			for (int i = 0; i < array.Length; i++)
			{
				string text = Names.Key(array[i]);
				if (text != "" && !shipPriceDb.ByKey.ContainsKey(text))
				{
					shipPriceDb.ByKey[text] = ship;
				}
			}
		}
		Tuple<string, Dictionary<string, List<JsonElement>>>[] array2 = new Tuple<string, Dictionary<string, List<JsonElement>>>[2]
		{
			Tuple.Create("buy", shipPriceDb.Buy),
			Tuple.Create("rent", shipPriceDb.Rent)
		};
		foreach (Tuple<string, Dictionary<string, List<JsonElement>>> tuple in array2)
		{
			foreach (JsonElement item in J.Arr(rootElement, tuple.Item1))
			{
				if (J.IsObj(item))
				{
					string key = J.Str(item, "v");
					if (!tuple.Item2.ContainsKey(key))
					{
						tuple.Item2[key] = new List<JsonElement>();
					}
					tuple.Item2[key].Add(item);
				}
			}
		}
		shipPriceDb.Ok = shipPriceDb.Ships.Count > 0;
		if (!shipPriceDb.Ok)
		{
			shipPriceDb.Error = "the ship price file has no ships.";
		}
		return shipPriceDb;
	}

	private static int Priced(Dictionary<string, List<JsonElement>> map, string id)
	{
		if (!map.TryGetValue(id, out var value))
		{
			return 0;
		}
		return value.Count((JsonElement x) => J.Num(x, "p") > 0.0);
	}

	public static int BuyCount(ShipPriceDb db, JsonElement ship)
	{
		return Priced(db.Buy, J.Str(ship, "id"));
	}

	public static int RentCount(ShipPriceDb db, JsonElement ship)
	{
		return Priced(db.Rent, J.Str(ship, "id"));
	}

	public static bool IsBuyableOrRentable(ShipPriceDb db, JsonElement ship)
	{
		if (BuyCount(db, ship) <= 0)
		{
			return RentCount(db, ship) > 0;
		}
		return true;
	}

	public static JsonElement? Find(ShipPriceDb db, string name)
	{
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

	public static List<JsonElement> FilterList(ShipPriceDb db, string text, bool onlyBuyableOrRentable = true)
	{
		List<JsonElement> list = new List<JsonElement>();
		if (db == null || !db.Ok)
		{
			return list;
		}
		string text2 = Names.Key(text);
		foreach (JsonElement ship in db.Ships)
		{
			string text3 = J.Str(ship, "mfr").Replace("&apos;", "'");
			if ((!(text2 != "") || Names.Key(J.Str(ship, "full") + " " + J.Str(ship, "name") + " " + text3).Contains(text2)) && (!onlyBuyableOrRentable || IsBuyableOrRentable(db, ship)))
			{
				list.Add(ship);
			}
		}
		return list.OrderBy<JsonElement, string>((JsonElement s) => J.Str(s, "name"), StringComparer.OrdinalIgnoreCase).ToList();
	}

	public static string FormatModelMake(JsonElement ship)
	{
		string text = J.Str(ship, "name").Trim();
		string text2 = J.Str(ship, "full").Trim();
		string text3 = J.Str(ship, "mfr").Replace("&apos;", "'").Trim();
		if (text == "")
		{
			return text2;
		}
		string text4 = "";
		if (text2 != "" && text2.Length > text.Length && text2.EndsWith(text, StringComparison.OrdinalIgnoreCase))
		{
			text4 = text2.Substring(0, text2.Length - text.Length).Trim();
		}
		if (text4 == "")
		{
			text4 = text3;
		}
		if (text4 == "" || string.Equals(text4, text, StringComparison.OrdinalIgnoreCase))
		{
			return text;
		}
		return text + " (" + text4 + ")";
	}

	public static string FormatListItem(ShipPriceDb db, JsonElement ship)
	{
		return FormatModelMake(ship) + "  -  " + Summary(db, ship);
	}

	public static string Summary(ShipPriceDb db, JsonElement ship)
	{
		int num = BuyCount(db, ship);
		int num2 = RentCount(db, ship);
		if (num == 0 && num2 == 0)
		{
			return "No in-game price";
		}
		List<string> list = new List<string>();
		if (num > 0)
		{
			list.Add("Buy at " + num);
		}
		if (num2 > 0)
		{
			list.Add("Rent at " + num2);
		}
		return string.Join(", ", list);
	}

	public static List<string> BuyLines(ShipPriceDb db, JsonElement? ship)
	{
		List<string> list = new List<string>();
		if (!ship.HasValue)
		{
			return list;
		}
		JsonElement value = ship.Value;
		string key = J.Str(value, "id");
		string text = J.Str(value, "full");
		string text2 = J.Str(value, "mfr");
		if (text2 != "" && !text.Contains(text2))
		{
			text = text + " (" + text2 + ")";
		}
		list.Add(text);
		list.Add("");
		Tuple<string, Dictionary<string, List<JsonElement>>, string>[] array = new Tuple<string, Dictionary<string, List<JsonElement>>, string>[2]
		{
			Tuple.Create("Buy in game (aUEC)", db.Buy, "Not sold for aUEC at any shop UEX knows. It may be pledge-only, or just not reported yet."),
			Tuple.Create("Rent in game (aUEC)", db.Rent, "No rental price reported to UEX.")
		};
		foreach (Tuple<string, Dictionary<string, List<JsonElement>>, string> tuple in array)
		{
			list.Add(tuple.Item1);
			List<JsonElement> value2;
			List<JsonElement> obj = (tuple.Item2.TryGetValue(key, out value2) ? value2.OrderBy((JsonElement x) => J.Num(x, "p")).ThenBy<JsonElement, string>((JsonElement x) => J.Str(x, "at"), StringComparer.OrdinalIgnoreCase).ToList() : new List<JsonElement>());
			if (obj.Count == 0)
			{
				list.Add("  " + tuple.Item3);
			}
			foreach (JsonElement item in obj)
			{
				string text3 = "  " + Fmt.Auec(J.Num(item, "p")) + " aUEC - " + J.Str(item, "at");
				List<string> list2 = new List<string>();
				if (J.Str(item, "loc") != "")
				{
					list2.Add(J.Str(item, "loc"));
				}
				if (J.Str(item, "d") != "")
				{
					list2.Add("seen " + J.Str(item, "d"));
				}
				if (list2.Count > 0)
				{
					text3 = text3 + "  (" + string.Join(", ", list2) + ")";
				}
				list.Add(text3);
			}
			list.Add("");
		}
		string text4 = ((db.Date != "") ? db.Date : "Unknown");
		string text5 = ((db.NewestUtc != "") ? (", newest report " + db.NewestUtc.Substring(0, Math.Min(10, db.NewestUtc.Length))) : "");
		list.Add("Prices from UEX (uexcorp.space), crowdsourced by players. Data taken " + text4 + text5 + ". Check the shop in game, prices change.");
		list.Add("UEX does not say how long a rental lasts; the rental price is shown as UEX lists it.");
		return list;
	}
}
