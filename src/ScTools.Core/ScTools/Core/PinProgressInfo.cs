using System.Collections.Generic;

namespace ScTools.Core;

public sealed class PinProgressInfo
{
	public List<PinProgressItem> Items = new List<PinProgressItem>();

	public int DoneCount;

	public int Total;

	public bool Ready;
}
