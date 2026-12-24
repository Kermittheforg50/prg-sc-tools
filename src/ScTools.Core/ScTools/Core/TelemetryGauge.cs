using System;

namespace ScTools.Core;

public struct TelemetryGauge
{
	public float Current;

	public float Max;

	public bool HasValue;

	public float Percent
	{
		get
		{
			if (!HasValue)
			{
				return 0f;
			}
			if (Max > 0.0001f)
			{
				return Math.Clamp(Current / Max * 100f, 0f, 100f);
			}
			if (Current >= 0f && Current <= 1.0001f)
			{
				return Math.Clamp(Current * 100f, 0f, 100f);
			}
			return Math.Clamp(Current, 0f, 100f);
		}
	}
}
