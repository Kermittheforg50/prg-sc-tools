using System.Collections.Generic;
using System.Text.Json;

namespace ScTools.Core;

public sealed class ShipPriceDb
{
	public bool Ok;

	public string Error = "";

	public string Date = "";

	public string FetchedUtc = "";

	public string NewestUtc = "";

	public string Credit = "";

	public List<JsonElement> Ships = new List<JsonElement>();

	public Dictionary<string, JsonElement> ById = new Dictionary<string, JsonElement>();

	public Dictionary<string, JsonElement> ByKey = new Dictionary<string, JsonElement>();

	public Dictionary<string, List<JsonElement>> Buy = new Dictionary<string, List<JsonElement>>();

	public Dictionary<string, List<JsonElement>> Rent = new Dictionary<string, List<JsonElement>>();

	internal JsonDocument Doc;
}
