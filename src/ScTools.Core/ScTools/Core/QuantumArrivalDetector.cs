using System;

namespace ScTools.Core;

public sealed class QuantumArrivalDetector
{
	private bool armed;

	private bool firedThisJump;

	private float peakEta;

	public bool InCountdown { get; private set; }

	public float? EtaSeconds { get; private set; }

	public float PeakEtaSeconds => peakEta;

	public void Reset()
	{
		armed = false;
		firedThisJump = false;
		InCountdown = false;
		EtaSeconds = null;
		peakEta = 0f;
	}

	public bool Qualifies(int leadSeconds, int minJumpSeconds)
	{
		if (minJumpSeconds <= 0)
		{
			return true;
		}
		return peakEta >= (float)Math.Max(minJumpSeconds, leadSeconds);
	}

	public bool Update(TelemetryVehicle v, int leadSeconds)
	{
		return Update(v, leadSeconds, 0);
	}

	public bool Update(TelemetryVehicle v, int leadSeconds, int minJumpSeconds)
	{
		InCountdown = false;
		EtaSeconds = null;
		if (v == null)
		{
			armed = false;
			firedThisJump = false;
			peakEta = 0f;
			return false;
		}
		if (v.QuantumState != ScQuantumState.Traveling)
		{
			armed = false;
			firedThisJump = false;
			peakEta = 0f;
			return false;
		}
		if (!armed && !firedThisJump)
		{
			armed = true;
		}
		if (!v.QuantumEtaSeconds.HasValue)
		{
			return false;
		}
		float value = v.QuantumEtaSeconds.Value;
		if (float.IsNaN(value) || value < 0f)
		{
			return false;
		}
		if (value > peakEta)
		{
			peakEta = value;
		}
		EtaSeconds = value;
		bool flag = Qualifies(leadSeconds, minJumpSeconds);
		if (value <= (float)leadSeconds && flag)
		{
			InCountdown = true;
			if (armed && !firedThisJump)
			{
				firedThisJump = true;
				armed = false;
				return true;
			}
		}
		return false;
	}
}
