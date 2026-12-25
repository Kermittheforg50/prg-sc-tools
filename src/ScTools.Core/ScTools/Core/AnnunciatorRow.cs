using System.Collections.Generic;

namespace ScTools.Core;

public static class AnnunciatorRow
{
	public static List<AnnunciatorPill> Build(TelemetryVehicle v, bool faultsEnabled, bool inArmistice, bool armisticeEnabled)
	{
		List<AnnunciatorPill> list = new List<AnnunciatorPill>();
		TelemetryVehicleAnnunciators telemetryVehicleAnnunciators = v?.Annunciators;
		ScAnnunciatorState[] array = ((telemetryVehicleAnnunciators == null) ? new ScAnnunciatorState[TelemetryBar302.AnnunciatorLabels.Length] : new ScAnnunciatorState[10] { telemetryVehicleAnnunciators.Pwr, telemetryVehicleAnnunciators.Wpn, telemetryVehicleAnnunciators.Thr, telemetryVehicleAnnunciators.Shld, telemetryVehicleAnnunciators.Cool, telemetryVehicleAnnunciators.Qdrv, telemetryVehicleAnnunciators.Radr, telemetryVehicleAnnunciators.Prox, telemetryVehicleAnnunciators.Hit, telemetryVehicleAnnunciators.Misl });
		for (int i = 0; i < TelemetryBar302.AnnunciatorLabels.Length; i++)
		{
			bool flag = faultsEnabled && v != null && TelemetryBar302.IsTripped(array[i]);
			list.Add(new AnnunciatorPill
			{
				Label = TelemetryBar302.AnnunciatorLabels[i],
				Lit = flag,
				Major = (flag && TelemetryBar302.IsMajorState(array[i]))
			});
		}
		list.Add(new AnnunciatorPill
		{
			Label = "ARMISTICE",
			Lit = (armisticeEnabled && inArmistice),
			Armistice = true
		});
		return list;
	}
}
