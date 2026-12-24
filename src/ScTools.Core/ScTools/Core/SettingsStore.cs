using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace ScTools.Core;

public static class SettingsStore
{
	public const string FolderName = "my-settings";

	public const string LauncherFile = "launcher-settings.json";

	public const string HangarFile = "hangar.json";

	public const string HaulingFile = "hauling.json";

	public const string LoadoutPresetsFile = "loadout-presets.json";

	public const string LoadoutOverlayFile = "loadout-overlay.json";

	public static string FindRoot(string start = null)
	{
		List<string> list = new List<string>();
		if (start != null)
		{
			list.Add(start);
		}
		list.Add(AppContext.BaseDirectory);
		try
		{
			list.Add(Path.GetDirectoryName(Environment.ProcessPath) ?? "");
		}
		catch
		{
		}
		list.Add(Directory.GetCurrentDirectory());
		foreach (string item in list)
		{
			string text = item;
			for (int i = 0; i < 6; i++)
			{
				if (string.IsNullOrEmpty(text))
				{
					break;
				}
				if (Directory.Exists(Path.Combine(text, "data")))
				{
					return text;
				}
				text = Path.GetDirectoryName(text);
			}
		}
		return start ?? AppContext.BaseDirectory;
	}

	public static string DataDir(string root)
	{
		return Path.Combine(root, "data");
	}

	public static string DataFile(string root, string name)
	{
		return Path.Combine(root, "data", name);
	}

	public static string SettingsDir(string root)
	{
		return Path.Combine(root, "my-settings");
	}

	public static string SettingsFile(string root, string name)
	{
		return Path.Combine(root, "my-settings", name);
	}

	public static void EnsureSettingsDir(string root)
	{
		Directory.CreateDirectory(SettingsDir(root));
	}

	public static void WriteTextSafe(string path, string text)
	{
		string directoryName = Path.GetDirectoryName(path);
		if (!string.IsNullOrEmpty(directoryName))
		{
			Directory.CreateDirectory(directoryName);
		}
		string text2 = path + ".tmp";
		File.WriteAllText(text2, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		if (File.Exists(path))
		{
			File.Replace(text2, path, null);
		}
		else
		{
			File.Move(text2, path);
		}
	}

	public static Dictionary<string, JsonElement> ReadLauncherSettings(string path, out JsonDocument doc)
	{
		doc = null;
		Dictionary<string, JsonElement> dictionary = new Dictionary<string, JsonElement>();
		if (!File.Exists(path))
		{
			return dictionary;
		}
		try
		{
			doc = J.ParseFile(path);
		}
		catch
		{
			return dictionary;
		}
		if (J.IsObj(doc.RootElement))
		{
			foreach (JsonProperty item in doc.RootElement.EnumerateObject())
			{
				dictionary[item.Name] = item.Value;
			}
		}
		return dictionary;
	}
}
