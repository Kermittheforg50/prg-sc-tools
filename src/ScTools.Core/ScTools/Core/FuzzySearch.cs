using System;
using System.Collections.Generic;
using System.Linq;

namespace ScTools.Core;

public static class FuzzySearch
{
	private static readonly char[] TokenSeps = new char[4] { ' ', '-', '_', '/' };

	private static string Compact(string folded)
	{
		if (string.IsNullOrEmpty(folded)) return "";
		return folded.Replace(" ", "").Replace("-", "").Replace("_", "").Replace("/", "");
	}

	public static List<string> Match(string query, IEnumerable<string> candidates, int maxResults = 25)
	{
		return Match(query, candidates, (string x) => x, maxResults);
	}

	public static List<T> Match<T>(string query, IEnumerable<T> items, Func<T, string> selector, int maxResults = 25)
	{
		if (items == null)
		{
			return new List<T>();
		}
		string text = NameFold.Fold(query ?? "");
		if (text.Length == 0)
		{
			return items.Take(maxResults).ToList();
		}
		string qCompact = Compact(text);
		string[] qWords = text.Split(TokenSeps, StringSplitOptions.RemoveEmptyEntries);
		List<(int Score, int Len, string Key, T Item)> list = new List<(int Score, int Len, string Key, T Item)>();
		foreach (T item in items)
		{
			string text2 = selector(item) ?? "";
			string text3 = NameFold.Fold(text2);
			if (text3.Length != 0)
			{
				int num = Score(text, qCompact, qWords, text3);
				if (num > 0)
				{
					list.Add((num, text2.Length, text3, item));
				}
			}
		}
		return list
			.OrderByDescending(x => x.Score)
			.ThenBy(x => x.Len)
			.ThenBy(x => x.Key, StringComparer.Ordinal)
			.Take(maxResults)
			.Select(x => x.Item)
			.ToList();
	}

	private static int Score(string q, string qCompact, string[] qWords, string folded)
	{
		string text = Compact(folded);
		if (folded == q || (qCompact.Length > 0 && text == qCompact))
		{
			return 1000;
		}
		if (folded.StartsWith(q, StringComparison.Ordinal) || (qCompact.Length > 0 && text.StartsWith(qCompact, StringComparison.Ordinal)))
		{
			return 880;
		}
		string[] array = folded.Split(TokenSeps, StringSplitOptions.RemoveEmptyEntries);
		// Separator-normalized token matches: e.g. "k-2", "k 2", "k2" matching token "k2" in "Model-K2 Rifle"
		if (qCompact.Length >= 2)
		{
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i] == qCompact)
				{
					return 840;
				}
			}
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i].StartsWith(qCompact, StringComparison.Ordinal))
				{
					return 810;
				}
			}
		}
		if (folded.IndexOf(q, StringComparison.Ordinal) >= 0)
		{
			return 790;
		}
		bool flag = true;
		string[] array2 = qWords;
		foreach (string value in array2)
		{
			bool flag2 = false;
			string[] array3 = array;
			for (int j = 0; j < array3.Length; j++)
			{
				if (array3[j].StartsWith(value, StringComparison.Ordinal))
				{
					flag2 = true;
					break;
				}
			}
			if (!flag2)
			{
				flag = false;
				break;
			}
		}
		if (flag && qWords.Length > 0)
		{
			return 760;
		}
		// Contiguous compact match (e.g. "k2" inside "modelk2rifle") ranks above scattered single-token matches
		if (qCompact.Length >= 2 && text.IndexOf(qCompact, StringComparison.Ordinal) >= 0)
		{
			return 700;
		}
		bool flag3 = true;
		array2 = qWords;
		foreach (string value2 in array2)
		{
			if (folded.IndexOf(value2, StringComparison.Ordinal) < 0)
			{
				flag3 = false;
				break;
			}
		}
		if (flag3 && qWords.Length > 0)
		{
			return 660;
		}
		if (qCompact.Length > 0 && text.IndexOf(qCompact, StringComparison.Ordinal) >= 0)
		{
			return 620;
		}
		int num = 0;
		bool flag4 = true;
		array2 = qWords;
		foreach (string qw in array2)
		{
			if (qw.Length < 3)
			{
				if (!array.Any((string cw) => cw.IndexOf(qw, StringComparison.Ordinal) >= 0))
				{
					flag4 = false;
					break;
				}
				continue;
			}
			int num2 = ((qw.Length <= 4) ? 1 : ((qw.Length <= 8) ? 2 : 3));
			int num3 = int.MaxValue;
			string[] array3 = array;
			foreach (string text2 in array3)
			{
				if (text2.IndexOf(qw, StringComparison.Ordinal) >= 0)
				{
					num3 = 0;
					break;
				}
				int num4 = Levenshtein(qw, text2, num2);
				if (num4 < num3)
				{
					num3 = num4;
				}
				if (text2.Length > qw.Length + 1)
				{
					int num5 = Levenshtein(qw, text2.Substring(0, Math.Min(text2.Length, qw.Length + 1)), num2);
					if (num5 < num3)
					{
						num3 = num5;
					}
				}
			}
			if (num3 > num2)
			{
				flag4 = false;
				break;
			}
			num = Math.Max(num, num3);
		}
		if (flag4 && qWords.Length != 0)
		{
			return Math.Max(320, 520 - num * 60);
		}
		if (qCompact.Length >= 4)
		{
			int num6 = ((qCompact.Length <= 5) ? 1 : ((qCompact.Length <= 9) ? 2 : 3));
			int num7 = Levenshtein(qCompact, text, num6);
			if (num7 <= num6)
			{
				return Math.Max(280, 460 - num7 * 60);
			}
		}
		if (qCompact.Length >= 2 && IsSubsequence(qCompact, text))
		{
			return 220;
		}
		return 0;
	}

	private static bool IsSubsequence(string needle, string haystack)
	{
		int num = 0;
		for (int i = 0; i < haystack.Length; i++)
		{
			if (num >= needle.Length)
			{
				break;
			}
			if (haystack[i] == needle[num])
			{
				num++;
			}
		}
		return num == needle.Length;
	}

	public static int Levenshtein(string a, string b, int maxLimit = int.MaxValue)
	{
		if (a == b)
		{
			return 0;
		}
		int length = a.Length;
		int length2 = b.Length;
		if (Math.Abs(length - length2) > maxLimit)
		{
			return maxLimit + 1;
		}
		if (length == 0)
		{
			return length2;
		}
		if (length2 == 0)
		{
			return length;
		}
		int[] array = new int[length2 + 1];
		int[] array2 = new int[length2 + 1];
		for (int i = 0; i <= length2; i++)
		{
			array[i] = i;
		}
		for (int j = 1; j <= length; j++)
		{
			array2[0] = j;
			int num = array2[0];
			char c = a[j - 1];
			for (int k = 1; k <= length2; k++)
			{
				int num2 = ((c != b[k - 1]) ? 1 : 0);
				int num3 = (array2[k] = Math.Min(Math.Min(array[k] + 1, array2[k - 1] + 1), array[k - 1] + num2));
				if (num3 < num)
				{
					num = num3;
				}
			}
			if (num > maxLimit)
			{
				return maxLimit + 1;
			}
			int[] array3 = array;
			array = array2;
			array2 = array3;
		}
		return array[length2];
	}
}
