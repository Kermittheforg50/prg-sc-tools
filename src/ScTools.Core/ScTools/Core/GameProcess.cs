using System;

namespace ScTools.Core;

public static class GameProcess
{
	public static string NormalizeName(string processName)
	{
		string text = (processName ?? "").Trim();
		if (text.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(0, text.Length - 4).Trim();
		}
		return string.IsNullOrWhiteSpace(text) ? "StarCitizen" : text;
	}
}
