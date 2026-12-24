namespace ScTools.Core;

public static class ExtremeTempEvaluator
{
	public static ExtremeTempKind Evaluate(TelemetryActor a, int coldC, int heatC)
	{
		if (a == null || !a.HasEnvironment)
		{
			return ExtremeTempKind.None;
		}
		float externalTemp = a.ExternalTemp;
		if (float.IsNaN(externalTemp))
		{
			return ExtremeTempKind.None;
		}
		if (externalTemp <= (float)coldC)
		{
			return ExtremeTempKind.Cold;
		}
		if (externalTemp >= (float)heatC)
		{
			return ExtremeTempKind.Heat;
		}
		return ExtremeTempKind.None;
	}
}
