using System.Collections.Generic;

namespace ScTools.Core;

public sealed class QualityRow
{
	public string Slot = "";

	public string Input = "";

	public int Value;

	public List<QualityEffect> Effects = new List<QualityEffect>();
}
