using System.Collections.Generic;

namespace ScTools.Core;

public static class MajorFaultEvaluator
{
	public static bool IsMajor(ScAnnunciatorState s)
	{
		if (s != ScAnnunciatorState.MajorFlashing)
		{
			return s == ScAnnunciatorState.MajorOn;
		}
		return true;
	}

	public static List<string> GetMajorFaults(TelemetryVehicle v)
	{
		List<string> list = new List<string>();
		TelemetryVehicleAnnunciators telemetryVehicleAnnunciators = v?.Annunciators;
		if (telemetryVehicleAnnunciators == null)
		{
			return list;
		}
		if (IsMajor(telemetryVehicleAnnunciators.Misl))
		{
			list.Add("MISL");
		}
		if (IsMajor(telemetryVehicleAnnunciators.Hit))
		{
			list.Add("HIT");
		}
		if (IsMajor(telemetryVehicleAnnunciators.Prox))
		{
			list.Add("PROX");
		}
		if (IsMajor(telemetryVehicleAnnunciators.Pwr))
		{
			list.Add("PWR");
		}
		if (IsMajor(telemetryVehicleAnnunciators.Shld))
		{
			list.Add("SHLD");
		}
		if (IsMajor(telemetryVehicleAnnunciators.Cool))
		{
			list.Add("COOL");
		}
		if (IsMajor(telemetryVehicleAnnunciators.Thr))
		{
			list.Add("THR");
		}
		if (IsMajor(telemetryVehicleAnnunciators.Wpn))
		{
			list.Add("WPN");
		}
		if (IsMajor(telemetryVehicleAnnunciators.Qdrv))
		{
			list.Add("QDRV");
		}
		if (IsMajor(telemetryVehicleAnnunciators.Radr))
		{
			list.Add("RADR");
		}
		return list;
	}
}
