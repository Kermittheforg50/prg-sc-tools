using System;
using System.Globalization;

namespace ScTools.Core;

public static class TelemetryBar302
{
	public static readonly string[] AnnunciatorLabels = new string[10] { "PWR", "WPN", "THR", "SHLD", "COOL", "QDRV", "RADR", "PROX", "HIT", "MISL" };

	public static AtmoInstrumentReadout AtmoReadout(TelemetryVehicle v, bool enabled)
	{
		AtmoInstrumentReadout atmoInstrumentReadout = new AtmoInstrumentReadout();
		if (v == null || !enabled)
		{
			return atmoInstrumentReadout;
		}
		if (!TelemetryAtmoHelper.ShouldShowAtmoInstruments(v))
		{
			return atmoInstrumentReadout;
		}
		atmoInstrumentReadout.Visible = true;
		float num = ((v.HasRadarAltitude && !float.IsNaN(v.RadarAltitude)) ? Math.Max(0f, v.RadarAltitude) : 0f);
		atmoInstrumentReadout.RadarAltText = FormatRadarAltitude(num);
		atmoInstrumentReadout.RadarAltLow = num < 50f && !v.IsLanded;
		int num2 = (int)Math.Round((v.HasVerticalSpeed && !float.IsNaN(v.VerticalSpeed)) ? v.VerticalSpeed : 0f);
		atmoInstrumentReadout.VerticalSpeedText = FormatVerticalSpeed(num2);
		atmoInstrumentReadout.VerticalSpeedSeverity = ((num2 <= -25) ? 2 : ((num2 <= -10) ? 1 : 0));
		return atmoInstrumentReadout;
	}

	public static string FormatRadarAltitude(float meters)
	{
		if (float.IsNaN(meters) || float.IsInfinity(meters))
		{
			meters = 0f;
		}
		meters = Math.Max(0f, meters);
		if (!(meters >= 1000f))
		{
			return Math.Round(meters).ToString("0", CultureInfo.InvariantCulture) + "m";
		}
		return (meters / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + "km";
	}

	public static string FormatVerticalSpeed(float mps)
	{
		if (float.IsNaN(mps) || float.IsInfinity(mps))
		{
			mps = 0f;
		}
		int num = (int)Math.Round(mps);
		return ((num > 0) ? "+" : "") + num.ToString("0", CultureInfo.InvariantCulture) + "m/s";
	}

	public static bool InQuantumTravel(TelemetryVehicle v)
	{
		if (v != null)
		{
			return v.QuantumState == ScQuantumState.Traveling;
		}
		return false;
	}

	public static void SpeedSlot(TelemetryVehicle v, float? detectorEta, out string label, out string value, out bool quantum)
	{
		quantum = InQuantumTravel(v);
		if (!quantum)
		{
			label = "SPD";
			value = Math.Round(v?.Speed ?? 0f).ToString("0", CultureInfo.InvariantCulture) + " m/s";
		}
		else
		{
			label = "QT ETA";
			float? num = ((v.QuantumEtaSeconds.HasValue && v.QuantumEtaSeconds.Value > 0f) ? v.QuantumEtaSeconds : detectorEta);
			value = ((num.HasValue && num.Value > 0f) ? FormatEta(num.Value) : "--");
		}
	}

	public static string FormatEta(float seconds)
	{
		if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f)
		{
			seconds = 0f;
		}
		int num = (int)Math.Ceiling(seconds);
		if (num >= 3600)
		{
			return num / 3600 + ":" + (num % 3600 / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (num % 60).ToString("00", CultureInfo.InvariantCulture);
		}
		if (num >= 60)
		{
			return num / 60 + ":" + (num % 60).ToString("00", CultureInfo.InvariantCulture);
		}
		return num.ToString(CultureInfo.InvariantCulture) + "s";
	}

	public static bool IsTripped(ScAnnunciatorState s)
	{
		if (s != ScAnnunciatorState.MinorFlashing && s != ScAnnunciatorState.MinorOn && s != ScAnnunciatorState.MajorFlashing)
		{
			return s == ScAnnunciatorState.MajorOn;
		}
		return true;
	}

	public static bool IsMajorState(ScAnnunciatorState s)
	{
		if (s != ScAnnunciatorState.MajorFlashing)
		{
			return s == ScAnnunciatorState.MajorOn;
		}
		return true;
	}
}
