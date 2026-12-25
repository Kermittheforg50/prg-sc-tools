using System.Collections.Generic;

namespace ScTools.Core;

public sealed class DrawerRow
{
	public string Text = "";

	public string Kind = "item";

	public string Color = "";

	public string Action = "";

	public string Right = "";

	public int Indent;

	public bool Checked;

	public bool Bold;

	public double Scale = 1.0;

	public List<DrawerButton> Buttons = new List<DrawerButton>();
}
