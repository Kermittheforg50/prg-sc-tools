using System;

namespace ScTools.Core;

public sealed class CenterAlertController
{
	public const double NoAirSeconds = 5.0;

	private bool? lastBreathable;

	private DateTime noAirUntil = DateTime.MinValue;

	private bool helmetLatched;

	public bool HelmetLatched => helmetLatched;

	public void Reset()
	{
		lastBreathable = null;
		noAirUntil = DateTime.MinValue;
		helmetLatched = false;
	}

	public CenterAlertState Update(TelemetryFrame frame, TelemetryAlerts alerts, TelemetryMode mode, bool connected, int oxygenSafePct, DateTime now)
	{
		CenterAlertState centerAlertState = new CenterAlertState();
		if (!connected || frame?.Actor == null)
		{
			Reset();
			return centerAlertState;
		}
		TelemetryActor actor = frame.Actor;
		bool flag = !actor.Health.HasValue || actor.Health.Percent > 0.5f;
		bool flag2 = mode == TelemetryMode.OnFoot;
		int oxygenPct = (actor.Oxygen.HasValue ? ((int)Math.Round(actor.Oxygen.Percent)) : 100);
		centerAlertState.OxygenPct = oxygenPct;
		if (actor.HasEnvironment)
		{
			if (actor.BreathableAtmosphere)
			{
				lastBreathable = true;
				noAirUntil = DateTime.MinValue;
			}
			else
			{
				if (lastBreathable != false && flag2 && flag)
				{
					noAirUntil = now.AddSeconds(5.0);
				}
				lastBreathable = false;
			}
		}
		if (!flag)
		{
			helmetLatched = false;
		}
		else if ((alerts?.HelmetOff ?? false) && flag2)
		{
			helmetLatched = true;
		}
		if (helmetLatched && actor.Oxygen.HasValue && actor.Oxygen.Percent >= (float)oxygenSafePct && (alerts == null || !alerts.HelmetOff))
		{
			helmetLatched = false;
		}
		if (helmetLatched && !actor.Oxygen.HasValue && actor.HasEnvironment && actor.BreathableAtmosphere)
		{
			helmetLatched = false;
		}
		CenterAlertKind body = BodyTempEvaluator.Evaluate(actor);
		if (helmetLatched)
		{
			centerAlertState.Kind = CenterAlertKind.HelmetOff;
		}
		else if (now < noAirUntil)
		{
			centerAlertState.Kind = CenterAlertKind.NoAir;
			centerAlertState.NoAirSecondsLeft = (noAirUntil - now).TotalSeconds;
		}
		else if (flag2 && flag && body != CenterAlertKind.None)
		{
			centerAlertState.Kind = body;
		}
		return centerAlertState;
	}
}
