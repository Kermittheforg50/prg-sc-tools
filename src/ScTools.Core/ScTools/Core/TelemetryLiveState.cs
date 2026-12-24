using System.Collections.Generic;

namespace ScTools.Core;

public sealed class TelemetryLiveState
{
	public bool Connected;

	public bool Demo;

	public TelemetryMode Mode;

	public TelemetryFrame Frame;

	public List<string> LocationHierarchy = new List<string>();

	public string VehicleName = "";

	public string VehicleClassName = "";

	public string VehicleManufacturer = "";

	public string LocationText
	{
		get
		{
			if (LocationHierarchy.Count != 0)
			{
				return LocationHierarchy[LocationHierarchy.Count - 1];
			}
			return "";
		}
	}

	public static TelemetryLiveState Offline()
	{
		return new TelemetryLiveState();
	}

	public static TelemetryLiveState From(TelemetryFrame f, bool connected, bool demo, TelemetryMode mode)
	{
		TelemetryLiveState telemetryLiveState = new TelemetryLiveState
		{
			Connected = (connected && f != null),
			Demo = demo,
			Mode = mode,
			Frame = f
		};
		if (f?.Actor != null)
		{
			telemetryLiveState.LocationHierarchy = ((f.Actor.LocationHierarchy != null && f.Actor.LocationHierarchy.Count > 0) ? new List<string>(f.Actor.LocationHierarchy) : (string.IsNullOrWhiteSpace(f.Actor.LocationName) ? new List<string>() : new List<string> { f.Actor.LocationName }));
		}
		if (f?.Vehicle != null)
		{
			telemetryLiveState.VehicleName = f.Vehicle.Name ?? "";
			telemetryLiveState.VehicleClassName = f.Vehicle.ClassName ?? "";
			telemetryLiveState.VehicleManufacturer = f.Vehicle.Manufacturer ?? "";
		}
		return telemetryLiveState;
	}
}
