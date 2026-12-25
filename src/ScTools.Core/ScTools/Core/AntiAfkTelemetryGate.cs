using System;
using System.IO;

namespace ScTools.Core;

public static class AntiAfkTelemetryGate
{
	public const string PauseFileName = "anti-afk.pause";

	public const string StatusPausedMenu = "Paused (in menu / loading)";

	public static string PauseFilePath(string settingsDir)
	{
		return Path.Combine(settingsDir ?? "", "anti-afk.pause");
	}

	public static bool ShouldPause(bool telemetryConnected, TelemetryFrame f)
	{
		if (!telemetryConnected || f == null)
		{
			return false;
		}
		if (f.MenuOpen)
		{
			return true;
		}
		return f.GameState != ScGameState.InGame;
	}

	public static bool Apply(string settingsDir, bool telemetryConnected, TelemetryFrame f)
	{
		bool flag = ShouldPause(telemetryConnected, f);
		if (string.IsNullOrEmpty(settingsDir))
		{
			return flag;
		}
		string path = PauseFilePath(settingsDir);
		try
		{
			if (flag)
			{
				if (!File.Exists(path))
				{
					Directory.CreateDirectory(settingsDir);
					File.WriteAllText(path, "paused by SC Tools live telemetry" + Environment.NewLine);
				}
			}
			else if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
		return flag;
	}
}
