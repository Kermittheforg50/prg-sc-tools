using System;
using System.Collections.Generic;
using System.Text.Json;

namespace ScTools.Core;

public sealed class LoadoutState
{
	public string Key = "";

	public string Name = "";

	public string Mode = "shields";

	public List<LoadoutSlot> Slots = new List<LoadoutSlot>();

	public double Fixed;

	public List<string> FixedNames = new List<string>();

	public double Pg;

	public double Cg;

	public JsonElement? Api;

	public HashSet<string> PoweredOff = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, Dictionary<int, double>> SavedPips = new Dictionary<string, Dictionary<int, double>>(StringComparer.OrdinalIgnoreCase);
}
