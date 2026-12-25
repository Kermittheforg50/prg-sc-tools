using System;
using System.Collections.Generic;

namespace ScTools.Core;

public sealed class PinItem
{
	public string Recipe = "";

	public Dictionary<string, double> Have = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

	public int TargetQ;

	public Dictionary<string, int> PartQ = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
}
