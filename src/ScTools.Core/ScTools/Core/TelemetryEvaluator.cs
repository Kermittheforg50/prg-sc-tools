namespace ScTools.Core;

public static class TelemetryEvaluator
{
	public static TelemetryMode DetectMode(TelemetryFrame frame, bool connected)
	{
		if (!connected || frame == null)
		{
			return TelemetryMode.Offline;
		}
		if (frame.GameState == ScGameState.FrontEnd || frame.GameState == ScGameState.Loading)
		{
			return TelemetryMode.Menu;
		}
		if (frame.Vehicle != null)
		{
			return TelemetryMode.Cockpit;
		}
		if (frame.Actor != null)
		{
			return TelemetryMode.OnFoot;
		}
		return TelemetryMode.Offline;
	}

	public static TelemetryAlerts EvaluateAlerts(TelemetryFrame frame, TelemetrySettings settings, float? previousOxygenPct = null)
	{
		TelemetryAlerts telemetryAlerts = new TelemetryAlerts();
		if (frame?.Actor == null)
		{
			return telemetryAlerts;
		}
		TelemetryActor actor = frame.Actor;
		int num = settings?.LowFoodPercent ?? 25;
		int num2 = settings?.LowHydrationPercent ?? 25;
		int num3 = settings?.LowOxygenPercent ?? 95;
		if (actor.HasEnvironment && !actor.BreathableAtmosphere)
		{
			telemetryAlerts.NoAir = true;
		}
		bool flag = !actor.Health.HasValue || actor.Health.Percent > 0.5f;
		float num4 = (actor.Oxygen.HasValue ? actor.Oxygen.Percent : 100f);
		if (actor.Oxygen.HasValue && num4 < (float)num3)
		{
			telemetryAlerts.LowOxygen = true;
		}
		if (actor.DirectHelmetEquipped.HasValue)
		{
			if (!actor.DirectHelmetEquipped.Value && telemetryAlerts.NoAir)
			{
				telemetryAlerts.HelmetOff = true;
				telemetryAlerts.HelmetOffInferred = false;
			}
		}
		else if (telemetryAlerts.NoAir && flag && actor.Oxygen.HasValue && ((previousOxygenPct.HasValue && previousOxygenPct.Value - num4 >= 0.25f) || num4 < (float)num3))
		{
			telemetryAlerts.HelmetOff = true;
			telemetryAlerts.HelmetOffInferred = true;
		}
		if (actor.Hunger.HasValue && actor.Hunger.Percent <= (float)num)
		{
			telemetryAlerts.LowFood = true;
		}
		if (actor.Thirst.HasValue && actor.Thirst.Percent <= (float)num2)
		{
			telemetryAlerts.LowHydration = true;
		}
		if (actor.Health.HasValue && actor.Health.Percent <= 35f)
		{
			telemetryAlerts.LowHealth = true;
		}
		return telemetryAlerts;
	}
}
