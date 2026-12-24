using System.Collections.Generic;

namespace ScTools.Core;

public sealed class DrawerGeometry
{
	public DrawerRect Window;

	public DrawerRect Strip;

	public DrawerRect Panel;

	public List<DrawerRect> Tabs = new List<DrawerRect>();

	public int TabSize;

	public int FontSize;

	public string Edge = "left";

	public bool Open;
}
