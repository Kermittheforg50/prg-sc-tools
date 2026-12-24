using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ScTools.Core;

public sealed class TelemetryFeatureSettings
{
	public bool QtArrivalDing = true;

	public int QtArrivalLeadSeconds = 15;

	public int QuantumArrivalMinJumpSeconds = 30;

	public bool ShieldHitAlert = true;

	public int ShieldDropPercent = 5;

	public bool ExtremeTempWarning = true;

	public int ExtremeColdC = -60;

	public int ExtremeHeatC = 100;

	public bool ArmisticeIndicator = true;

	public bool AntiAfkPauseInMenus = true;

	public bool HaulingAutoShip = true;

	public bool HaulingAutoLocation;

	public bool CenterScreenAlerts = true;

	public string QtArrivalSound = "quantum-ready.wav";

	public bool LowHydrationSoundAlert = true;

	public string LowHydrationSound = "glug.wav";

	public bool LowFoodSoundAlert = true;

	public string LowFoodSound = "stomach-grumble.wav";

	public bool ShowBoost = true;

	public bool ShowAtmoInstruments = true;

	public bool ShowCruiseAndLights = true;

	public bool DoorOpenAlert = true;

	public bool DoorBreachAlertWhileLanded;

	public string DoorBreachSound = "klaxon.wav";

	public bool MajorFaultsAlert = true;

	public bool ShieldFaceAlert = true;

