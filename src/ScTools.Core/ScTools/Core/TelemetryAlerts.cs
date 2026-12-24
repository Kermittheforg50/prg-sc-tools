namespace ScTools.Core;

public sealed class TelemetryAlerts
{
	public bool NoAir;

	public bool HelmetOff;

	public bool HelmetOffInferred;

	public bool LowFood;

	public bool LowHydration;

	public bool LowOxygen;

	public bool LowHealth;

	public bool AnyActive
	{
		get
		{
			if (!NoAir && !HelmetOff && !LowFood && !LowHydration && !LowOxygen)
			{
				return LowHealth;
			}
			return true;
		}
	}
}
