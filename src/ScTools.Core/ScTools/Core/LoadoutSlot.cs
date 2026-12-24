using System.Collections.Generic;
using System.Text.Json;

namespace ScTools.Core;

public sealed class LoadoutSlot
{
	public int N;

	public string Type = "";

	public int Size;

	public string Port = "";

	public JsonElement? Stock;

	public JsonElement? Item;

	public double Pips;

	public List<JsonElement?> Modules = new List<JsonElement?>();

	public List<JsonElement?> StockModules = new List<JsonElement?>();

	public Dictionary<string, int> Quality = new Dictionary<string, int>();

	public bool Enabled = true;
}
