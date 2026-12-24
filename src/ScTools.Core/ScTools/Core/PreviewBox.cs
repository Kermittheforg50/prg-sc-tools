using System.Collections.Generic;

namespace ScTools.Core;

public sealed class PreviewBox
{
	public string Id = "";

	public string Kind = "overlay";

	public string Name = "";

	public string Label = "";

	public string ColorHex = "";

	public string FontName = "";

	public string Note = "";

	public DrawerRect Rect;

	public DrawerRect Screen;

	public List<PreviewLine> Lines = new List<PreviewLine>();

	public double FontSize;

	public double Pad;

	public bool Overlap;

	public bool OnPreview;
}
