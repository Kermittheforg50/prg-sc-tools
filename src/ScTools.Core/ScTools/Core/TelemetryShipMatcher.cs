using System.Collections.Generic;
using System.Text.Json;

namespace ScTools.Core;

public static class TelemetryShipMatcher
{
	private static string Strip(string s, string manufacturer)
	{
		string text = Names.Key(s);
		string text2 = Names.Key(manufacturer);
		if (text2 != "" && text.StartsWith(text2 + " "))
		{
			text = text.Substring(text2.Length + 1);
		}
		return text;
	}

	private static string ClassKey(string className)
	{
		if (string.IsNullOrWhiteSpace(className))
		{
			return "";
		}
		return className.Trim().ToLowerInvariant().Replace('-', '_');
	}

	public static TelemetryShipMatch Match(string vehicleName, string className, string manufacturer, ShipDb ships, LoadoutPlanDb plan)
	{
		TelemetryShipMatch telemetryShipMatch = new TelemetryShipMatch();
		string text = Strip(vehicleName, manufacturer);
		string text2 = ClassKey(className);
		if (plan != null && plan.Ok && text2 != "" && plan.Ships.ContainsKey(text2))
		{
			telemetryShipMatch.Found = true;
			telemetryShipMatch.LoadoutKey = text2;
			telemetryShipMatch.CatalogName = J.Str(plan.Ships[text2], "name");
		}
		List<(string, int, string, string)> list = new List<(string, int, string, string)>();
		if (ships != null && ships.Ok)
		{
			foreach (JsonElement ship in ships.Ships)
			{
				string text3 = J.Str(ship, "name");
				if (text3 == "")
				{
					continue;
				}
				string text4 = "";
				foreach (JsonElement item in J.Arr(ship, "codes"))
				{
					text4 = J.Text(item);
					if (text4 != "")
					{
						break;
					}
				}
				list.Add((text3, J.Int(ship, "cargo"), text4.ToLowerInvariant(), J.Str(ship, "mfr")));
			}
		}
		(string, int, string, string)? tuple = null;
		if (text2 != "")
		{
			foreach (var item2 in list)
			{
				if (item2.Item3 == text2)
				{
					tuple = item2;
					break;
				}
			}
		}
		if (!tuple.HasValue && text != "")
		{
			foreach (var item3 in list)
			{
				if (Names.Key(item3.Item1) == text || Strip(item3.Item1, item3.Item4) == text)
				{
					tuple = item3;
					break;
				}
			}
		}
		if (!tuple.HasValue && text != "")
		{
			string text5 = Names.Key(vehicleName);
			foreach (var item4 in list)
			{
				string text6 = Names.Key(item4.Item1);
				if (text6 != "" && (text5 == text6 || text5.EndsWith(" " + text6)))
				{
					tuple = item4;
					break;
				}
			}
		}
		if (tuple.HasValue)
		{
			telemetryShipMatch.Found = true;
			telemetryShipMatch.CatalogName = tuple.Value.Item1;
			telemetryShipMatch.Cargo = tuple.Value.Item2;
			if (telemetryShipMatch.LoadoutKey == "" && plan != null && plan.Ok && tuple.Value.Item3 != "" && plan.Ships.ContainsKey(tuple.Value.Item3))
			{
				telemetryShipMatch.LoadoutKey = tuple.Value.Item3;
			}
		}
		if (telemetryShipMatch.LoadoutKey == "" && plan != null && plan.Ok)
		{
			string text7 = ((text != "") ? text : Names.Key(telemetryShipMatch.CatalogName));
			if (text7 != "")
			{
				foreach (KeyValuePair<string, JsonElement> ship2 in plan.Ships)
				{
					string text8 = Names.Key(J.Str(ship2.Value, "name"));
					if ((text8 == text7 || (telemetryShipMatch.CatalogName != "" && text8 == Names.Key(telemetryShipMatch.CatalogName))) && (telemetryShipMatch.LoadoutKey == "" || ship2.Key.Length < telemetryShipMatch.LoadoutKey.Length))
					{
						telemetryShipMatch.LoadoutKey = ship2.Key;
					}
				}
			}
			if (telemetryShipMatch.LoadoutKey != "")
			{
				telemetryShipMatch.Found = true;
			}
		}
		if (telemetryShipMatch.Found && telemetryShipMatch.CatalogName == "" && telemetryShipMatch.LoadoutKey != "" && plan != null)
		{
			telemetryShipMatch.CatalogName = J.Str(plan.Ships[telemetryShipMatch.LoadoutKey], "name");
		}
		return telemetryShipMatch;
	}
}
