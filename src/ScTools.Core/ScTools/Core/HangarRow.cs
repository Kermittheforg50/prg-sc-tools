using System.Collections.Generic;
using System.Text.Json;

namespace ScTools.Core;

public sealed class HangarRow
{
	public string Group = "";

	public string GroupLabel = "";

	public string Name = "";

	public string Title = "";

	public int Count;

	public JsonElement? Ship;

	public List<string> CustomNames = new List<string>();

	public int LtiYes;

	public int LtiKnown;

	public int Warbond;

	public Dictionary<string, HangarItem> Pledges = new Dictionary<string, HangarItem>();

	public List<HangarItem> Items = new List<HangarItem>();

	public List<string> ManualIds = new List<string>();

	public List<string> LoanerFrom = new List<string>();

	public List<string> IncludedFrom = new List<string>();

	public List<string> Notes = new List<string>();

	public List<string> PledgeDates = new List<string>();

	public int Cargo
	{
		get
		{
			if (!Ship.HasValue)
			{
				return 0;
			}
			return J.Int(Ship.Value, "cargo");
		}
	}
}
