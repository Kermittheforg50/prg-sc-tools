using System;
using System.IO;
using ScTools.Core;
using Xunit;

namespace ScTools.Tests;

public class FeatureTests
{
	[Fact]
	public void NoAirSubtitleIsAlwaysCheckYourHelmet()
	{
		var clean = CenterAlertText.Format(CenterAlertKind.NoAir, 80, profanityFilter: true);
		var spicy = CenterAlertText.Format(CenterAlertKind.NoAir, 80, profanityFilter: false);
		Assert.Equal("NO AIR", clean.Title);
		Assert.Equal("CHECK YOUR HELMET", clean.Subtitle);
		Assert.Equal("CHECK YOUR HELMET", spicy.Subtitle);
		Assert.DoesNotContain("DUMBASS", spicy.Subtitle);
	}

	[Fact]
	public void HelmetOffKeepsSpicySubtitleWhenFilterOff()
	{
		var spicy = CenterAlertText.Format(CenterAlertKind.HelmetOff, 62, profanityFilter: false);
		Assert.Contains("DUMBASS", spicy.Subtitle);
		var clean = CenterAlertText.Format(CenterAlertKind.HelmetOff, 62, profanityFilter: true);
		Assert.DoesNotContain("DUMBASS", clean.Subtitle);
	}

	[Fact]
	public void BodyTempAlertsHaveNoProfanity()
	{
		var hot = CenterAlertText.Format(CenterAlertKind.Hyperthermia, 100, false);
		var cold = CenterAlertText.Format(CenterAlertKind.Hypothermia, 100, false);
		Assert.Equal("HYPERTHERMIA IMMINENT", hot.Title);
		Assert.Equal("GO FIND A POOL", hot.Subtitle);
		Assert.Equal("HYPOTHERMIA IMMINENT", cold.Title);
		Assert.Equal("GO FIND A FIREPLACE", cold.Subtitle);
	}

	[Fact]
	public void BodyTempEvaluatorUsesCelsiusThresholds()
	{
		var actor = new TelemetryActor { BodyTemp = new TelemetryGauge { Current = 39.2f, HasValue = true } };
		Assert.Equal(CenterAlertKind.Hyperthermia, BodyTempEvaluator.Evaluate(actor));
		actor.BodyTemp = new TelemetryGauge { Current = 34.8f, HasValue = true };
		Assert.Equal(CenterAlertKind.Hypothermia, BodyTempEvaluator.Evaluate(actor));
		actor.BodyTemp = new TelemetryGauge { Current = 37.0f, HasValue = true };
		Assert.Equal(CenterAlertKind.None, BodyTempEvaluator.Evaluate(actor));
	}

	[Fact]
	public void GameProcessStripsExe()
	{
		Assert.Equal("StarCitizen", GameProcess.NormalizeName("StarCitizen.exe"));
		Assert.Equal("StarCitizen", GameProcess.NormalizeName(""));
	}

	[Fact]
	public void DeathLogParserFindsActorDeath()
	{
		string text = "<2026-12-24T10:00:00.000Z> [Notice] <Actor Death> CActor::Kill\nplain line\n";
		var events = DeathLogParser.Parse(text, "Game.log");
		Assert.Single(events);
		Assert.Contains("<Actor Death>", events[0].Line);
	}

	[Fact]
	public void SessionLogStorePrunesOlderThan30Days()
	{
		string root = Path.Combine(Path.GetTempPath(), "sctools-test-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(Path.Combine(root, "my-settings", "session-logs"));
		try
		{
			DateTime now = new DateTime(2026, 12, 24);
			File.WriteAllText(SessionLogStore.DayFile(root, now.AddDays(-40)), "old");
			File.WriteAllText(SessionLogStore.DayFile(root, now.AddDays(-2)), "keep");
			SessionLogStore.Prune(root, now);
			Assert.False(File.Exists(SessionLogStore.DayFile(root, now.AddDays(-40))));
			Assert.True(File.Exists(SessionLogStore.DayFile(root, now.AddDays(-2))));
		}
		finally
		{
			try { Directory.Delete(root, true); } catch { }
		}
	}

	[Fact]
	public void MultiPlantPowerUsesErkulFormula()
	{
		Assert.Equal(24, Loadout.PowerAvailable(TwoPlants(20, 20, 2, 2)));
		Assert.Equal(26, Loadout.PowerAvailable(TwoPlants(21, 21, 2, 2)));
		Assert.Equal(20, Loadout.PowerAvailable(OnePlant(20, 2)));
	}

	private static LoadoutState OnePlant(double gp, int size)
	{
		return new LoadoutState
		{
			Slots =
			{
				PlantSlot(gp, size)
			}
		};
	}

	private static LoadoutState TwoPlants(double a, double b, int sa, int sb)
	{
		return new LoadoutState
		{
			Slots =
			{
				PlantSlot(a, sa),
				PlantSlot(b, sb)
			}
		};
	}

	private static LoadoutSlot PlantSlot(double gp, int size)
	{
		var doc = System.Text.Json.JsonDocument.Parse("{\"t\":\"PowerPlant\",\"s\":" + size + ",\"gp\":" + gp.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}");
		return new LoadoutSlot
		{
			Type = "PowerPlant",
			Size = size,
			Item = doc.RootElement.Clone(),
			Enabled = true
		};
	}

	[Fact]
	public void UpdaterStagesInsideAppUpdateFolder()
	{
		string script = Updater.BuildUpdateScript(1, @"C:\SC-Tools\_update\staging", @"C:\SC-Tools", @"C:\SC-Tools\SC-Tools.exe");
		Assert.Contains("_update", script);
		Assert.DoesNotContain("%TEMP%", script);
	}

}
