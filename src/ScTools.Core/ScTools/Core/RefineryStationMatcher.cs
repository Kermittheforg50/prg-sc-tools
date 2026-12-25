using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace ScTools.Core;

public static class RefineryStationMatcher
{
	private static string Key(string s)
	{
		if (string.IsNullOrWhiteSpace(s))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		string text = s.ToLowerInvariant();
		foreach (char c in text)
		{
			stringBuilder.Append(char.IsLetterOrDigit(c) ? c : ' ');
		}
		return Regex.Replace(stringBuilder.ToString(), "\\s+", " ").Trim();
	}

	private static string Code(string s)
	{
		Match match = Regex.Match(s ?? "", "\\b(ARC|CRU|HUR|MIC)[\\s-]*L\\s*(\\d)\\b", RegexOptions.IgnoreCase);
		if (!match.Success)
		{
			return "";
		}
		return match.Groups[1].Value.ToUpperInvariant() + "-L" + match.Groups[2].Value;
	}

	public static string Match(IList<string> hierarchy, IEnumerable<string> stations)
	{
		if (hierarchy == null || stations == null)
		{
			return "";
		}
		List<string> list = new List<string>(stations);
		for (int num = hierarchy.Count - 1; num >= 0; num--)
		{
			string s = hierarchy[num];
			string text = Key(s);
			if (!(text == ""))
			{
				string text2 = Code(s);
				foreach (string item in list)
				{
					string text3 = Key(item);
					string text4 = Code(item);
					if (text2 != "" && text4 != "")
					{
						if (text2 == text4)
						{
							return item;
						}
					}
					else if (!(text4 != ""))
					{
						string text5 = (text3.EndsWith(" station") ? text3.Substring(0, text3.Length - 8) : text3);
						if (text == text3 || text == text5 || (" " + text + " ").Contains(" " + text5 + " "))
						{
							return item;
						}
					}
				}
			}
		}
		return "";
	}
}
