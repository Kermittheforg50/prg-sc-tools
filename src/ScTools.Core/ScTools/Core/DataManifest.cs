using System.Collections.Generic;

namespace ScTools.Core;

public sealed class DataManifest
{
	public string Updated = "";

	public string GameVersion = "";

	public List<DataManifestEntry> Files = new List<DataManifestEntry>();
}
