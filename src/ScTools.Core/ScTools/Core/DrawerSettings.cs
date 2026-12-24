namespace ScTools.Core;

public sealed class DrawerSettings
{
	public bool Enabled = true;

	public string Edge = "left";

	public string Monitor = "game";

	public string ShowWhen = "always";

	public string FontChoice = "app";

	public bool HideFromCapture = true;

	public int OffsetY = 160;

	public int PanelWidth = 400;

	public int PanelHeight = 680;

	public int FontSize = 16;

	public double Opacity = 0.92;

	public string ToggleKey = "Ctrl+Shift+D";

	public string NextKey = "Ctrl+Shift+N";

	public string HaulKey = "Ctrl+Shift+H";

	public string ClickKey = "Ctrl+Shift+I";

	public string InteractKey = "F";

	public string BackgroundColor = "#0A1317";

	public string AccentColor = "#38D0DE";

	public bool PinHideDone;

	public bool WishMissions = true;

	public bool WishNotes = true;

	public bool WikeloHideDone;
}
