using System.Collections.Generic;
using System.Text.Json;

namespace ScTools.Core;

public sealed class StockLoadoutDb
{
	public bool Ok;

	public string Error = "";

	public string GameVersion = "";

	public Dictionary<string, JsonElement> Ships = new Dictionary<string, JsonElement>();

	internal JsonDocument Doc;
}
