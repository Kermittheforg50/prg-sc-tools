using System;

namespace ScTools.Core;

public sealed class ShieldHitDetector
{
	private float? prev;

	private ScMasterMode prevMode;

	private bool? prevShieldPower;

	private bool havePrev;

	private DateTime lastChange = DateTime.MinValue;

	private DateTime lastAlert = DateTime.MinValue;

	public const double CooldownSeconds = 4.0;

	public const double SuppressAfterChangeSeconds = 1.5;

	public void Reset()
	{
		havePrev = false;
		prev = null;
		lastAlert = DateTime.MinValue;
		lastChange = DateTime.MinValue;
		prevShieldPower = null;
	}

	public bool Update(TelemetryVehicle v, double dropThreshold, DateTime now)
	{
		if (v == null || !v.ShieldLevel.HasValue)
		{
			prev = null;
			return false;
		}
		float num = Math.Clamp(v.ShieldLevel.Value, 0f, 1f);
		bool result = false;
		if (havePrev && v.MasterMode != prevMode)
		{
			lastChange = now;
		}
		prevMode = v.MasterMode;
		havePrev = true;
		if (v.ShieldGeneratorsOn.HasValue)
		{
			if (prevShieldPower.HasValue && prevShieldPower.Value != v.ShieldGeneratorsOn.Value)
			{
				lastChange = now;
			}
			prevShieldPower = v.ShieldGeneratorsOn;
		}
		if (prev.HasValue)
		{
			float num2 = prev.Value - num;
			bool flag = v.ShieldGeneratorsOn.HasValue && !v.ShieldGeneratorsOn.Value;
			bool flag2 = (now - lastChange).TotalSeconds < 1.5;
			bool flag3 = (now - lastAlert).TotalSeconds < 4.0;
			if ((double)num2 >= dropThreshold && !flag && !flag2 && !flag3)
			{
				result = true;
				lastAlert = now;
			}
		}
		prev = num;
		return result;
	}
}
