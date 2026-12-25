using System.Collections.Generic;
using System.Linq;

namespace ScTools.Core;

public sealed class SavedHaulRun
{
	public string Id = "";

	public string Name = "";

	public string SavedUtc = "";

	public double Capital;

	public int Capacity;

	public List<SavedHaulLeg> Legs = new List<SavedHaulLeg>();

	public int DoneCount => Legs.Count((SavedHaulLeg l) => l.Done);

	public bool Complete
	{
		get
		{
			if (Legs.Count > 0)
			{
				return Legs.All((SavedHaulLeg l) => l.Done);
			}
			return false;
		}
	}

	public double PlannedProfit => Legs.Sum((SavedHaulLeg l) => l.Profit);

	public double AutoFees => Legs.Sum((SavedHaulLeg l) => l.AutoLoadCost.GetValueOrDefault() + l.AutoUnloadCost.GetValueOrDefault());

	public double ProfitSoFar => Legs.Where((SavedHaulLeg l) => l.Done).Sum((SavedHaulLeg l) => l.Profit) - AutoFees;

	public int NextLegIndex
	{
		get
		{
			for (int i = 0; i < Legs.Count; i++)
			{
				if (!Legs[i].Done)
				{
					return i;
				}
			}
			return -1;
		}
	}

	public string Summary()
	{
		int nextLegIndex = NextLegIndex;
		string text = DoneCount + "/" + Legs.Count + " legs done";
		string text2 = ((nextLegIndex >= 0) ? (", next: leg " + (nextLegIndex + 1) + " " + Legs[nextLegIndex].Commodity + " " + Legs[nextLegIndex].BuyAt + " -> " + Legs[nextLegIndex].SellAt) : ", finished");
		return ((Name != "") ? Name : "Saved run") + " — " + text + text2;
	}
}
