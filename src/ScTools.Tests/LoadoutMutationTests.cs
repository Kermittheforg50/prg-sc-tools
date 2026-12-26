using System;
using System.Linq;
using ScTools.Core;
using Xunit;

namespace ScTools.Tests;

public class LoadoutMutationTests
{
	private static LoadoutPlanDb Db()
	{
		LoadoutPlanDb db = Loadout.ReadPlanDb("/workspace/prg-sc-tools-local/data/loadout-planner.json");
		Assert.True(db.Ok, db.Error);
		return db;
	}

	[Theory]
	[InlineData("argo_mole")]
	[InlineData("rsi_perseus")]
	public void MutationPathsDoNotThrow(string key)
	{
		LoadoutPlanDb db = Db();
		LoadoutState state = Loadout.NewState(db, key);
		Assert.NotNull(state);

		foreach (LoadoutCategory column in Loadout.DisplayColumns(state))
		{
			if (column.SlotIndex >= 0)
			{
				Loadout.StepSlotPips(state, column.SlotIndex, -1);
				Loadout.StepSlotPips(state, column.SlotIndex, 1);
				Loadout.SetSlotPips(state, column.SlotIndex, 1);
				Loadout.CanStepSlot(state, column.SlotIndex, 1);
				Loadout.CanStepSlot(state, column.SlotIndex, -1);
				Loadout.ToggleSplitSlot(state, column.SlotIndex);
				Loadout.ToggleSplitSlot(state, column.SlotIndex);
			}
			else
			{
				Loadout.StepPips(state, column.Name, -1);
				Loadout.StepPips(state, column.Name, 1);
				Loadout.SetCategoryPips(state, column.Name, 1);
				Loadout.ToggleCategoryPower(state, column.Name);
				Loadout.ToggleCategoryPower(state, column.Name);
			}
			Loadout.DisplayColumns(state);
			Loadout.GetReadouts(state);
		}

		for (int i = 0; i < state.Slots.Count; i++)
		{
			LoadoutSlot slot = state.Slots[i];
			if (slot.Type == "Cooler" || slot.Type == "WeaponMining" || slot.Type == "PowerPlant")
			{
				Loadout.SetSlotEnabled(state, i, false);
				Loadout.SetSlotEnabled(state, i, true);
			}
			var swaps = Loadout.SwapList(db, slot);
			if (swaps.Count > 0)
			{
				Loadout.SetItem(state, i, swaps[0]);
				Loadout.SetItem(state, i, slot.Stock);
			}
		}

		Loadout.SetMode(state, "quantum");
		Loadout.DisplayColumns(state);
		Loadout.SetMode(state, "shields");
		Loadout.AutoAllocate(state);
		Loadout.ResetToStock(db, state);
		Loadout.DisplayColumns(state);
		Assert.NotNull(Loadout.Cooling(state));
	}
}
