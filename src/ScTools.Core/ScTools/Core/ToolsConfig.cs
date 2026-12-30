using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ScTools.Core;

public static class ToolsConfig
{
	public const string OrgName = "Promethean Recovery Group";

	public const string AppVersion = "3.1.2";

	public const int UiScaleMin = 85;

	public const int UiScaleMax = 150;

	public static readonly UiFontDef[] UiFonts = new UiFontDef[4]
	{
		new UiFontDef
		{
			Id = "standard",
			Label = "Standard (Segoe UI)",
			Family = "Segoe UI",
			Files = Array.Empty<string>()
		},
		new UiFontDef
		{
			Id = "opendyslexic",
			Label = "OpenDyslexic",
			Family = "OpenDyslexic",
			Files = new string[2] { "opendyslexic-400.ttf", "opendyslexic-700.ttf" }
		},
		new UiFontDef
		{
			Id = "atkinson",
			Label = "Atkinson Hyperlegible",
			Family = "Atkinson Hyperlegible",
			Files = new string[2] { "atkinson-hyperlegible-400.ttf", "atkinson-hyperlegible-700.ttf" }
		},
		new UiFontDef
		{
			Id = "lexend",
			Label = "Lexend",
			Family = "Lexend",
			Files = new string[2] { "lexend-400.ttf", "lexend-700.ttf" }
		}
	};

	public static readonly Tuple<string, string>[] BundledSounds = new Tuple<string, string>[7]
	{
		Tuple.Create("", "No sound"),
		Tuple.Create("system", "Windows chime"),
		Tuple.Create("sounds\\chime.wav", "Chime (bundled)"),
		Tuple.Create("sounds\\comm-beep.wav", "Comm beep (bundled)"),
		Tuple.Create("sounds\\klaxon.wav", "Klaxon (bundled)"),
		Tuple.Create("sounds\\reactor-alarm.wav", "Reactor alarm (bundled)"),
		Tuple.Create("sounds\\quantum-ready.wav", "Quantum ready (bundled)")
	};

	public const int AntiAfkMinSeconds = 10;

	public const int AntiAfkMaxSeconds = 3600;

	public const int AntiAfkDefaultSeconds = 240;

	public static List<ToolDef> Definitions()
	{
		return new List<ToolDef>
		{
			new ToolDef
			{
				Id = "mining-overlay",
				Name = "Mining Overlay",
				Tag = "Mining",
				Description = "Shows which rock a scan signature number means.",
				DefaultFolder = "tools\\mining-overlay",
				Script = "sc-mining-overlay.ps1",
				AutoStartDefault = true,
				HasSetup = true,
				UserConfigFile = "mining-overlay.config.json"
			},
			new ToolDef
			{
				Id = "refinery-timer",
				Name = "Refinery Timer",
				Tag = "Refinery",
				Description = "Counts down refinery work orders. Ctrl+Shift+R at the terminal saves one.",
				DefaultFolder = "tools\\refinery-timer",
				Script = "sc-refinery-timer.ps1",
				AutoStartDefault = true,
				HasSetup = false,
				UserConfigFile = "refinery-timer.config.json"
			},
			new ToolDef
			{
				Id = "anti-afk",
				Name = "Anti-AFK",
				Tag = "Anti-AFK",
				Description = "Nudges the mouse 2 pixels every 4 minutes to avoid idle kicks.",
				DefaultFolder = "tools\\anti-afk",
				Script = "sc-antiafk.ps1",
				AutoStartDefault = false,
				HasSetup = false,
				Note = "Use at your own risk; AFK tools may break game rules.",
				UserConfigFile = "anti-afk.config.json"
			}
		};
	}

	public static UiFontDef GetFontDef(string id)
	{
		string i = (id ?? "").Trim().ToLowerInvariant();
		return UiFonts.FirstOrDefault((UiFontDef f) => f.Id == i) ?? UiFonts[0];
	}

