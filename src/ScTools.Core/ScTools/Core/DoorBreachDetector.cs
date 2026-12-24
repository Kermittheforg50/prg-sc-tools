using System;

namespace ScTools.Core;

public sealed class DoorBreachDetector
{
	public const double FlashSeconds = 6.0;

	private ScDoorOpenState prevState;

	private DateTime flashUntil = DateTime.MinValue;

	public void Reset()
	{
		prevState = ScDoorOpenState.Unspecified;
		flashUntil = DateTime.MinValue;
	}

	public DoorBreachState Update(TelemetryVehicle v, bool alertWhileLanded, DateTime now)
	{
		DoorBreachState doorBreachState = new DoorBreachState();
		if (v == null || !v.HasDoorState)
		{
			prevState = ScDoorOpenState.Unspecified;
			return doorBreachState;
		}
		ScDoorOpenState doorOpenState = v.DoorOpenState;
		doorBreachState.DoorsOpen = doorOpenState == ScDoorOpenState.Opened;
		if (prevState == ScDoorOpenState.Closed && doorOpenState == ScDoorOpenState.Opened && (!v.IsLanded || alertWhileLanded))
		{
			doorBreachState.BreachJustTriggered = true;
			flashUntil = now.AddSeconds(6.0);
		}
		if (!doorBreachState.DoorsOpen)
		{
			flashUntil = DateTime.MinValue;
		}
		prevState = doorOpenState;
		doorBreachState.BreachFlashActive = doorBreachState.DoorsOpen && now < flashUntil;
		return doorBreachState;
	}
}
