using System.Collections.Generic;
using System.Text.Json;

namespace ScTools.Core;

public sealed class ShipDb
{
	public bool Ok;

	public string Error = "";

	public string Date = "";

	public string GameVersion = "";

	public string Credit = "";

	public List<JsonElement> Ships = new List<JsonElement>();

	public Dictionary<string, JsonElement> ByCode = new Dictionary<string, JsonElement>();

	public Dictionary<string, JsonElement> ByKey = new Dictionary<string, JsonElement>();

	internal JsonDocument Doc;
}