	public static float ScaledFontSize(double basePt, int scalePercent)
	{
		int num = Math.Max(85, Math.Min(150, (scalePercent <= 0) ? 100 : scalePercent));
		return (float)Math.Round(basePt * (double)num / 100.0, 2);
	}

	public static LauncherSettings DefaultSettings()
	{
		LauncherSettings launcherSettings = new LauncherSettings();
		foreach (ToolDef item in Definitions())
		{
			launcherSettings.Tools[item.Id] = new ToolPref
			{
				AutoStart = item.AutoStartDefault,
				Folder = ""
			};
		}
		return launcherSettings;
	}

	public static LauncherSettings ReadSettings(string path)
	{
		LauncherSettings launcherSettings = DefaultSettings();
		if (!File.Exists(path))
		{
			return launcherSettings;
		}
		try
		{
			using JsonDocument jsonDocument = J.ParseFile(path);
			JsonElement rootElement = jsonDocument.RootElement;
			bool? flag = J.Bool(rootElement, "welcomeDismissed");
			if (flag.HasValue)
			{
				bool valueOrDefault = flag.GetValueOrDefault();
				launcherSettings.WelcomeDismissed = valueOrDefault;
			}
			if (J.Str(rootElement, "lastSeenVersion") != "")
			{
				launcherSettings.LastSeenVersion = J.Str(rootElement, "lastSeenVersion");
			}
			flag = J.Bool(rootElement, "minimizeToTray");
			if (flag.HasValue)
			{
				bool valueOrDefault2 = flag.GetValueOrDefault();
				launcherSettings.MinimizeToTray = valueOrDefault2;
			}
			flag = J.Bool(rootElement, "stopToolsWhenGameCloses");
			if (flag.HasValue)
			{
				bool valueOrDefault3 = flag.GetValueOrDefault();
				launcherSettings.StopToolsWhenGameCloses = valueOrDefault3;
			}
			flag = J.Bool(rootElement, "startToolsWhenGameLaunches");
			if (flag.HasValue)
			{
				bool valueOrDefault4 = flag.GetValueOrDefault();
				launcherSettings.StartToolsWhenGameLaunches = valueOrDefault4;
			}
			if (J.Str(rootElement, "gameProcessName") != "")
			{
				launcherSettings.GameProcessName = J.Str(rootElement, "gameProcessName");
			}
			launcherSettings.GameFolder = J.Str(rootElement, "gameFolder");
			flag = J.Bool(rootElement, "scanLogsWhenGameCloses");
			if (flag.HasValue)
			{
				bool valueOrDefault5 = flag.GetValueOrDefault();
				launcherSettings.ScanLogsWhenGameCloses = valueOrDefault5;
			}
			flag = J.Bool(rootElement, "repLiveLogTracking");
			if (flag.HasValue)
			{
				launcherSettings.RepLiveLogTracking = flag.GetValueOrDefault();
			}
			flag = J.Bool(rootElement, "repSaveOcrDebugCrops");
			if (flag.HasValue)
			{
				launcherSettings.RepSaveOcrDebugCrops = flag.GetValueOrDefault();
			}
			launcherSettings.LogHandle = J.Str(rootElement, "logHandle");
			launcherSettings.UiFont = J.Str(rootElement, "uiFont");
			int val = J.Int(rootElement, "uiTextScale", 100);
			launcherSettings.UiTextScale = Math.Max(85, Math.Min(150, val));
			flag = J.Bool(rootElement, "profanityFilter");
			if (flag.HasValue)
			{
				bool valueOrDefault6 = flag.GetValueOrDefault();
				launcherSettings.ProfanityFilter = valueOrDefault6;
			}
			flag = J.Bool(rootElement, "autoCheckUpdates");
			if (flag.HasValue)
			{
				bool valueOrDefault7 = flag.GetValueOrDefault();
				launcherSettings.AutoCheckUpdates = valueOrDefault7;
			}
			if (J.Str(rootElement, "drawerHotkey") != "")
			{
				launcherSettings.DrawerHotkey = J.Str(rootElement, "drawerHotkey");
			}
			if (J.Str(rootElement, "haulHotkey") != "")
			{
				launcherSettings.HaulHotkey = J.Str(rootElement, "haulHotkey");
			}
			if (J.Has(rootElement, "readySound"))
			{
				launcherSettings.ReadySound = J.Str(rootElement, "readySound");
			}
			JsonElement e = J.Get(rootElement, "tools");
			if (J.IsObj(e))
			{
				foreach (ToolDef item in Definitions())
				{
					JsonElement e2 = J.Get(e, item.Id);
					if (J.IsObj(e2))
					{
						flag = J.Bool(e2, "autoStart");
						if (flag.HasValue)
						{
							bool valueOrDefault8 = flag.GetValueOrDefault();
							launcherSettings.Tools[item.Id].AutoStart = valueOrDefault8;
						}
						launcherSettings.Tools[item.Id].Folder = J.Str(e2, "folder");
					}
				}
			}
			JsonElement e3 = J.Get(rootElement, "splitters");
			if (J.IsObj(e3))
			{
				foreach (JsonProperty item2 in e3.EnumerateObject())
				{
					int num = (int)J.NumOf(item2.Value);
					if (num >= 120)
					{
						launcherSettings.Splitters[item2.Name] = num;
					}
				}
			}
		}
		catch
		{
		}
		return launcherSettings;
	}

