using System.Collections.Generic;

namespace ScTools.Core;

public sealed class DrawerLayoutItem
{
	public DrawerRow Row;

	public int Y;

	public int H;

	public int TextX;

	public int TextW;

	public int TextH;

	public int RightX;

	public int RightW;

	public DrawerCheck Check;

	public List<DrawerLayoutButton> Buttons = new List<DrawerLayoutButton>();
}
