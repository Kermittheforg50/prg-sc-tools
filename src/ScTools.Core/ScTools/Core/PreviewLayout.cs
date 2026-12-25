using System.Collections.Generic;

namespace ScTools.Core;

public sealed class PreviewLayout
{
	public List<PreviewBox> Boxes = new List<PreviewBox>();

	public List<string> Overlaps = new List<string>();

	public List<string> Warnings = new List<string>();

	public DrawerRect PreviewScreen;
}
