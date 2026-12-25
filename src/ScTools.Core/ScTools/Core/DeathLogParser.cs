using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace ScTools.Core;

public sealed class DeathLogEvent
{
	public string Time = "";

	public string File = "";

	public string Line = "";
}

public static class DeathLogParser
{
	private static readonly Regex Stamp = new Regex(@"^<(?<ts>[^>]+)>", RegexOptions.Compiled);

	public static List<DeathLogEvent> Parse(string text, string fileName = "")
	{
		List<DeathLogEvent> list = new List<DeathLogEvent>();
		if (string.IsNullOrEmpty(text))
		{
			return list;
		}
		using StringReader reader = new StringReader(text);
		string line;
		while ((line = reader.ReadLine()) != null)
		{
			if (line.IndexOf("<Actor Death>", StringComparison.OrdinalIgnoreCase) < 0)
			{
				continue;
			}
			Match match = Stamp.Match(line);
			list.Add(new DeathLogEvent
			{
				Time = match.Success ? match.Groups["ts"].Value : "",
				File = fileName ?? "",
				Line = line.Trim()
			});
		}
		return list;
	}

	public static List<DeathLogEvent> ScanFolder(string folder)
	{
		List<DeathLogEvent> list = new List<DeathLogEvent>();
		foreach (string path in Blueprints.GetGameLogFiles(folder))
		{
			try
			{
				string text = File.ReadAllText(path);
				foreach (DeathLogEvent item in Parse(text, Path.GetFileName(path)))
				{
					list.Add(item);
				}
			}
			catch
			{
			}
		}
		return list;
	}
}
