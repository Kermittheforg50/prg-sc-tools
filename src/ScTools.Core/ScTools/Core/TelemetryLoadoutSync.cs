namespace ScTools.Core;

public static class TelemetryLoadoutSync
{
	public static bool SyncPowerToggles(LoadoutState state, TelemetryVehicle v)
	{
		if (state == null || v?.Power == null || !v.Power.HasPower)
		{
			return false;
		}
		TelemetryVehiclePower power = v.Power;
		bool changed = false;
		Apply("Engines", power.Engines);
		Apply("Weapons", power.Weapons);
		Apply("Coolers", power.Coolers);
		Apply("Life support", power.LifeSupport);
		Apply("Radar", power.Sensors);
		Apply("Shields", power.ShieldGenerators);
		return changed;
		void Apply(string cat, bool on)
		{
			if (!Loadout.IsCategoryModeDisabled(state, cat) && !Loadout.IsCategoryPoweredOff(state, cat) != on)
			{
				Loadout.SetCategoryPower(state, cat, on);
				changed = true;
			}
		}
	}
}
