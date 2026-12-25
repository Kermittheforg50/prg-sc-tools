using System;

namespace ScTools.Core;

public sealed class GameWatcher
{
	private readonly int graceSeconds;

	public bool IsRunning { get; private set; }

	public bool SawRunning { get; private set; }

	public DateTime? StoppedAtUtc { get; private set; }

	public GameWatcher(int graceSeconds = 15)
	{
		this.graceSeconds = graceSeconds;
	}

	public string Step(bool currentlyRunning, DateTime nowUtc)
	{
		if (currentlyRunning)
		{
			bool isRunning = IsRunning;
			IsRunning = true;
			SawRunning = true;
			StoppedAtUtc = null;
			if (isRunning)
			{
				return "";
			}
			return "started";
		}
		if (IsRunning)
		{
			IsRunning = false;
			StoppedAtUtc = nowUtc;
			return "";
		}
		if (SawRunning && StoppedAtUtc.HasValue && (nowUtc - StoppedAtUtc.Value).TotalSeconds >= (double)graceSeconds)
		{
			StoppedAtUtc = null;
			return "stopped";
		}
		return "";
	}
}
