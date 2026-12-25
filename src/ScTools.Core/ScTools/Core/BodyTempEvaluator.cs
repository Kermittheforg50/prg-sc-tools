using System;

namespace ScTools.Core;

public static class BodyTempEvaluator
{
	public const float HypothermiaC = 35f;

	public const float HyperthermiaC = 39f;

	public static CenterAlertKind Evaluate(TelemetryActor actor)
	{
		if (actor?.BodyTemp == null || !actor.BodyTemp.HasValue)
		{
			return CenterAlertKind.None;
		}
		float temp = actor.BodyTemp.Current;
		if (float.IsNaN(temp) || float.IsInfinity(temp))
		{
			return CenterAlertKind.None;
		}
		if (temp >= HyperthermiaC)
		{
			return CenterAlertKind.Hyperthermia;
		}
		if (temp <= HypothermiaC)
		{
			return CenterAlertKind.Hypothermia;
		}
		return CenterAlertKind.None;
	}

	public static string FormatTemp(TelemetryActor actor)
	{
		if (actor == null || !actor.BodyTemp.HasValue)
		{
			return "--";
		}
		return actor.BodyTemp.Current.ToString("0.0") + "°C";
	}
}
