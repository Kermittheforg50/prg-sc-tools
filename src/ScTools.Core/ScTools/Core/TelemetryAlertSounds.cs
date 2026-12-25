using System;
using System.IO;

namespace ScTools.Core;

public static class TelemetryAlertSounds
{
	public static readonly (string Id, string Label)[] BuiltInChoices = new(string, string)[9]
	{
		("", "Mute (no sound)"),
		("glug.wav", "Liquid Glug (hydration)"),
		("stomach-grumble.wav", "Stomach Grumble (hunger)"),
		("quantum-ready.wav", "Quantum Arrival Chime"),
		("chime.wav", "Soft Chime"),
		("comm-beep.wav", "Comm Beep"),
		("klaxon.wav", "Hull Klaxon (breach)"),
		("reactor-alarm.wav", "Reactor Alarm"),
		("system", "Windows Default Beep")
	};

	public static string ResolvePath(string root, string soundId)
	{
		if (string.IsNullOrWhiteSpace(soundId))
		{
			return "";
		}
		string text = soundId.Trim();
		if (string.Equals(text, "system", StringComparison.OrdinalIgnoreCase))
		{
			return "system";
		}
		if (Path.IsPathRooted(text) && File.Exists(text))
		{
			return text;
		}
		if (!string.IsNullOrEmpty(root))
		{
			string text2 = Path.Combine(root, "tools", "refinery-timer", "sounds", Path.GetFileName(text));
			if (File.Exists(text2))
			{
				return text2;
			}
			string text3 = Path.Combine(root, text);
			if (File.Exists(text3))
			{
				return text3;
			}
		}
		return text;
	}
}
