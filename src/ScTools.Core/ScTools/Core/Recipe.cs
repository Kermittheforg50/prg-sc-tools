using System.Collections.Generic;

namespace ScTools.Core;

public sealed class Recipe
{
	public string Id = "";

	public string Name = "";

	public string Type = "";

	public string Contract = "";

	public string Req = "";

	public string Note = "";

	public string Origin = "bundled";

	public bool IsWikelo;

	public bool IsDefault;

	public bool Once;

	public int Time;

	public int Rep;

	public int MoreMissions;

	public List<RecipeIng> Ing = new List<RecipeIng>();

	public List<string> Missions = new List<string>();
	/// <summary>Rep contract ids for each entry in Missions (same order). An entry can list several ids when the title is shared by contracts from different factions.</summary>
	public List<List<string>> MissionContractIds = new List<List<string>>();

	public List<string> Gives = new List<string>();

	public List<string> Bp = new List<string>();

	public string SearchText = "";
}