	public static TelemetryFeatureSettings Read(string root)
	{
		TelemetryFeatureSettings telemetryFeatureSettings = new TelemetryFeatureSettings();
		if (string.IsNullOrEmpty(root))
		{
			return telemetryFeatureSettings;
		}
		string path = SettingsStore.SettingsFile(root, "telemetry.config.json");
		if (!File.Exists(path))
		{
			return telemetryFeatureSettings;
		}
		try
		{
			using JsonDocument jsonDocument = J.ParseFile(path);
			JsonElement rootElement = jsonDocument.RootElement;
			if (!J.IsObj(rootElement))
			{
				return telemetryFeatureSettings;
			}
			if (J.Has(rootElement, "qtArrivalDing"))
			{
				telemetryFeatureSettings.QtArrivalDing = J.Bool(rootElement, "qtArrivalDing").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "qtArrivalLeadSeconds"))
			{
				telemetryFeatureSettings.QtArrivalLeadSeconds = Math.Clamp(J.Int(rootElement, "qtArrivalLeadSeconds", 15), 3, 120);
			}
			if (J.Has(rootElement, "quantumArrivalMinJumpSeconds"))
			{
				telemetryFeatureSettings.QuantumArrivalMinJumpSeconds = Math.Clamp(J.Int(rootElement, "quantumArrivalMinJumpSeconds", 30), 0, 300);
			}
			if (J.Has(rootElement, "shieldHitAlert"))
			{
				telemetryFeatureSettings.ShieldHitAlert = J.Bool(rootElement, "shieldHitAlert").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "shieldDropPercent"))
			{
				telemetryFeatureSettings.ShieldDropPercent = Math.Clamp(J.Int(rootElement, "shieldDropPercent", 5), 2, 50);
			}
			if (J.Has(rootElement, "extremeTempWarning"))
			{
				telemetryFeatureSettings.ExtremeTempWarning = J.Bool(rootElement, "extremeTempWarning").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "extremeColdC"))
			{
				telemetryFeatureSettings.ExtremeColdC = Math.Clamp(J.Int(rootElement, "extremeColdC", -60), -250, 10);
			}
			if (J.Has(rootElement, "extremeHeatC"))
			{
				telemetryFeatureSettings.ExtremeHeatC = Math.Clamp(J.Int(rootElement, "extremeHeatC", 100), 40, 600);
			}
			if (J.Has(rootElement, "armisticeIndicator"))
			{
				telemetryFeatureSettings.ArmisticeIndicator = J.Bool(rootElement, "armisticeIndicator").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "antiAfkPauseInMenus"))
			{
				telemetryFeatureSettings.AntiAfkPauseInMenus = J.Bool(rootElement, "antiAfkPauseInMenus").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "haulingAutoShip"))
			{
				telemetryFeatureSettings.HaulingAutoShip = J.Bool(rootElement, "haulingAutoShip").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "haulingAutoLocation"))
			{
				telemetryFeatureSettings.HaulingAutoLocation = J.Bool(rootElement, "haulingAutoLocation").GetValueOrDefault();
			}
			if (J.Has(rootElement, "centerScreenAlerts"))
			{
				telemetryFeatureSettings.CenterScreenAlerts = J.Bool(rootElement, "centerScreenAlerts").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "qtArrivalSound"))
			{
				telemetryFeatureSettings.QtArrivalSound = J.Str(rootElement, "qtArrivalSound").Trim();
			}
			if (J.Has(rootElement, "lowHydrationSoundAlert"))
			{
				telemetryFeatureSettings.LowHydrationSoundAlert = J.Bool(rootElement, "lowHydrationSoundAlert").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "lowHydrationSound"))
			{
				telemetryFeatureSettings.LowHydrationSound = J.Str(rootElement, "lowHydrationSound").Trim();
			}
			if (J.Has(rootElement, "lowFoodSoundAlert"))
			{
				telemetryFeatureSettings.LowFoodSoundAlert = J.Bool(rootElement, "lowFoodSoundAlert").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "lowFoodSound"))
			{
				telemetryFeatureSettings.LowFoodSound = J.Str(rootElement, "lowFoodSound").Trim();
			}
			if (J.Has(rootElement, "showBoost"))
			{
				telemetryFeatureSettings.ShowBoost = J.Bool(rootElement, "showBoost").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "showAtmoInstruments"))
			{
				telemetryFeatureSettings.ShowAtmoInstruments = J.Bool(rootElement, "showAtmoInstruments").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "showCruiseAndLights"))
			{
				telemetryFeatureSettings.ShowCruiseAndLights = J.Bool(rootElement, "showCruiseAndLights").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "doorOpenAlert"))
			{
				telemetryFeatureSettings.DoorOpenAlert = J.Bool(rootElement, "doorOpenAlert").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "doorBreachAlertWhileLanded"))
			{
				telemetryFeatureSettings.DoorBreachAlertWhileLanded = J.Bool(rootElement, "doorBreachAlertWhileLanded").GetValueOrDefault();
			}
			if (J.Has(rootElement, "doorBreachSound"))
			{
				telemetryFeatureSettings.DoorBreachSound = J.Str(rootElement, "doorBreachSound").Trim();
			}
			if (J.Has(rootElement, "majorFaultsAlert"))
			{
				telemetryFeatureSettings.MajorFaultsAlert = J.Bool(rootElement, "majorFaultsAlert").GetValueOrDefault(true);
			}
			if (J.Has(rootElement, "shieldFaceAlert"))
			{
				telemetryFeatureSettings.ShieldFaceAlert = J.Bool(rootElement, "shieldFaceAlert").GetValueOrDefault(true);
			}
		}
		catch
		{
		}
		return telemetryFeatureSettings;
	}

	public static void Save(string root, TelemetryFeatureSettings s)
	{
		if (string.IsNullOrEmpty(root) || s == null)
		{
			return;
		}
		string path = SettingsStore.SettingsFile(root, "telemetry.config.json");
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		if (File.Exists(path))
		{
			try
			{
				using JsonDocument jsonDocument = J.ParseFile(path);
				if (J.IsObj(jsonDocument.RootElement))
				{
					foreach (JsonProperty item in jsonDocument.RootElement.EnumerateObject())
					{
						dictionary[item.Name] = item.Value.Clone();
					}
				}
			}
			catch
			{
			}
		}
		if (!dictionary.ContainsKey("_help"))
		{
			dictionary["_help"] = "SC Tools live telemetry settings (SC 5.0 GameTelemetryService gRPC). Updates never touch my-settings.";
		}
		dictionary["qtArrivalDing"] = s.QtArrivalDing;
		dictionary["qtArrivalLeadSeconds"] = Math.Clamp(s.QtArrivalLeadSeconds, 3, 120);
		dictionary["quantumArrivalMinJumpSeconds"] = Math.Clamp(s.QuantumArrivalMinJumpSeconds, 0, 300);
		dictionary["shieldHitAlert"] = s.ShieldHitAlert;
		dictionary["shieldDropPercent"] = Math.Clamp(s.ShieldDropPercent, 2, 50);
		dictionary["extremeTempWarning"] = s.ExtremeTempWarning;
		dictionary["extremeColdC"] = Math.Clamp(s.ExtremeColdC, -250, 10);
		dictionary["extremeHeatC"] = Math.Clamp(s.ExtremeHeatC, 40, 600);
		dictionary["armisticeIndicator"] = s.ArmisticeIndicator;
		dictionary["antiAfkPauseInMenus"] = s.AntiAfkPauseInMenus;
		dictionary["haulingAutoShip"] = s.HaulingAutoShip;
		dictionary["haulingAutoLocation"] = s.HaulingAutoLocation;
		dictionary["centerScreenAlerts"] = s.CenterScreenAlerts;
		dictionary["qtArrivalSound"] = s.QtArrivalSound ?? "quantum-ready.wav";
		dictionary["lowHydrationSoundAlert"] = s.LowHydrationSoundAlert;
		dictionary["lowHydrationSound"] = s.LowHydrationSound ?? "glug.wav";
		dictionary["lowFoodSoundAlert"] = s.LowFoodSoundAlert;
		dictionary["lowFoodSound"] = s.LowFoodSound ?? "stomach-grumble.wav";
		dictionary["showBoost"] = s.ShowBoost;
		dictionary["showAtmoInstruments"] = s.ShowAtmoInstruments;
		dictionary["showCruiseAndLights"] = s.ShowCruiseAndLights;
		dictionary["doorOpenAlert"] = s.DoorOpenAlert;
		dictionary["doorBreachAlertWhileLanded"] = s.DoorBreachAlertWhileLanded;
		dictionary["doorBreachSound"] = s.DoorBreachSound ?? "klaxon.wav";
		dictionary["majorFaultsAlert"] = s.MajorFaultsAlert;
		dictionary["shieldFaceAlert"] = s.ShieldFaceAlert;
		SettingsStore.WriteTextSafe(path, JsonSerializer.Serialize(dictionary, new JsonSerializerOptions
		{
			WriteIndented = true
		}) + Environment.NewLine);
	}
}
