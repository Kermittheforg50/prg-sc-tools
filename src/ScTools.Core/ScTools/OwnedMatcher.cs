using System;
using System.Collections.Generic;

namespace ScTools;

public class OwnedMatcher
{
	private readonly Dictionary<string, int> exact = new Dictionary<string, int>();

	private readonly Dictionary<string, List<int>> loose = new Dictionary<string, List<int>>();

	private readonly Dictionary<string, List<int>> tokens = new Dictionary<string, List<int>>();

	private readonly bool[] wikelo;

	private readonly string[] search;

	private static readonly int[] None = new int[0];

	public int Count => wikelo.Length;

	public OwnedMatcher(string[] names, bool[] isWikelo, string[] searchText)
		: this(names, isWikelo, searchText, null)
	{
	}

	public OwnedMatcher(string[] names, bool[] isWikelo, string[] searchText, string[] matchNames)
	{
		wikelo = isWikelo;
		search = searchText ?? new string[names.Length];
		for (int i = 0; i < names.Length; i++)
		{
			string key = NameFold.Fold(names[i]);
			exact[key] = i;
			if (isWikelo[i])
			{
				continue;
			}
			string text = NameFold.LooseKey((matchNames != null && i < matchNames.Length && !string.IsNullOrEmpty(matchNames[i])) ? matchNames[i] : names[i]);
			if (text.Length == 0)
			{
				continue;
			}
			if (!loose.TryGetValue(text, out var value))
			{
				value = new List<int>();
				loose[text] = value;
			}
			value.Add(i);
			string text2 = NameFold.TokenKey(text);
			if (text2.Length != 0)
			{
				if (!tokens.TryGetValue(text2, out var value2))
				{
					value2 = new List<int>();
					tokens[text2] = value2;
				}
				if (!value2.Contains(i))
				{
					value2.Add(i);
				}
			}
		}
	}

	private int[] TokenLookup(string name)
	{
		string text = NameFold.TokenKey(NameFold.LooseKey(name));
		if (text.Length > 0 && tokens.TryGetValue(text, out var value) && value.Count == 1)
		{
			return value.ToArray();
		}
		return None;
	}

	private int[] LooseLookup(string name)
	{
		string text = NameFold.LooseKey(name);
		if (text.Length > 0 && loose.TryGetValue(text, out var value))
		{
			return value.ToArray();
		}
		return None;
	}

	public int[] Match(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return None;
		}
		if (exact.TryGetValue(NameFold.Fold(name), out var value) && !wikelo[value])
		{
			return new int[1] { value };
		}
		int[] array = LooseLookup(name);
		if (array.Length != 0)
		{
			return array;
		}
		string text = NameFold.CleanName(name);
		string text2 = NameFold.StripEdgeGroups(text, alsoTrailingParens: false);
		if (text2.Length > 0 && text2 != text)
		{
			array = LooseLookup(text2);
			if (array.Length != 0)
			{
				return array;
			}
		}
		string text3 = NameFold.StripEdgeGroups(text, alsoTrailingParens: true);
		if (text3.Length > 0 && text3 != text && text3 != text2)
		{
			array = LooseLookup(text3);
			if (array.Length != 0)
			{
				return array;
			}
		}
		string text4 = NameFold.StripClassTags(text);
		string[] array2 = new string[4]
		{
			NameFold.StripClassTag(text, lead: false),
			NameFold.StripClassTag(text, lead: true),
			text4,
			NameFold.StripClassTags((text3.Length > 0) ? text3 : text2)
		};
		foreach (string text5 in array2)
		{
			if (text5.Length != 0 && !(text5 == text))
			{
				array = LooseLookup(text5);
				if (array.Length != 0)
				{
					return array;
				}
			}
		}
		array = TokenLookup(text);
		if (array.Length != 0)
		{
			return array;
		}
		if (text4.Length > 0 && text4 != text)
		{
			array = TokenLookup(text4);
			if (array.Length != 0)
			{
				return array;
			}
		}
		return None;
	}

	public int[][] MatchAll(string[] names)
	{
		int[][] array = new int[names.Length][];
		for (int i = 0; i < names.Length; i++)
		{
			array[i] = Match(names[i]);
		}
		return array;
	}

	public static int[] Filter(string[] texts, string query)
	{
		string[] array = NameFold.Fold(query).Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		List<int> list = new List<int>();
		for (int i = 0; i < texts.Length; i++)
		{
			string text = texts[i] ?? "";
			bool flag = true;
			string[] array2 = array;
			foreach (string value in array2)
			{
				if (text.IndexOf(value, StringComparison.Ordinal) < 0)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				list.Add(i);
			}
		}
		return list.ToArray();
	}
}
