using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ScTools.Core;

public static class TelemetryLocationMatcher
{
	private static readonly HashSet<string> Systems = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "stanton", "pyro", "nyx", "terra", "magnus", "odin" };

	public static string SystemOf(IEnumerable<string> hierarchy)
	{
		if (hierarchy == null)
		{
			return "";
		}
		foreach (string item in hierarchy)
		{
			string text = Names.Key(item);
			foreach (string system in Systems)
			{
				if (text == system || text == system + " system" || text.StartsWith(system + " "))
				{
					return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(system);
				}
			}
		}
		return "";
	}

	private static bool ContainsWords(string hay, string needle)
	{
		if (hay == "" || needle == "")
		{
			return false;
		}
		return (" " + hay + " ").Contains(" " + needle + " ");
	}

	private static int Score(string entryKey, string candKey)
	{
		if (entryKey == "" || candKey == "")
		{
			return 0;
		}
		if (entryKey == candKey)
		{
			return 3;
		}
		if (candKey.Length >= 4 && ContainsWords(entryKey, candKey))
		{
			return 2;
		}
		if (entryKey.Length >= 4 && ContainsWords(candKey, entryKey))
		{
			return 2;
		}
		return 0;
	}

	public static TelemetryLocationMatch Match(IList<string> hierarchy, TradeDb trade, UexPriceDb prices)
	{
		TelemetryLocationMatch telemetryLocationMatch = new TelemetryLocationMatch();
		if (hierarchy == null || hierarchy.Count == 0)
		{
			return telemetryLocationMatch;
		}
		List<string> list = hierarchy.Where((string h) => !string.IsNullOrWhiteSpace(h)).ToList();
		if (list.Count == 0)
		{
			return telemetryLocationMatch;
		}
		telemetryLocationMatch.NearbyName = list[list.Count - 1];
		string text = SystemOf(list);
		for (int num = list.Count - 1; num >= 0; num--)
		{
			string text2 = Names.Key(list[num]);
			if (!(text2 == "") && !Systems.Contains(text2))
			{
				TradeTerminal tradeTerminal = null;
				int num2 = 0;
				if (trade != null && trade.Ok)
				{
					foreach (TradeTerminal buyTerminal in trade.BuyTerminals)
					{
						int num3 = 0;
						string[] array = new string[2] { buyTerminal.Name, buyTerminal.Place };
						foreach (string text3 in array)
						{
							num3 = Math.Max(num3, Score(text2, Names.Key(text3)));
						}
						if (num3 != 0)
						{
							if (text != "" && !string.IsNullOrEmpty(buyTerminal.System) && !string.Equals(buyTerminal.System, text, StringComparison.OrdinalIgnoreCase))
							{
								num3 = num3;
							}
							if ((text == "" || string.IsNullOrEmpty(buyTerminal.System) || string.Equals(buyTerminal.System, text, StringComparison.OrdinalIgnoreCase)) && (num3 > num2 || (num3 == num2 && tradeTerminal != null && buyTerminal.AutoLoad && !tradeTerminal.AutoLoad)))
							{
								num2 = num3;
								tradeTerminal = buyTerminal;
							}
						}
					}
				}
				string text4 = "";
				int num4 = 0;
				if (prices != null && prices.Ok)
				{
					foreach (UexTerminal terminal in prices.Terminals)
					{
						int num5 = 0;
						string[] array = new string[3] { terminal.Nick, terminal.Display, terminal.Name };
						foreach (string text5 in array)
						{
							num5 = Math.Max(num5, Score(text2, Names.Key(text5)));
						}
						if (num5 != 0 && (text == "" || string.IsNullOrEmpty(terminal.System) || string.Equals(terminal.System, text, StringComparison.OrdinalIgnoreCase)) && num5 > num4)
						{
							num4 = num5;
							text4 = terminal.Nick;
						}
					}
				}
				if (tradeTerminal != null || text4 != "")
				{
					telemetryLocationMatch.Found = true;
					telemetryLocationMatch.MatchedName = list[num];
					telemetryLocationMatch.Exact = num2 == 3 || num4 == 3;
					if (tradeTerminal != null)
					{
						telemetryLocationMatch.TradeTerminalId = tradeTerminal.Id;
						telemetryLocationMatch.TradeTerminalLabel = tradeTerminal.Name + " (" + tradeTerminal.System + ")" + (tradeTerminal.AutoLoad ? " [auto-load]" : "");
					}
					telemetryLocationMatch.HaulDestination = text4;
					return telemetryLocationMatch;
				}
			}
		}
		return telemetryLocationMatch;
	}
}
