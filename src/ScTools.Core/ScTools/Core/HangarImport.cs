using System.Collections.Generic;

namespace ScTools.Core;

public sealed class HangarImport
{
	public string Format = "";

	public string File = "";

	public string ImportedUtc = "";

	public List<HangarItem> Items = new List<HangarItem>();
}