	public static void SaveSettings(string path, LauncherSettings s)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		foreach (ToolDef item in Definitions())
		{
			ToolPref value;
			ToolPref toolPref = (s.Tools.TryGetValue(item.Id, out value) ? value : new ToolPref
			{
				AutoStart = item.AutoStartDefault
			});
			dictionary[item.Id] = new Dictionary<string, object>
			{
				["autoStart"] = toolPref.AutoStart,
				["folder"] = toolPref.Folder ?? ""
			};
		}
		Dictionary<string, object> value2 = new Dictionary<string, object>
		{
			["_help"] = "Your SC Tools settings. Updates never touch my-settings.",
			["welcomeDismissed"] = s.WelcomeDismissed,
			["lastSeenVersion"] = s.LastSeenVersion ?? "",
			["minimizeToTray"] = s.MinimizeToTray,
			["stopToolsWhenGameCloses"] = s.StopToolsWhenGameCloses,
			["startToolsWhenGameLaunches"] = s.StartToolsWhenGameLaunches,
			["gameProcessName"] = (string.IsNullOrWhiteSpace(s.GameProcessName) ? "StarCitizen" : s.GameProcessName.Trim()),
			["gameFolder"] = s.GameFolder ?? "",
			["scanLogsWhenGameCloses"] = s.ScanLogsWhenGameCloses,
			["repLiveLogTracking"] = s.RepLiveLogTracking,
			["repSaveOcrDebugCrops"] = s.RepSaveOcrDebugCrops,
			["logHandle"] = s.LogHandle ?? "",
			["uiFont"] = s.UiFont ?? "",
			["uiTextScale"] = Math.Max(85, Math.Min(150, s.UiTextScale)),
			["profanityFilter"] = s.ProfanityFilter,
			["autoCheckUpdates"] = s.AutoCheckUpdates,
			["drawerHotkey"] = s.DrawerHotkey ?? "Ctrl+Shift+D",
			["haulHotkey"] = s.HaulHotkey ?? "Ctrl+Shift+H",
			["readySound"] = s.ReadySound ?? "",
			["tools"] = dictionary,
			["splitters"] = s.Splitters ?? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
		};
		SettingsStore.WriteTextSafe(path, JsonSerializer.Serialize(value2, new JsonSerializerOptions
		{
			WriteIndented = true
		}) + Environment.NewLine);
	}

	public static int ReadAntiAfkInterval(string settingsDir)
	{
		if (string.IsNullOrEmpty(settingsDir))
		{
			return 240;
		}
		string path = Path.Combine(settingsDir, "anti-afk.config.json");
		if (!File.Exists(path))
		{
			return 240;
		}
		try
		{
			using JsonDocument jsonDocument = J.ParseFile(path);
			if (J.Has(jsonDocument.RootElement, "intervalSeconds"))
			{
				int val = J.Int(jsonDocument.RootElement, "intervalSeconds", 240);
				return Math.Max(10, Math.Min(3600, val));
			}
		}
		catch
		{
		}
		return 240;
	}

	public static void SaveAntiAfkInterval(string settingsDir, int seconds)
	{
		if (!string.IsNullOrEmpty(settingsDir))
		{
			int num = Math.Max(10, Math.Min(3600, seconds));
			string path = Path.Combine(settingsDir, "anti-afk.config.json");
			Dictionary<string, object> value = new Dictionary<string, object>
			{
				["_help"] = "Anti-AFK settings (saved by SC Tools). intervalSeconds = mouse nudge interval in seconds.",
				["intervalSeconds"] = num
			};
			SettingsStore.WriteTextSafe(path, JsonSerializer.Serialize(value, new JsonSerializerOptions
			{
				WriteIndented = true
			}) + Environment.NewLine);
		}
	}

	private static string ReadNestedStr(string userPath, string defPath, string group, string key, string fallback)
	{
		string[] array = new string[2] { userPath, defPath };
		foreach (string text in array)
		{
			if (string.IsNullOrEmpty(text) || !File.Exists(text))
			{
				continue;
			}
			try
			{
				using JsonDocument jsonDocument = J.ParseFile(text);
				JsonElement e = J.Get(jsonDocument.RootElement, group);
				if (J.IsObj(e) && J.Has(e, key))
				{
					string text2 = J.Str(e, key).Trim();
					if (text2 != "")
					{
						return text2;
					}
				}
			}
			catch
			{
			}
		}
		return fallback;
	}

	public static AppHotkeys ReadAllHotkeys(string root, LauncherSettings s)
	{
		string userPath = SettingsStore.SettingsFile(root, "drawer.config.json");
		string defPath = Path.Combine(root, "tools", "drawer", "config.default.json");
		string userPath2 = SettingsStore.SettingsFile(root, "refinery-timer.config.json");
		string defPath2 = Path.Combine(root, "tools", "refinery-timer", "config.default.json");
		string fallback = ((!string.IsNullOrWhiteSpace(s?.DrawerHotkey)) ? s.DrawerHotkey.Trim() : "Ctrl+Shift+D");
		string fallback2 = ((!string.IsNullOrWhiteSpace(s?.HaulHotkey)) ? s.HaulHotkey.Trim() : "Ctrl+Shift+H");
		return new AppHotkeys
		{
			DrawerToggle = ReadNestedStr(userPath, defPath, "hotkeys", "toggle", fallback),
			DrawerNextPage = ReadNestedStr(userPath, defPath, "hotkeys", "nextPage", "Ctrl+Shift+N"),
			DrawerClickToggle = ReadNestedStr(userPath, defPath, "hotkeys", "clickToggle", "Ctrl+Shift+I"),
			HaulManager = ReadNestedStr(userPath, defPath, "hotkeys", "hauling", fallback2),
			RefineryCapture = ReadNestedStr(userPath2, defPath2, "hotkeys", "capture", "Ctrl+Shift+R"),
			RefineryClearStation = ReadNestedStr(userPath2, defPath2, "hotkeys", "clearStation", "Ctrl+Shift+C"),
			RefineryClearAll = ReadNestedStr(userPath2, defPath2, "hotkeys", "clearAll", "Ctrl+Shift+X"),
			RefineryUndo = ReadNestedStr(userPath2, defPath2, "hotkeys", "undo", "Ctrl+Shift+U"),
			RefineryManager = ReadNestedStr(userPath2, defPath2, "hotkeys", "manager", "Ctrl+Shift+E"),
			TelemetryToggle = TelemetrySettings.Read(root).Hotkey
		};
	}

	public static void SaveAllHotkeys(string root, LauncherSettings s, AppHotkeys hk)
	{
		if (hk != null)
		{
			if (s != null)
			{
				s.DrawerHotkey = (hk.DrawerToggle ?? "").Trim();
				s.HaulHotkey = (hk.HaulManager ?? "").Trim();
			}
			string path = SettingsStore.SettingsFile(root, "drawer.config.json");
			string defaultsPath = Path.Combine(root, "tools", "drawer", "config.default.json");
			Drawer.SaveChangedKey(path, defaultsPath, "hotkeys.toggle", (hk.DrawerToggle ?? "").Trim());
			Drawer.SaveChangedKey(path, defaultsPath, "hotkeys.nextPage", (hk.DrawerNextPage ?? "").Trim());
			Drawer.SaveChangedKey(path, defaultsPath, "hotkeys.clickToggle", (hk.DrawerClickToggle ?? "").Trim());
			Drawer.SaveChangedKey(path, defaultsPath, "hotkeys.hauling", (hk.HaulManager ?? "").Trim());
			string path2 = SettingsStore.SettingsFile(root, "refinery-timer.config.json");
			string defaultsPath2 = Path.Combine(root, "tools", "refinery-timer", "config.default.json");
			Drawer.SaveChangedKey(path2, defaultsPath2, "hotkeys.capture", (hk.RefineryCapture ?? "").Trim());
			Drawer.SaveChangedKey(path2, defaultsPath2, "hotkeys.clearStation", (hk.RefineryClearStation ?? "").Trim());
			Drawer.SaveChangedKey(path2, defaultsPath2, "hotkeys.clearAll", (hk.RefineryClearAll ?? "").Trim());
			Drawer.SaveChangedKey(path2, defaultsPath2, "hotkeys.undo", (hk.RefineryUndo ?? "").Trim());
			Drawer.SaveChangedKey(path2, defaultsPath2, "hotkeys.manager", (hk.RefineryManager ?? "").Trim());
			TelemetrySettings telemetrySettings = TelemetrySettings.Read(root);
			string text = (hk.TelemetryToggle ?? "").Trim();
			if (!string.Equals(telemetrySettings.Hotkey, text, StringComparison.Ordinal))
			{
				telemetrySettings.Hotkey = ((text == "") ? "Ctrl+Shift+T" : text);
				TelemetrySettings.Save(root, telemetrySettings);
			}
		}
	}

	public static string NormalizeHotkey(string hk)
	{
		if (string.IsNullOrWhiteSpace(hk))
		{
			return "";
		}
		List<string> values = (from p in hk.Split(new char[1] { '+' }, StringSplitOptions.RemoveEmptyEntries)
			select p.Trim().ToUpperInvariant() into p
			where p != ""
			select p).ToList();
		return string.Join("+", values);
	}

	public static List<string> FindHotkeyClashes(AppHotkeys hk)
	{
		List<string> list = new List<string>();
		if (hk == null)
		{
			return list;
		}
		(string, string)[] obj = new(string, string)[10]
		{
			("Side Drawer toggle", hk.DrawerToggle),
			("Side Drawer next page", hk.DrawerNextPage),
			("Side Drawer click-through", hk.DrawerClickToggle),
			("Hauling manager", hk.HaulManager),
			("Refinery capture", hk.RefineryCapture),
			("Refinery clear station", hk.RefineryClearStation),
			("Refinery clear all", hk.RefineryClearAll),
			("Refinery undo", hk.RefineryUndo),
			("Refinery job manager", hk.RefineryManager),
			("Telemetry bar toggle", hk.TelemetryToggle)
		};
		Dictionary<string, List<string>> dictionary = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
		(string, string)[] array = obj;
		for (int i = 0; i < array.Length; i++)
		{
			(string, string) tuple = array[i];
			string text = NormalizeHotkey(tuple.Item2);
			if (!(text == ""))
			{
				if (!dictionary.TryGetValue(text, out var value))
				{
					value = (dictionary[text] = new List<string>());
				}
				value.Add(tuple.Item1);
			}
		}
		foreach (KeyValuePair<string, List<string>> item in dictionary)
		{
			if (item.Value.Count > 1)
			{
				list.Add(item.Key + " is used by: " + string.Join(", ", item.Value));
			}
		}
		return list;
	}

	public static string ResolveToolFolder(string root, ToolDef def, LauncherSettings s)
	{
		if (s != null && s.Tools.TryGetValue(def.Id, out var value) && !string.IsNullOrWhiteSpace(value.Folder))
		{
			return value.Folder.Trim();
		}
		return Path.Combine(root, def.DefaultFolder.Replace('\\', Path.DirectorySeparatorChar));
	}

	public static string ToolScriptPath(string root, ToolDef def, LauncherSettings s)
	{
		return Path.Combine(ResolveToolFolder(root, def, s), def.Script);
	}

	public static List<string> ScriptParams(string scriptPath)
	{
		List<string> list = new List<string>();
		if (string.IsNullOrEmpty(scriptPath) || !File.Exists(scriptPath))
		{
			return list;
		}
		string text;
		try
		{
			text = File.ReadAllText(scriptPath);
		}
		catch
		{
			return list;
		}
		Match match = Regex.Match(text, "(?im)^\\s*param\\s*\\(");
		if (!match.Success)
		{
			return list;
		}
		int i = match.Index + match.Length;
		int num = 1;
		StringBuilder stringBuilder = new StringBuilder();
		for (; i < text.Length; i++)
		{
			if (num <= 0)
			{
				break;
			}
			char c = text[i];
			if (c == '#')
			{
				for (; i < text.Length && text[i] != '\n'; i++)
				{
				}
				stringBuilder.Append('\n');
				continue;
			}
			if (c == '(')
			{
				num++;
			}
			else if (c == ')')
			{
				num--;
				if (num == 0)
				{
					break;
				}
			}
			stringBuilder.Append(c);
		}
		foreach (Match item in Regex.Matches(stringBuilder.ToString(), "\\$(\\w+)"))
		{
			if (!list.Contains<string>(item.Groups[1].Value, StringComparer.OrdinalIgnoreCase))
			{
				list.Add(item.Groups[1].Value);
			}
		}
		return list;
	}

	public static bool ScriptHasParam(List<string> declared, string name)
	{
		return declared?.Contains<string>(name, StringComparer.OrdinalIgnoreCase) ?? false;
	}

	private static string Quote(string v)
	{
		return "\"" + (v ?? "").Replace("\"", "\\\"") + "\"";
	}

	public static string ToolArguments(ToolDef def, string root, string scriptPath, string settingsDir, LauncherSettings s, bool setup = false)
	{
		string text = "-NoProfile -ExecutionPolicy Bypass -STA -File " + Quote(scriptPath);
		List<string> list = ScriptParams(scriptPath);
		bool flag = list.Count > 0;
		bool flag2 = def != null && def.Id == "anti-afk";
		if (setup && (!flag || ScriptHasParam(list, "Setup")))
		{
			text += " -Setup";
		}
		if ((flag ? ScriptHasParam(list, "DataDir") : (!flag2)) && !string.IsNullOrEmpty(settingsDir))
		{
			text = text + " -DataDir " + Quote(settingsDir);
		}
		if (!setup && !flag2 && (!flag || ScriptHasParam(list, "FontFamily")))
		{
			string text2 = "";
			if (def != null && !string.IsNullOrEmpty(def.UserConfigFile) && !string.IsNullOrEmpty(settingsDir))
			{
				try
				{
					string path = Path.Combine(settingsDir, def.UserConfigFile);
					if (File.Exists(path))
					{
						using JsonDocument jsonDocument = J.ParseFile(path);
						text2 = J.Str(jsonDocument.RootElement, "fontChoice");
					}
				}
				catch
				{
				}
			}
			string text3 = ((s != null) ? (s.UiFont ?? "") : "");
			int num = s?.UiTextScale ?? 100;
			string c = text2.Trim().ToLowerInvariant();
			int num2 = 100;
			if (c == "" || c == "app" || !UiFonts.Any((UiFontDef f) => f.Id == c))
			{
				c = text3.Trim().ToLowerInvariant();
				if (!UiFonts.Any((UiFontDef f) => f.Id == c))
				{
					c = "standard";
				}
				num2 = ((num <= 0) ? 100 : Math.Max(85, Math.Min(150, num)));
			}
			UiFontDef fontDef = GetFontDef(c);
			text = text + " -FontFamily " + Quote(fontDef.Family);
			if (fontDef.Files.Length != 0 && (!flag || ScriptHasParam(list, "FontFile")))
			{
				text = text + " -FontFile " + Quote(Path.Combine(root ?? "", "fonts", fontDef.Files[0]));
			}
			if (num2 != 100 && (!flag || ScriptHasParam(list, "FontScale")))
			{
				text = text + " -FontScale " + num2.ToString(CultureInfo.InvariantCulture);
			}
		}
		if (!setup && flag2 && (!flag || ScriptHasParam(list, "IntervalSeconds")) && def != null && !string.IsNullOrEmpty(settingsDir))
		{
			try
			{
				string path2 = Path.Combine(settingsDir, def.UserConfigFile);
				if (File.Exists(path2))
				{
					using JsonDocument jsonDocument2 = J.ParseFile(path2);
					if (J.Has(jsonDocument2.RootElement, "intervalSeconds"))
					{
						text = text + " -IntervalSeconds " + J.Int(jsonDocument2.RootElement, "intervalSeconds").ToString(CultureInfo.InvariantCulture);
					}
				}
			}
			catch
			{
			}
		}
		if (!setup && flag2 && flag && ScriptHasParam(list, "PauseFile") && !string.IsNullOrEmpty(settingsDir))
		{
			text = text + " -PauseFile " + Quote(Path.Combine(settingsDir, "anti-afk.pause"));
		}
		return text;
	}

	public static List<string> PassedParamNames(string args)
	{
		List<string> list = new List<string>();
		bool flag = false;
		StringBuilder stringBuilder = new StringBuilder();
		List<string> list2 = new List<string>();
		string text = args ?? "";
		foreach (char c in text)
		{
			if (c == '"')
			{
				flag = !flag;
			}
			else if (!flag && char.IsWhiteSpace(c))
			{
				if (stringBuilder.Length > 0)
				{
					list2.Add(stringBuilder.ToString());
				}
				stringBuilder.Clear();
			}
			else
			{
				stringBuilder.Append(c);
			}
		}
		if (stringBuilder.Length > 0)
		{
			list2.Add(stringBuilder.ToString());
		}
		foreach (string item in list2)
		{
			if (item.StartsWith("-") && item.Length > 1 && !char.IsDigit(item[1]))
			{
				list.Add(item.Substring(1));
			}
		}
		return list;
	}

	public static string PowerShellExe()
	{
		string environmentVariable = Environment.GetEnvironmentVariable("SystemRoot");
		if (!string.IsNullOrEmpty(environmentVariable))
		{
			string text = Path.Combine(environmentVariable, "System32", "WindowsPowerShell", "v1.0", "powershell.exe");
			if (File.Exists(text))
			{
				return text;
			}
		}
		return "powershell.exe";
	}

	public static string BackupSettings(string root)
	{
		string text = SettingsStore.SettingsDir(root);
		if (!Directory.Exists(text) || Directory.GetFiles(text, "*", SearchOption.AllDirectories).Length == 0)
		{
			throw new InvalidOperationException("Nothing in my-settings to back up yet.");
		}
		string text2 = Path.Combine(root, "my-settings-backups");
		Directory.CreateDirectory(text2);
		string text3 = Path.Combine(text2, "my-settings-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".zip");
		ZipFile.CreateFromDirectory(text, text3, CompressionLevel.Optimal, includeBaseDirectory: false);
		return text3;
	}

	public static List<CreditEntry> GetCredits(string root, GameData data = null)
	{
		List<CreditEntry> list = new List<CreditEntry>();
		List<string> list2 = new List<string> { "Crafting recipes, Wikelo trades, where Wikelo items are found, and quality effects (Blueprints tab, drawer, and Loadout planner)." };
		if (data != null && data.Ships != null && data.Ships.Ok)
		{
			list2.Add("Hangar ship data: " + data.Ships.Ships.Count + " ships, taken " + data.Ships.Date + " (game " + data.Ships.GameVersion + ").");
		}
		if (data != null && data.LoadoutPlan != null && data.LoadoutPlan.Ok)
		{
			list2.Add("Loadout planner: " + data.LoadoutPlan.Items.Count + " parts and " + data.LoadoutPlan.Ships.Count + " ships, taken " + data.LoadoutPlan.Date + ".");
		}
		list2.Add("Datamined from the game files. Free for non-commercial use with credit.");
		list.Add(new CreditEntry
		{
			Title = "Star Citizen Wiki API",
			Url = "https://api.star-citizen.wiki",
			Lines = list2
		});
		List<string> list3 = new List<string>();
		if (data != null && data.UexPrices != null && data.UexPrices.Ok)
		{
			list3.Add("Hauling sell prices: " + data.UexPrices.Commodities.Count + " commodities, " + data.UexPrices.Terminals.Count + " terminals, taken " + data.UexPrices.Date + " (UEX API 2.0).");
		}
		if (data != null && data.ShipPrices != null && data.ShipPrices.Ok)
		{
			list3.Add("Where to Buy: " + ShipPrices.FilterList(data.ShipPrices, "").Count + " buyable/rentable ships (from " + data.ShipPrices.Ships.Count + " listed), taken " + data.ShipPrices.Date + ".");
		}
		if (data != null && data.Trade != null && data.Trade.Ok)
		{
			list3.Add("Suggest a haul: " + data.Trade.Pairs.Count + " trade pairs across " + data.Trade.Terminals.Count + " terminals, taken " + data.Trade.Date + ".");
		}
		list3.Add("Crowdsourced by the Star Citizen community.");
		list.Add(new CreditEntry
		{
			Title = "UEX (uexcorp.space)",
			Url = "https://uexcorp.space",
			Lines = list3
		});
		list.Add(new CreditEntry
		{
			Title = "HangarXPLOR & FleetYards",
			Url = "https://github.com/dolkensp/HangarXPLOR",
			Lines = new List<string> { "SC Tools reads hangar export JSON files (Hangar tab). No code from either project is used." }
		});
		list.Add(new CreditEntry
		{
			Title = "Smart Citizen (Osiris DevWorks, LLC), Apache-2.0",
			Url = "https://github.com/Osiris-DevWorks/smart-citizen",
			Lines = new List<string> { "The Mining Overlay's fast reader is a C# port of its digit-reading method and glyphs, plus its unit guard (#592). Confirmed the Received Blueprint log line." }
		});
		list.Add(new CreditEntry
		{
			Title = "Fonts: OpenDyslexic, Atkinson Hyperlegible, Lexend",
			Url = "",
			Lines = new List<string> { "Bundled privately in fonts\\ under the SIL Open Font License 1.1." }
		});
		list.Add(new CreditEntry
		{
			Title = "Promethean Recovery Group",
			Url = "",
			Lines = new List<string> { "Made as a perk for members of Promethean Recovery Group. The app icon is the PRG logo." }
		});
		list.Add(new CreditEntry
		{
			Title = "Cloud Imperium Games",
			Url = "",
			Lines = new List<string> { "Star Citizen is a registered trademark of Cloud Imperium Rights LLC. SC Tools is a fan-made tool and is not affiliated with Cloud Imperium Games." }
		});
		return list;
	}
}
