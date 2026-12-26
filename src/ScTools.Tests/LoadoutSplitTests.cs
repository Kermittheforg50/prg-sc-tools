using System.Linq;
using ScTools.Core;
using Xunit;

namespace ScTools.Tests;

public class LoadoutSplitTests
{
	private static LoadoutPlanDb Db()
	{
		LoadoutPlanDb db = Loadout.ReadPlanDb("/workspace/prg-sc-tools-local/data/loadout-planner.json");
		Assert.True(db.Ok, db.Error);
		return db;
	}

	[Fact]
	public void PerseusSplitsTwoCoolersAndOneOffReducesCooling()
	{
		LoadoutState state = Loadout.NewState(Db(), "rsi_perseus");
		Assert.NotNull(state);
		var columns = Loadout.DisplayColumns(state);
		var coolers = columns.Where(c => c.Cat == "Coolers").ToList();
		Assert.Equal(2, coolers.Count);
		Assert.Equal("Cooler 1", coolers[0].Name);
		Assert.Equal("Cooler 2", coolers[1].Name);
		Assert.All(coolers, c => Assert.True(c.SlotIndex >= 0));

		double before = Loadout.Cooling(state).Capacity;
		Assert.True(before > 0);
		Assert.True(Loadout.ToggleSplitSlot(state, coolers[1].SlotIndex));
		var afterCols = Loadout.DisplayColumns(state).Where(c => c.Cat == "Coolers").ToList();
		Assert.False(afterCols[0].PoweredOff);
		Assert.True(afterCols[1].PoweredOff);
		Assert.Equal(0, afterCols[1].Pips);
		double after = Loadout.Cooling(state).Capacity;
		Assert.True(after < before);
		Assert.True(after > 0);
	}

	[Fact]
	public void MoleSplitsThreeMiningHeadsAndTracksPipTotals()
	{
		LoadoutState state = Loadout.NewState(Db(), "argo_mole");
		Assert.NotNull(state);
		var mining = Loadout.DisplayColumns(state).Where(c => c.Cat == "Mining").ToList();
		Assert.Equal(3, mining.Count);
		Assert.Equal(new[] { "Mining 1", "Mining 2", "Mining 3" }, mining.Select(c => c.Name).ToArray());
		double all = mining.Sum(c => c.PoweredOff ? 0 : c.Pips);
		Assert.True(all > 0);

		Assert.True(Loadout.ToggleSplitSlot(state, mining[2].SlotIndex));
		var oneOff = Loadout.DisplayColumns(state).Where(c => c.Cat == "Mining").ToList();
		Assert.Equal(0, oneOff[2].Pips);
		Assert.True(oneOff[2].PoweredOff);
		double twoOn = oneOff.Where(c => !c.PoweredOff).Sum(c => c.Pips);

		Assert.True(Loadout.ToggleSplitSlot(state, mining[1].SlotIndex));
		var twoOff = Loadout.DisplayColumns(state).Where(c => c.Cat == "Mining").ToList();
		Assert.Equal(0, twoOff[1].Pips);
		Assert.Equal(0, twoOff[2].Pips);
		double oneOn = twoOff.Where(c => !c.PoweredOff).Sum(c => c.Pips);
		Assert.True(oneOn < twoOn);
		Assert.True(twoOn < all);
	}

	[Fact]
	public void SingleCoolerKeepsCategoryLabel()
	{
		LoadoutState state = Loadout.NewState(Db(), "argo_mole");
		var coolers = Loadout.DisplayColumns(state).Where(c => c.Cat == "Coolers" || c.Name == "Coolers").ToList();
		Assert.Single(coolers);
		Assert.Equal("Coolers", coolers[0].Name);
		Assert.Equal(-1, coolers[0].SlotIndex);
	}
}
