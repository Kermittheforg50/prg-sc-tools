using System.Collections.Generic;
using System.Text.Json;

namespace ScTools.Core;

public sealed class LoadoutPlanDb
{
	public bool Ok;

	public string Error = "";

	public string Date = "";

	public string GameVersion = "";

	public string Credit = "";

	public List<JsonElement> Items = new List<JsonElement>();

	public Dictionary<string, JsonElement> Ships = new Dictionary<string, JsonElement>();

	public Dictionary<string, List<JsonElement>> Fit = new Dictionary<string, List<JsonElement>>();

	public Dictionary<string, JsonElement> ByUuid = new Dictionary<string, JsonElement>();

	internal JsonDocument Doc;

	public JsonElement? Item(int? index)
	{
		if (!index.HasValue)
		{
			return null;
		}
		int value = index.Value;
		if (value < 0 || value >= Items.Count)
		{
			return null;
		}
		return Items[value];
	}
}
