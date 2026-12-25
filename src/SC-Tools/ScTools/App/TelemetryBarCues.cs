using System.Collections.Generic;
using ScTools.Core;

namespace ScTools.App;

public sealed class TelemetryBarCues
{
	public bool ShieldHitFlash;

	public bool QtCountdown;

	public float? QtEtaSeconds;

	public ExtremeTempKind Temp;

	public float TempC;

	public bool InArmistice;

	public string ArmisticeCue = "";

	public bool ShowAtmoInstruments = true;

	public bool ShowCruiseAndLights = true;

	public bool MajorFaultsEnabled = true;

	public bool ArmisticeEnabled = true;

	public string DockEdge = "top";

	public bool DoorsOpen;

	public bool DoorBreachFlash;

	public List<string> MajorFaults = new List<string>();

	public bool ShieldFaceAlertActive;

	public string ShieldFaceAlertLabel = "";

	public bool ShieldFaceAlertDown;

	public bool LowFoodAlert;

	public int FoodPct;

	public bool LowHydrationAlert;

	public int HydrationPct;
}
