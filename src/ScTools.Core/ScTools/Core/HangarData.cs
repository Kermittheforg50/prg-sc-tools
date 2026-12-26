using System.Collections.Generic;

namespace ScTools.Core;

public sealed class HangarData
{
	public HangarImport Import;

	public Dictionary<string, List<HangarManual>> Manual = new Dictionary<string, List<HangarManual>>
	{
		{
			"ingame",
			new List<HangarManual>()
		},
		{
			"wikelo",
			new List<HangarManual>()
		},
		{
			"exec",
			new List<HangarManual>()
		},
		{
			"pledged",
			new List<HangarManual>()
		}
	};

	public bool ShowCost;
}
