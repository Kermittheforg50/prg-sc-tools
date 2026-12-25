namespace ScTools.Core;

public static class TelemetryAtmoHelper
{
	public static bool ShouldShowAtmoInstruments(TelemetryVehicle v)
	{
		if (v == null)
		{
			return false;
		}
		if (v.HasAtmosphericDensity && !float.IsNaN(v.AtmosphericDensity) && v.AtmosphericDensity > 0.001f)
		{
			return true;
		}
		if (v.HasRadarAltitude && !float.IsNaN(v.RadarAltitude) && v.RadarAltitude > 0.01f && v.RadarAltitude < 50000f)
		{
			return true;
		}
		return false;
	}
}
