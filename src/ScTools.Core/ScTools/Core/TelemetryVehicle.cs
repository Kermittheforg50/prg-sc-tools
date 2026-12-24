using System.Collections.Generic;

namespace ScTools.Core;

public sealed class TelemetryVehicle
{
	public string Name = "";

	public string ClassName = "";

	public string Manufacturer = "";

	public int VehicleType;

	public bool LightsEnabled;

	public float Speed;

	public float HydrogenFuel;

	public float? QuantumFuel;

	public float? Altitude;

	public float RadarAltitude;

	public float Heading;

	public bool BoostEngaged;

	public float BoostReserves;

	public bool IsLanded;

	public ScDeploymentState Gear;

	public ScDeploymentState Vtol;

	public bool Coupled = true;

	public bool CruiseControl;

	public float? ShieldLevel;

	public bool? ShieldGeneratorsOn;

	public float? Health;

	public ScMasterMode MasterMode;

	public bool MasterModeSpooled;

	public ScQuantumState QuantumState;

	public float QuantumSpoolRatio;

	public string QuantumDestination = "";

	public float? QuantumEtaSeconds;

	public float BoostOutput;

	public bool BoostCritical;

	public bool HasRadarAltitude;

	public float VerticalSpeed;

	public bool HasVerticalSpeed;

	public float AtmosphericDensity;

	public bool HasAtmosphericDensity;

	public bool HasDoorState;

	public ScDoorOpenState DoorOpenState;

	public ScDoorLockState DoorLockState;

	public TelemetryVehicleAnnunciators Annunciators;

	public TelemetryVehiclePower Power;

	public List<float> ShieldFaces = new List<float>();
}
