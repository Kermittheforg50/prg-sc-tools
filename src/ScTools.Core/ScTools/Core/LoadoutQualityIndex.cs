using System.Collections.Generic;
using System.Text.Json;

namespace ScTools.Core;

public sealed class LoadoutQualityIndex
{
	public bool Ok;

	public string Error = "";

	public Dictionary<string, JsonElement> Recipes = new Dictionary<string, JsonElement>();

	public Dictionary<string, string> ByBp = new Dictionary<string, string>();

	internal JsonDocument Doc;
}
