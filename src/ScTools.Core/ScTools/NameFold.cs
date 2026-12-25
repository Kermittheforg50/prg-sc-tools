using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ScTools;

public static class NameFold
{
	private static readonly Regex Ws = new Regex("\\s+", RegexOptions.Compiled);

	private static readonly Regex LeadTag = new Regex("^\\[[A-Za-z0-9][A-Za-z0-9 _\\-]*\\]\\s*", RegexOptions.Compiled);

	private static readonly Regex TrailSize = new Regex("\\s*\\{[^{}]*\\}\\s*$", RegexOptions.Compiled);

	private static readonly Regex TrailPunct = new Regex("[\\s.:]+$", RegexOptions.Compiled);

	private static readonly Regex TrailKey = new Regex("\\s*\\[[^\\]]*\\]\\s*$", RegexOptions.Compiled);

	private static readonly Regex NonAlnum = new Regex("[^a-z0-9]+", RegexOptions.Compiled);

	private static readonly Regex LeadGroup = new Regex("^\\s*(\\[[^\\[\\]]*\\]|\\{[^{}]*\\}|<[^<>]*>|\\([^()]*\\))\\s*", RegexOptions.Compiled);

	private static readonly Regex TrailGroupNoParen = new Regex("\\s*(\\[[^\\[\\]]*\\]|\\{[^{}]*\\}|<[^<>]*>)[\\s.:]*$", RegexOptions.Compiled);

	private static readonly Regex TrailGroupAny = new Regex("\\s*(\\[[^\\[\\]]*\\]|\\{[^{}]*\\}|<[^<>]*>|\\([^()]*\\))[\\s.:]*$", RegexOptions.Compiled);

	private static readonly Regex LeadClassTag = new Regex("^(?:(?:civ|mil|ind|sth|stl|cmp|comp)\\s*[/\\-]\\s*\\d{1,2}\\s*[/\\-]\\s*[a-d]|(?:civ|mil|ind|sth|stl|cmp|comp)\\d{1,2}[a-d]|[cmis]\\d{1,2}[a-d])(?:\\s*[|:\\-]\\s*|\\s+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly Regex TrailClassTag = new Regex("(?:\\s*[|\\-]\\s*|\\s+)(?:(?:civilian|military|industrial|stealth|competition)\\s+[a-d]|(?:civ|mil|ind|sth|stl|cmp|comp)\\s*[/\\-]\\s*\\d{1,2}\\s*[/\\-]\\s*[a-d]|(?:civ|mil|ind|sth|stl|cmp|comp)\\d{1,2}[a-d])$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static string Plain(string t)
	{
		return t.Replace('\u00a0', ' ').Replace('‘', '\'').Replace('’', '\'')
			.Replace('“', '"')
			.Replace('”', '"');
	}

	public static string Fold(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		return Ws.Replace(Plain(text).Trim(), " ").ToLowerInvariant();
	}

	public static string CleanName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "";
		}
		string text = Ws.Replace(Plain(name), " ").Trim();
		for (int i = 0; i < 6; i++)
		{
			string text2 = text;
			text = LeadTag.Replace(text, "");
			text = TrailSize.Replace(text, "");
			text = TrailPunct.Replace(text, "");
			text = text.Trim();
			if (text == text2)
			{
				break;
			}
		}
		return text;
	}

	public static string LooseKey(string name)
	{
		string input = CleanName(name).ToLowerInvariant();
		input = TrailKey.Replace(input, "");
		input = NonAlnum.Replace(input, " ");
		return input.Trim();
	}

	public static string StripClassTag(string name, bool lead)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "";
		}
		string input = Ws.Replace(Plain(name), " ").Trim();
		return (lead ? LeadClassTag : TrailClassTag).Replace(input, "", 1).Trim();
	}

	public static string StripClassTags(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "";
		}
		string input = Ws.Replace(Plain(name), " ").Trim();
		input = LeadClassTag.Replace(input, "", 1).Trim();
		return TrailClassTag.Replace(input, "", 1).Trim();
	}

	public static string TokenKey(string looseKey)
	{
		if (string.IsNullOrEmpty(looseKey))
		{
			return "";
		}
		string[] array = looseKey.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		List<string> list = new List<string>();
		string[] array2 = array;
		foreach (string item in array2)
		{
			if (!list.Contains(item))
			{
				list.Add(item);
			}
		}
		if (list.Count < 2)
		{
			return "";
		}
		list.Sort(StringComparer.Ordinal);
		return string.Join(" ", list.ToArray());
	}

	public static string StripEdgeGroups(string name, bool alsoTrailingParens)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "";
		}
		string text = Ws.Replace(Plain(name), " ").Trim();
		Regex regex = (alsoTrailingParens ? TrailGroupAny : TrailGroupNoParen);
		for (int i = 0; i < 8; i++)
		{
			string text2 = text;
			text = LeadGroup.Replace(text, "");
			text = regex.Replace(text, "");
			text = TrailPunct.Replace(text, "").Trim();
			if (text == text2)
			{
				break;
			}
		}
		return text;
	}
}
