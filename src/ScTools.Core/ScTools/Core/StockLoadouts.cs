using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ScTools.Core;

public static class StockLoadouts
{
	public static StockLoadoutDb Read(string path)
	{
		StockLoadoutDb stockLoadoutDb = new StockLoadoutDb();
		if (!File.Exists(path))
		{
			stockLoadoutDb.Error = "the loadout file is missing (data\\ship-loadouts.json).";
			return stockLoadoutDb;
		}
		try
		{
			stockLoadoutDb.Doc = J.ParseFile(path);
		}
		catch (Exception ex)
		{
			stockLoadoutDb.Error = ex.Message;
			return stockLoadoutDb;
		}
		JsonElement rootElement = stockLoadoutDb.Doc.RootElement;
		stockLoadoutDb.GameVersion = J.Str(rootElement, "gameVersion");
		JsonElement e = J.Get(rootElement, "ships");
		if (J.IsObj(e))
		{
			foreach (JsonProperty item in e.EnumerateObject())
			{
				stockLoadoutDb.Ships[item.Name.ToLowerInvariant()] = item.Value;
			}
		}
		stockLoadoutDb.Ok = stockLoadoutDb.Ships.Count > 0;
		if (!stockLoadoutDb.Ok)
		{
			stockLoadoutDb.Error = "the loadout file has no ships.";
		}
		return stockLoadoutDb;
	}

	public static List<string> Lines(JsonElement? ship, StockLoadoutDb db)
	{
		List<string> list = new List<string>();
		if (!ship.HasValue || db == null || !db.Ok)
		{
			return list;
		}
		JsonElement? jsonElement = null;
		foreach (JsonElement item in J.Arr(ship.Value, "codes"))
		{
			string text = J.Text(item).ToLowerInvariant();
			if (text != "" && db.Ships.TryGetValue(text, out var value))
			{
				jsonElement = value;
				break;
			}
		}
		if (!jsonElement.HasValue)
		{
			return list;
		}
		List<JsonElement> list2 = (from p in J.Arr(jsonElement.Value, "parts")
			where J.IsObj(p) && J.Str(p, "n") != "" && !J.Str(p, "n").Contains("PLACEHOLDER")
			select p).ToList();
		if (list2.Count == 0)
		{
			return list;
		}
		list.Add("Stock loadout (every part the game files list):");
		foreach (JsonElement item2 in list2)
		{
			int num = ((!J.Has(item2, "c") || J.Int(item2, "c") <= 1) ? 1 : J.Int(item2, "c"));
			string text2 = "  " + J.Str(item2, "t") + ": " + ((num > 1) ? (num + "x ") : "") + J.Str(item2, "n");
			List<string> list3 = new List<string>();
			if (J.Has(item2, "s") && J.Get(item2, "s").ValueKind != JsonValueKind.Null)
			{
				list3.Add("S" + J.Str(item2, "s"));
			}
			if (J.Has(item2, "g") && J.Get(item2, "g").ValueKind != JsonValueKind.Null)
			{
				list3.Add("grade " + J.Str(item2, "g"));
			}
			if (list3.Count > 0)
			{
				text2 = text2 + " (" + string.Join(", ", list3) + ")";
			}
			list.Add(text2);
		}
		list.Add("  The guns are listed above. Weapons inside turrets and the mining or salvage head on a tool arm are not in the game data, so they are not shown.");
		return list;
	}
}
