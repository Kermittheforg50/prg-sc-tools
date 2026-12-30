using System;
using System.Collections.Generic;

namespace ScTools.Core;

public sealed class LauncherSettings
{
	public bool WelcomeDismissed;

	public string LastSeenVersion = "";

	public bool MinimizeToTray;

	public bool StopToolsWhenGameCloses = true;

	public bool StartToolsWhenGameLaunches;

	public string GameProcessName = "StarCitizen";

	public string GameFolder = "";

	public bool ScanLogsWhenGameCloses;

	public bool RepLiveLogTracking;

	/// <summary>Save the OCR crops of each Delphi scan to logs/ocr-debug for troubleshooting.</summary>
	public bool RepSaveOcrDebugCrops;

	public string LogHandle = "";

	public string UiFont = "";

	public int UiTextScale = 100;

	public bool ProfanityFilter = true;

	public bool AutoCheckUpdates = true;

	public string DrawerHotkey = "Ctrl+Shift+D";

	public string HaulHotkey = "Ctrl+Shift+H";

	public string ReadySound = "sounds\\chime.wav";

	public Dictionary<string, ToolPref> Tools = new Dictionary<string, ToolPref>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, int> Splitters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public int GetSplitter(string key, int fallback)
	{
		if (string.IsNullOrEmpty(key) || !Splitters.TryGetValue(key, out var value) || value < 120)
		{
			return fallback;
		}
		return value;
	}

	public void SetSplitter(string key, int value)
	{
		if (!string.IsNullOrEmpty(key) && value >= 120)
		{
			Splitters[key] = value;
		}
	}
}
