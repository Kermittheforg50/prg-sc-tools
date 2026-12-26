using System;
using System.Drawing;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class OverlayStripForm : Form
{
	private const int WS_EX_TRANSPARENT = 32;

	private const int WS_EX_TOOLWINDOW = 128;

	private const int WS_EX_NOACTIVATE = 134217728;

	private const int WS_EX_TOPMOST = 8;

	private readonly UiTheme ui;

	private Loadout.StripData data;

	private string monitorSpec = "game";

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

	public OverlayStripForm(UiTheme ui)
	{
		this.ui = ui;
		FormBorderStyle = (FormBorderStyle)0;
		ShowInTaskbar = false;
		TopMost = true;
		DoubleBuffered = true;
		BackColor = UiTheme.Bg;
		Opacity = 0.92;
		Size = new Size(460, 34);
	}

	public void UpdateStrip(Loadout.StripData stripData, string monitor, bool visible)
	{
		data = stripData;
		monitorSpec = (string.IsNullOrEmpty(monitor) ? "game" : monitor);
		if (!visible || data == null)
		{
			if (IsHandleCreated)
			{
				NativeUtil.HideWindow(Handle);
			}
			else
			{
				Visible = false;
			}
			return;
		}
		Screen val = PickScreen(monitorSpec);
		int num = 480;
		int height = 34;
		int x = val.Bounds.Left + (val.Bounds.Width - num) / 2;
		int y = val.Bounds.Top + 6;
		if (!IsHandleCreated)
		{
			CreateHandle();
			NativeUtil.MakeClickThrough(Handle);
		}
		NativeUtil.ShowNoActivate(Handle, x, y, num, height);
		NativeUtil.KeepOnTop(Handle);
		Invalidate();
	}

	private static Screen PickScreen(string spec)
	{
		Screen[] allScreens = Screen.AllScreens;
		if (int.TryParse(spec, out var result) && result >= 0 && result < allScreens.Length)
		{
			return allScreens[result];
		}
		return Screen.PrimaryScreen ?? allScreens[0];
	}

	private static Color LevelColor(string lvl)
	{
		if (lvl == "red")
		{
			return UiTheme.Red;
		}
		if (lvl == "amber")
		{
			return UiTheme.Amber;
		}
		return UiTheme.Green;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Expected O, but got Unknown
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Expected O, but got Unknown
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Expected O, but got Unknown
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Expected O, but got Unknown
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Expected O, but got Unknown
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Expected O, but got Unknown
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Expected O, but got Unknown
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		graphics.Clear(UiTheme.Panel);
		Pen val = new Pen(UiTheme.Border, 1f);
		try
		{
			graphics.DrawRectangle(val, 0, 0, Width - 1, Height - 1);
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
		if (data == null)
		{
			return;
		}
		string text = data.Ship + ((data.Preset != "") ? (" [" + data.Preset + "]") : "");
		SolidBrush val2 = new SolidBrush(UiTheme.Text);
		try
		{
			SolidBrush val3 = new SolidBrush(UiTheme.Muted);
			try
			{
				graphics.DrawString(text, ui.Bold, (Brush)(object)val2, 10f, 8f);
				int num = 210;
				int num2 = 9;
				int num3 = 110;
				int num4 = 16;
				SolidBrush val4 = new SolidBrush(UiTheme.LogBg);
				try
				{
					graphics.FillRectangle((Brush)(object)val4, num, num2, num3, num4);
				}
				finally
				{
					((IDisposable)val4)?.Dispose();
				}
				double num5 = Loadout.StripBar(data.CoolPct);
				SolidBrush val5 = new SolidBrush(LevelColor(data.CoolLevel));
				try
				{
					graphics.FillRectangle((Brush)(object)val5, num, num2, (int)((double)num3 * num5), num4);
				}
				finally
				{
					((IDisposable)val5)?.Dispose();
				}
				Pen val6 = new Pen(UiTheme.Border, 1f);
				try
				{
					graphics.DrawRectangle(val6, num, num2, num3, num4);
				}
				finally
				{
					((IDisposable)val6)?.Dispose();
				}
				graphics.DrawString("COOL " + data.CoolText, ui.Small, (Brush)(object)val2, (float)(num + num3 + 6), 9f);
				SolidBrush val7 = new SolidBrush(LevelColor(data.LifeLevel));
				try
				{
					graphics.DrawString("LIFE " + data.LifeText, ui.Bold, (Brush)(object)val7, (float)(Width - 82), 8f);
				}
				finally
				{
					((IDisposable)val7)?.Dispose();
				}
			}
			finally
			{
				((IDisposable)val3)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)val2)?.Dispose();
		}
	}
}
