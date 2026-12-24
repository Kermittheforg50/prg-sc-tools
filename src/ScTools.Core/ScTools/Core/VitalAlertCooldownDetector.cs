using System;

namespace ScTools.Core;

public sealed class VitalAlertCooldownDetector
{
	public const double CooldownSeconds = 45.0;

	private DateTime lastFoodSound = DateTime.MinValue;

	private DateTime lastWaterSound = DateTime.MinValue;

	private bool wasLowFood;

	private bool wasLowWater;

	public void Reset()
	{
		lastFoodSound = DateTime.MinValue;
		lastWaterSound = DateTime.MinValue;
		wasLowFood = false;
		wasLowWater = false;
	}

	public (bool PlayFood, bool PlayWater) Update(bool lowFood, bool lowWater, DateTime now)
	{
		bool item = false;
		bool item2 = false;
		if (!lowFood)
		{
			wasLowFood = false;
			lastFoodSound = DateTime.MinValue;
		}
		else if (!wasLowFood || (now - lastFoodSound).TotalSeconds >= 45.0)
		{
			item = true;
			wasLowFood = true;
			lastFoodSound = now;
		}
		if (!lowWater)
		{
			wasLowWater = false;
			lastWaterSound = DateTime.MinValue;
		}
		else if (!wasLowWater || (now - lastWaterSound).TotalSeconds >= 45.0)
		{
			item2 = true;
			wasLowWater = true;
			lastWaterSound = now;
		}
		return (PlayFood: item, PlayWater: item2);
	}
}
