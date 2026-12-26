using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class CenterAlertForm : Form
{
	private const int WS_EX_TRANSPARENT = 32;

	private const int WS_EX_TOOLWINDOW = 128;

	private const int WS_EX_NOACTIVATE = 134217728;

	private const int WS_EX_TOPMOST = 8;

	private readonly Font fTitle;

	private readonly Font fTitleCompact;

	private readonly Font fSub;

	private CenterAlertKind kind;

	private int oxygenPct;

	private bool blink;

	private bool shown;

	private bool profanityFilter = true;

	protected override bool ShowWithoutActivation => true;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 0x80000A8;
			return createParams;
		}
	}

	public CenterAlertForm(UiTheme ui)
	{
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Expected O, but got Unknown
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Expected O, but got Unknown
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Expected O, but got Unknown
		FormBorderStyle = (FormBorderStyle)0;
		ShowInTaskbar = false;
		StartPosition = (FormStartPosition)0;
		TopMost = true;
		DoubleBuffered = true;
		BackColor = Color.FromArgb(17, 21, 27);
		Opacity = 0.94;
		Size = new Size(560, 124);
		fTitle = new Font(ui.Bold.FontFamily, 24f, (FontStyle)1);
		fTitleCompact = new Font(ui.Bold.FontFamily, 18f, (FontStyle)1);
		fSub = new Font(ui.Bold.FontFamily, 12f, (FontStyle)1);
	}

	private static Screen PickScreen(string spec)
	{
		Screen[] allScreens = Screen.AllScreens;
		if (allScreens == null || allScreens.Length == 0)
		{
			return Screen.PrimaryScreen;
		}
		if (int.TryParse(spec, out var result) && result >= 0 && result < allScreens.Length)
		{
			return allScreens[result];
		}
		return Screen.PrimaryScreen ?? allScreens[0];
	}

	public void Apply(CenterAlertState st, string monitor, bool blinkPhase, bool profanityFilterOn = true)
	{
		blink = blinkPhase;
		profanityFilter = profanityFilterOn;
		if (st == null || st.Kind == CenterAlertKind.None)
		{
			if (shown)
			{
				if (IsHandleCreated)
				{
					NativeUtil.HideWindow(Handle);
				}
				shown = false;
			}
			return;
		}
		kind = st.Kind;
		oxygenPct = st.OxygenPct;
		Screen val = PickScreen(monitor);
		(string Title, string Subtitle) tuple = CenterAlertText.Format(kind, oxygenPct, profanityFilter);
		string item = tuple.Title;
		string item2 = tuple.Subtitle;
		Font val2 = ((item.Length > 34) ? fTitleCompact : fTitle);
		int num = Math.Max(TextRenderer.MeasureText(item, val2).Width, TextRenderer.MeasureText(item2, fSub).Width);
		int num2 = Math.Max(460, val.Bounds.Width - 80);
		int min = ((kind == CenterAlertKind.HelmetOff || kind == CenterAlertKind.Hyperthermia || kind == CenterAlertKind.Hypothermia) ? 620 : 440);
		int num3 = Math.Clamp(num + 64, min, num2);
		int num4 = ((num + 64 > num2) ? 156 : 128);
		int x = val.Bounds.Left + (val.Bounds.Width - num3) / 2;
		int y = val.Bounds.Top + (val.Bounds.Height - num4) / 2;
		if (!IsHandleCreated)
		{
			CreateHandle();
			NativeUtil.MakeClickThrough(Handle);
		}
		NativeUtil.ShowNoActivate(Handle, x, y, num3, num4);
		NativeUtil.KeepOnTop(Handle);
		shown = true;
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Expected O, but got Unknown
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = (SmoothingMode)4;
		bool flag = kind == CenterAlertKind.HelmetOff;
		bool cold = kind == CenterAlertKind.Hypothermia;
		Color color = (flag ? Color.FromArgb(58, 10, 10) : (cold ? Color.FromArgb(12, 28, 48) : Color.FromArgb(42, 20, 8)));
		Color obj = (cold ? Color.FromArgb(140, 210, 255) : ((!flag) ? UiTheme.Amber : (blink ? Color.FromArgb(255, 59, 59) : Color.FromArgb(166, 34, 34))));
		graphics.Clear(color);
		Pen val = new Pen(obj, flag ? 5f : 3f);
		try
		{
			graphics.DrawRectangle(val, 2, 2, Width - 5, Height - 5);
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
		(string Title, string Subtitle) tuple = CenterAlertText.Format(kind, oxygenPct, profanityFilter);
		string item = tuple.Title;
		string item2 = tuple.Subtitle;
		Font val2 = ((item.Length > 34) ? fTitleCompact : fTitle);
		Rectangle rectangle = new Rectangle(16, 16, Width - 32, Height - 58);
		Rectangle rectangle2 = new Rectangle(16, Height - 40, Width - 32, 28);
		TextRenderer.DrawText((IDeviceContext)(object)graphics, item, val2, rectangle, flag ? Color.White : UiTheme.Amber, (TextFormatFlags)268435477);
		TextRenderer.DrawText((IDeviceContext)(object)graphics, item2, fSub, rectangle2, Color.FromArgb(232, 232, 234), (TextFormatFlags)268435461);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			Font obj = fTitle;
			if (obj != null)
			{
				obj.Dispose();
			}
			Font obj2 = fTitleCompact;
			if (obj2 != null)
			{
				obj2.Dispose();
			}
			Font obj3 = fSub;
			if (obj3 != null)
			{
				obj3.Dispose();
			}
		}
		base.Dispose(disposing);
	}
}
