using System;

namespace ScTools.Core;

public sealed class TelemetryFrame
{
	public ulong Sequence;

	public long GameTimeUnixMs;

	public DateTime ReceivedUtc = DateTime.UtcNow;

	public ScGameState GameState;

	public bool MenuOpen;

	public string GameMode = "";

	public float? Fps;

	public TelemetryVehicle Vehicle;

	public TelemetryActor Actor;
}
