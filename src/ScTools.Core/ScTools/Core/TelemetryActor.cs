using System.Collections.Generic;

namespace ScTools.Core;

public sealed class TelemetryActor
{
	public TelemetryGauge Health;

	public TelemetryGauge Oxygen;

	public TelemetryGauge Hunger;

	public TelemetryGauge Thirst;

	public TelemetryGauge BodyTemp;

	public float HeartRate;

	public float Gravity;

	public float Pressure;

	public bool HasEnvironment;

	public float ExternalTemp;

	public float AmbientRadiation;

	public bool BreathableAtmosphere = true;

	public bool? DirectHelmetEquipped;

	public ScLocomotion Locomotion;

	public int CrewRole;

	public string SeatName = "";

	public long UecBalance;

	public bool HasUecBalance;

	public int OperatorMode;

	public string LocationName = "";

	public List<string> LocationHierarchy = new List<string>();

	public List<string> LocationIds = new List<string>();

	public bool HasLocation;

	public bool ArmisticeZone;

	public uint CrimeStat;

	public string PlayerName = "";
}
