using System.Collections.Generic;

namespace ScTools.Core;

public sealed class ExportResult
{
	public bool Ok;

	public string Error = "";

	public string Format = "";

	public string Note = "";

	public List<HangarItem> Items = new List<HangarItem>();

	public int Skipped;
}
