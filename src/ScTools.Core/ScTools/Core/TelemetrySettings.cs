using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ScTools.Core;

public sealed class TelemetrySettings
{
	public const string FileName = "telemetry.config.json";

	public const string DefaultHost = "127.0.0.1";

	public const int DefaultPort = 2942;

	public const string DefaultHotkey = "Ctrl+Shift+T";

	public bool Enabled;

	public string Host = "127.0.0.1";

	public int Port = 2942;

	public string Passphrase = "";

	public string DockEdge = "top";

	public string Monitor = "primary";

	public double Opacity = 0.92;

	public int BarScale = 100;

	public bool ClickThrough = true;

	public string Hotkey = "Ctrl+Shift+T";

	public int LowFoodPercent = 25;

	public int LowHydrationPercent = 25;

	public int LowOxygenPercent = 95;

	public bool DemoMode;

	public static TelemetrySettings Read(string root)
	{
		TelemetrySettings telemetrySettings = new TelemetrySettings();
		if (string.IsNullOrEmpty(root))
		{
			return telemetrySettings;
		}
		string path = SettingsStore.SettingsFile(root, "telemetry.config.json");
		if (!File.Exists(path))
		{
			return telemetrySettings;
		}
		try
		{
			using JsonDocument jsonDocument = J.ParseFile(path);
			JsonElement rootElement = jsonDocument.RootElement;
			if (!J.IsObj(rootElement))
			{
				return telemetrySettings;
			}
			if (J.Has(rootElement, "enabled"))
			{
				telemetrySettings.Enabled = J.Bool(rootElement, "enabled").GetValueOrDefault();
			}
			string text = J.Str(rootElement, "host").Trim();
			if (text != "")
			{
				telemetrySettings.Host = text;
			}
			if (J.Has(rootElement, "port"))
			{
				telemetrySettings.Port = Math.Clamp(J.Int(rootElement, "port", 2942), 1024, 65535);
			}
			telemetrySettings.Passphrase = J.Str(rootElement, "passphrase");
			string text2 = J.Str(rootElement, "dockEdge").Trim().ToLowerInvariant();
			if (text2 == "top" || text2 == "bottom")
			{
				telemetrySettings.DockEdge = text2;
			}
			string text3 = J.Str(rootElement, "monitor").Trim();
			if (text3 != "")
			{
				telemetrySettings.Monitor = text3;
			}
			if (J.Has(rootElement, "opacity"))
			{
				telemetrySettings.Opacity = Math.Clamp(J.Num(rootElement, "opacity", 0.92), 0.35, 1.0);
			}
			if (J.Has(rootElement, "barScale"))
			{
				telemetrySettings.BarScale = Math.Clamp(J.Int(rootElement, "barScale", 100), 80, 200);
			}
			if (J.Has(rootElement, "clickThrough"))
			{
				telemetrySettings.ClickThrough = J.Bool(rootElement, "clickThrough").GetValueOrDefault(true);
			}
			string text4 = J.Str(rootElement, "hotkey").Trim();
			if (text4 != "")
			{
				telemetrySettings.Hotkey = text4;
			}
			if (J.Has(rootElement, "lowFoodPercent"))
			{
				telemetrySettings.LowFoodPercent = Math.Clamp(J.Int(rootElement, "lowFoodPercent", 25), 5, 80);
			}
			if (J.Has(rootElement, "lowHydrationPercent"))
			{
				telemetrySettings.LowHydrationPercent = Math.Clamp(J.Int(rootElement, "lowHydrationPercent", 25), 5, 80);
			}
			if (J.Has(rootElement, "lowOxygenPercent"))
			{
				telemetrySettings.LowOxygenPercent = Math.Clamp(J.Int(rootElement, "lowOxygenPercent", 95), 20, 99);
			}
			if (J.Has(rootElement, "demoMode"))
			{
				telemetrySettings.DemoMode = J.Bool(rootElement, "demoMode").GetValueOrDefault();
			}
		}
		catch
		{
		}
		return telemetrySettings;
	}

	public static void Save(string root, TelemetrySettings s)
	{
		if (string.IsNullOrEmpty(root) || s == null)
		{
			return;
		}
		string path = SettingsStore.SettingsFile(root, "telemetry.config.json");
		Dictionary<string, object> dictionary = new Dictionary<string, object>
		{
			["_help"] = "SC Tools 2.1 live telemetry settings (SC 5.0 GameTelemetryService gRPC). Updates never touch my-settings.",
			["enabled"] = s.Enabled,
			["host"] = (string.IsNullOrWhiteSpace(s.Host) ? "127.0.0.1" : s.Host.Trim()),
			["port"] = Math.Clamp(s.Port, 1024, 65535),
			["passphrase"] = s.Passphrase ?? "",
			["dockEdge"] = (string.Equals(s.DockEdge, "bottom", StringComparison.OrdinalIgnoreCase) ? "bottom" : "top"),
			["monitor"] = (string.IsNullOrWhiteSpace(s.Monitor) ? "primary" : s.Monitor.Trim()),
			["opacity"] = Math.Round(Math.Clamp(s.Opacity, 0.35, 1.0), 2),
			["barScale"] = Math.Clamp(s.BarScale, 80, 200),
			["clickThrough"] = s.ClickThrough,
			["hotkey"] = (string.IsNullOrWhiteSpace(s.Hotkey) ? "Ctrl+Shift+T" : s.Hotkey.Trim()),
			["lowFoodPercent"] = Math.Clamp(s.LowFoodPercent, 5, 80),
			["lowHydrationPercent"] = Math.Clamp(s.LowHydrationPercent, 5, 80),
			["lowOxygenPercent"] = Math.Clamp(s.LowOxygenPercent, 20, 99),
			["demoMode"] = s.DemoMode
		};
		if (File.Exists(path))
		{
			try
			{
				using JsonDocument jsonDocument = J.ParseFile(path);
				if (J.IsObj(jsonDocument.RootElement))
				{
					foreach (JsonProperty item in jsonDocument.RootElement.EnumerateObject())
					{
						if (!dictionary.ContainsKey(item.Name))
						{
							dictionary[item.Name] = item.Value.Clone();
						}
					}
				}
			}
			catch
			{
			}
		}
		SettingsStore.WriteTextSafe(path, JsonSerializer.Serialize(dictionary, new JsonSerializerOptions
		{
			WriteIndented = true
		}) + Environment.NewLine);
	}
}
