using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ScTools.Core;

public sealed class SessionLogEntry
{
	public DateTime When;

	public string Tag = "";

	public string Kind = "";

	public string Text = "";

	public string Display = "";
}

public static class SessionLogStore
{
	public const int KeepDays = 30;

	public static string LogDir(string root)
	{
		return Path.Combine(SettingsStore.SettingsDir(root), "session-logs");
	}

	public static string DayFile(string root, DateTime day)
	{
		return Path.Combine(LogDir(root), day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".log");
	}

	public static void Append(string root, SessionLogEntry entry)
	{
		if (entry == null)
		{
			return;
		}
		try
		{
			string dir = LogDir(root);
			Directory.CreateDirectory(dir);
			string line = entry.When.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "\t" + (entry.Tag ?? "") + "\t" + (entry.Kind ?? "") + "\t" + (entry.Display ?? entry.Text ?? "").Replace("\r", " ").Replace("\n", " ");
			File.AppendAllText(DayFile(root, entry.When.Date), line + Environment.NewLine, Encoding.UTF8);
		}
		catch
		{
		}
	}

	public static List<SessionLogEntry> LoadRecent(string root, DateTime? now = null)
	{
		Prune(root, now);
		List<SessionLogEntry> list = new List<SessionLogEntry>();
		string dir = LogDir(root);
		if (!Directory.Exists(dir))
		{
			return list;
		}
		foreach (string file in Directory.GetFiles(dir, "*.log").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
		{
			try
			{
				foreach (string line in File.ReadAllLines(file))
				{
					SessionLogEntry entry = ParseLine(line);
					if (entry != null)
					{
						list.Add(entry);
					}
				}
			}
			catch
			{
			}
		}
		return list;
	}

	public static void Prune(string root, DateTime? now = null)
	{
		string dir = LogDir(root);
		if (!Directory.Exists(dir))
		{
			return;
		}
		DateTime cutoff = (now ?? DateTime.Now).Date.AddDays(-KeepDays);
		foreach (string file in Directory.GetFiles(dir, "*.log"))
		{
			string name = Path.GetFileNameWithoutExtension(file);
			if (DateTime.TryParseExact(name, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) && day < cutoff)
			{
				try
				{
					File.Delete(file);
				}
				catch
				{
				}
			}
		}
	}

	public static SessionLogEntry ParseLine(string line)
	{
		if (string.IsNullOrWhiteSpace(line))
		{
			return null;
		}
		string[] parts = line.Split('\t');
		if (parts.Length < 4)
		{
			return new SessionLogEntry
			{
				When = DateTime.Now,
				Display = line
			};
		}
		DateTime.TryParseExact(parts[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var when);
		return new SessionLogEntry
		{
			When = when == default ? DateTime.Now : when,
			Tag = parts[1],
			Kind = parts[2],
			Display = parts[3],
			Text = parts[3]
		};
	}
}
