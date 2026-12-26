using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class TelemetryBarForm : Form
{
	private const int WS_EX_TRANSPARENT = 32;

	private const int WS_EX_TOOLWINDOW = 128;

	private const int WS_EX_LAYERED = 524288;

	private const int WS_EX_NOACTIVATE = 134217728;

	private const int WS_EX_TOPMOST = 8;

	private const int GWL_EXSTYLE = -20;

	private const uint LWA_ALPHA = 2u;

	private readonly UiTheme ui;

	private Font fBadge;

	private Font fVal;

	private Font fLbl;

	private int barScalePct = 100;

	private TelemetryMode mode;

	private TelemetryConnectionState connState;

	private string statusText = "Waiting for SC 5.0...";

	private TelemetryFrame frame;

	private TelemetryAlerts alerts = new TelemetryAlerts();

	private SessionProfitSnapshot profit = new SessionProfitSnapshot();

	private bool isDemo;

	private TelemetryBarCues cues = new TelemetryBarCues();

	private bool clickThrough = true;

	private bool blinkPhase;

	private bool lastTwoRows;

	private string dockEdge = "top";

	private float BarScale => (float)barScalePct / 100f;

	protected override bool ShowWithoutActivation => true;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 0x8080088;
			if (clickThrough)
			{
				createParams.ExStyle |= 0x20;
			}
			return createParams;
		}
	}

	private int AnnunciatorRowHeight => Math.Max(20, (int)Math.Round(26f * BarScale));

	[DllImport("user32.dll")]
	private static extern int GetWindowLong(nint hWnd, int nIndex);

	[DllImport("user32.dll")]
	private static extern int SetWindowLong(nint hWnd, int nIndex, int dwNewLong);

	[DllImport("user32.dll")]
	private static extern bool SetLayeredWindowAttributes(nint hWnd, uint colorKey, byte alpha, uint flags);

	private int Bs(int px)
	{
		return Math.Max(1, (int)Math.Round((float)px * BarScale));
	}

	public TelemetryBarForm(UiTheme ui)
	{
		this.ui = ui;
		FormBorderStyle = (FormBorderStyle)0;
		ShowInTaskbar = false;
		StartPosition = (FormStartPosition)0;
		TopMost = true;
		DoubleBuffered = true;
		BackColor = UiTheme.Bg;
		Opacity = 0.92;
		Size = new Size(980, 36);
		RebuildBarFonts(100);
	}

	private void RebuildBarFonts(int scalePct)
	{
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Expected O, but got Unknown
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Expected O, but got Unknown
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Expected O, but got Unknown
		int num = Math.Clamp(scalePct, 80, 200);
		if (fBadge == null || num != barScalePct)
		{
			barScalePct = num;
			float barScale = BarScale;
			Font obj = fBadge;
			Font val = fVal;
			Font val2 = fLbl;
			fBadge = new Font(ui.Bold.FontFamily, 8.2f * barScale, (FontStyle)1);
			fVal = new Font(ui.Bold.FontFamily, 9f * barScale, (FontStyle)1);
			fLbl = new Font(ui.Small.FontFamily, 8f * barScale, (FontStyle)0);
			if (obj != null)
			{
				obj.Dispose();
			}
			if (val != null)
			{
				val.Dispose();
			}
			if (val2 != null)
			{
				val2.Dispose();
			}
		}
	}

	public void ApplyWindowStyle(TelemetrySettings s, bool visible)
	{
		if (s == null)
		{
			return;
		}
		RebuildBarFonts(s.BarScale);
		clickThrough = s.ClickThrough;
		dockEdge = s.DockEdge ?? "top";
		double num = Math.Clamp(s.Opacity, 0.35, 1.0);
		if (Math.Abs(Opacity - num) > 0.005)
		{
			Opacity = num;
		}
		if (!visible)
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
		Screen val = PickScreen(s.Monitor);
		int val2 = Math.Max(760, (int)Math.Round(1040f * BarScale));
		int num2 = Math.Min(val.Bounds.Width - 24, val2);
		int num3 = Math.Max(28, (int)Math.Round(36f * BarScale));
		bool flag = mode == TelemetryMode.Cockpit && frame?.Vehicle != null;
		int num4 = (flag ? (num3 + AnnunciatorRowHeight) : num3);
		lastTwoRows = flag;
		int x = val.Bounds.Left + (val.Bounds.Width - num2) / 2;
		int y = (string.Equals(s.DockEdge, "bottom", StringComparison.OrdinalIgnoreCase) ? (val.Bounds.Bottom - num4 - 6) : (val.Bounds.Top + 6));
		if (!IsHandleCreated)
		{
			CreateHandle();
		}
		ApplyClickThroughStyle(clickThrough, num);
		NativeUtil.ShowNoActivate(Handle, x, y, num2, num4);
		NativeUtil.KeepOnTop(Handle);
		Invalidate();
	}

	private void ApplyClickThroughStyle(bool on, double op)
	{
		if (!NativeUtil.IsWindows() || !IsHandleCreated)
		{
			return;
		}
		try
		{
			int windowLong = GetWindowLong(Handle, -20);
			windowLong |= 0x8080088;
			windowLong = ((!on) ? (windowLong & -33) : (windowLong | 0x20));
			SetWindowLong(Handle, -20, windowLong);
			byte alpha = (byte)Math.Clamp((int)Math.Round(op * 255.0), 30, 255);
			SetLayeredWindowAttributes(Handle, 0u, alpha, 2u);
		}
		catch
		{
		}
	}

	public void UpdateData(TelemetryMode m, TelemetryConnectionState cs, string status, TelemetryFrame f, TelemetryAlerts al, SessionProfitSnapshot pr, bool demo, bool blink, TelemetryBarCues c = null)
	{
		cues = c ?? new TelemetryBarCues();
		bool flag = lastTwoRows;
		mode = m;
		connState = cs;
		statusText = status ?? "";
		frame = f;
		alerts = al ?? new TelemetryAlerts();
		profit = pr ?? new SessionProfitSnapshot();
		isDemo = demo;
		blinkPhase = blink;
		bool flag2 = mode == TelemetryMode.Cockpit && frame?.Vehicle != null;
		if (flag2 != flag && IsHandleCreated && Visible)
		{
			int num = AnnunciatorRowHeight * (flag2 ? 1 : (-1));
			int y = (string.Equals(dockEdge, "bottom", StringComparison.OrdinalIgnoreCase) ? (Top - num) : Top);
			NativeUtil.ShowNoActivate(Handle, Left, y, Width, Height + num);
			lastTwoRows = flag2;
		}
		if (Visible)
		{
			Invalidate();
		}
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

	protected override void OnPaint(PaintEventArgs e)
	{
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Expected O, but got Unknown
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Expected O, but got Unknown
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Expected O, but got Unknown
		//IL_0346: Unknown result type (might be due to invalid IL or missing references)
		//IL_034d: Expected O, but got Unknown
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = (SmoothingMode)4;
		graphics.TextRenderingHint = (TextRenderingHint)5;
		Color color = Color.FromArgb(17, 21, 27);
		Color obj = ((!cues.DoorBreachFlash) ? (cues.ShieldHitFlash ? UiTheme.Red : ((!alerts.NoAir && !alerts.HelmetOff) ? UiTheme.Border : (blinkPhase ? UiTheme.Red : Color.FromArgb(158, 43, 43)))) : (blinkPhase ? UiTheme.Red : UiTheme.Amber));
		graphics.Clear(color);
		Pen val = new Pen(obj, (alerts.NoAir || alerts.HelmetOff || cues.DoorBreachFlash) ? 2f : 1f);
		try
		{
			graphics.DrawRectangle(val, 0, 0, Width - 1, Height - 1);
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
		SolidBrush val2 = new SolidBrush(isDemo ? UiTheme.Amber : ((connState == TelemetryConnectionState.Connected) ? UiTheme.Accent : UiTheme.Gray));
		try
		{
			graphics.FillRectangle((Brush)(object)val2, 1, 1, Width - 2, 2);
		}
		finally
		{
			((IDisposable)val2)?.Dispose();
		}
		int num = Bs(10);
		int num2 = ((mode == TelemetryMode.Cockpit && frame?.Vehicle != null) ? (Height - AnnunciatorRowHeight) : Height) / 2;
		Color color2 = (isDemo ? UiTheme.Amber : ((connState == TelemetryConnectionState.Connected) ? UiTheme.Green : ((connState == TelemetryConnectionState.AuthError || connState == TelemetryConnectionState.Error) ? UiTheme.Red : UiTheme.Gray)));
		int num3 = Bs(8);
		SolidBrush val3 = new SolidBrush(color2);
		try
		{
			graphics.FillEllipse((Brush)(object)val3, num, num2 - num3 / 2, num3, num3);
		}
		finally
		{
			((IDisposable)val3)?.Dispose();
		}
		num += num3 + Bs(5);
		string text = (isDemo ? "DEMO" : ((connState == TelemetryConnectionState.Connected) ? "LIVE" : ((connState == TelemetryConnectionState.AuthError) ? "AUTH" : "WAIT")));
		num = DrawPill(graphics, num, num2, text, UiTheme.PanelHi, color2);
		string text2 = (profit.HasBaseline ? SessionProfitTracker.FormatSignedAuec(profit.NetDelta) : "+0 aUEC");
		string text3 = ((profit.HasBaseline && profit.Elapsed.TotalSeconds >= 10.0) ? (" (" + SessionProfitTracker.FormatRate(profit.AuecPerHour) + ")") : "");
		Color color3 = ((profit.NetDelta > 0) ? UiTheme.Green : ((profit.NetDelta < 0) ? UiTheme.Red : UiTheme.Muted));
		int num4 = TextRenderer.MeasureText("SESSION " + text2 + text3, fVal).Width + 14;
		int num5 = Width - num4 - 12;
		Pen val4 = new Pen(UiTheme.Border, 1f);
		try
		{
			graphics.DrawLine(val4, num5 - 6, 7, num5 - 6, Height - 7);
		}
		finally
		{
			((IDisposable)val4)?.Dispose();
		}
		DrawText(graphics, "SESSION", num5 + 2, num2, fLbl, UiTheme.Muted);
		int width = TextRenderer.MeasureText("SESSION ", fLbl).Width;
		DrawText(graphics, text2 + text3, num5 + width, num2, fVal, color3);
		if (mode == TelemetryMode.Cockpit && frame?.Vehicle != null)
		{
			DrawCockpit(graphics, num, num2, num5 - 12, frame.Vehicle);
			return;
		}
		if (mode == TelemetryMode.OnFoot && frame?.Actor != null)
		{
			DrawOnFoot(graphics, num, num2, num5 - 12, frame.Actor);
			return;
		}
		string text4 = ((mode == TelemetryMode.Menu) ? "SC 5.0 — In Menu / Loading" : (string.IsNullOrWhiteSpace(statusText) ? "Waiting for Star Citizen 5.0 telemetry (127.0.0.1:2942)" : statusText));
		DrawTextClipped(graphics, text4, num + 4, num2, num5 - num - 14, fLbl, (connState == TelemetryConnectionState.AuthError) ? UiTheme.Red : UiTheme.Muted);
	}

	private void DrawCockpit(Graphics g, int x, int cy, int maxX, TelemetryVehicle v)
	{
		x = DrawPill(g, x, cy, "COCKPIT", Color.FromArgb(27, 42, 58), Color.FromArgb(108, 194, 255));
		x = DrawCues(g, x, cy, maxX, cockpit: true);
		if (!string.IsNullOrWhiteSpace(v.Name) && x < maxX - 80)
		{
			string text = ((v.Name.Length > 20) ? (v.Name.Substring(0, 19) + "…") : v.Name);
			x = DrawText(g, text, x + 2, cy, fVal, UiTheme.Text) + 10;
		}
		TelemetryBar302.SpeedSlot(v, cues?.QtEtaSeconds, out var label, out var value, out var quantum);
		x = DrawMetric(g, x, cy, maxX, label, value, quantum ? Color.FromArgb(108, 194, 255) : UiTheme.Text);
		AtmoInstrumentReadout atmoInstrumentReadout = TelemetryBar302.AtmoReadout(v, cues == null || cues.ShowAtmoInstruments);
		if (atmoInstrumentReadout.Visible)
		{
			Color valColor = (atmoInstrumentReadout.RadarAltLow ? UiTheme.Amber : UiTheme.Text);
			x = DrawMetric(g, x, cy, maxX, "RALT", atmoInstrumentReadout.RadarAltText, valColor);
			Color valColor2 = ((atmoInstrumentReadout.VerticalSpeedSeverity == 2) ? UiTheme.Red : ((atmoInstrumentReadout.VerticalSpeedSeverity == 1) ? UiTheme.Amber : UiTheme.Text));
			x = DrawMetric(g, x, cy, maxX, "VS", atmoInstrumentReadout.VerticalSpeedText, valColor2);
		}
		if (v.ShieldLevel.HasValue)
		{
			int num = (int)Math.Round(Math.Clamp(v.ShieldLevel.Value * 100f, 0f, 100f));
			Color valColor3 = ((num <= 25) ? UiTheme.Red : ((num <= 55) ? UiTheme.Amber : Color.FromArgb(108, 194, 255)));
			x = DrawMetric(g, x, cy, maxX, "SHD", num + "%", valColor3);
		}
		if (v.Health.HasValue)
		{
			int num2 = (int)Math.Round(Math.Clamp(v.Health.Value * 100f, 0f, 100f));
			Color valColor4 = ((num2 <= 30) ? UiTheme.Red : ((num2 <= 60) ? UiTheme.Amber : UiTheme.Green));
			x = DrawMetric(g, x, cy, maxX, "HULL", num2 + "%", valColor4);
		}
		if (cues.ShowCruiseAndLights)
		{
			if (v.CruiseControl && x < maxX - 44)
			{
				x = DrawPill(g, x, cy, "CRU", UiTheme.PanelHi, Color.FromArgb(108, 194, 255));
			}
			if (v.LightsEnabled && x < maxX - 44)
			{
				x = DrawPill(g, x, cy, "LGT", UiTheme.PanelHi, UiTheme.Amber);
			}
		}
		if (v.Gear == ScDeploymentState.Deployed && x < maxX - 48)
		{
			x = DrawPill(g, x, cy, "GEAR", UiTheme.PanelHi, UiTheme.Green);
		}
		if (v.Vtol == ScDeploymentState.Deployed && x < maxX - 48)
		{
			x = DrawPill(g, x, cy, "VTOL", UiTheme.PanelHi, UiTheme.Amber);
		}
		int num3 = (int)Math.Round(Math.Clamp(v.HydrogenFuel * 100f, 0f, 100f));
		x = DrawMetric(g, x, cy, maxX, "H2", num3 + "%", (num3 <= 20) ? UiTheme.Amber : UiTheme.Text);
		if (v.QuantumFuel.HasValue)
		{
			int num4 = (int)Math.Round(Math.Clamp(v.QuantumFuel.Value * 100f, 0f, 100f));
			x = DrawMetric(g, x, cy, maxX, "QT", num4 + "%", (num4 <= 20) ? UiTheme.Amber : UiTheme.Text);
		}
		if (showAnnRowFor(v))
		{
			DrawAnnunciatorRow(g, Height - AnnunciatorRowHeight);
		}
	}

	private bool showAnnRowFor(TelemetryVehicle v)
	{
		return v != null;
	}

	private void DrawAnnunciatorRow(Graphics g, int top)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Expected O, but got Unknown
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Expected O, but got Unknown
		//IL_024b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0252: Expected O, but got Unknown
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Expected O, but got Unknown
		TelemetryVehicle v = frame?.Vehicle;
		SolidBrush val = new SolidBrush(Color.FromArgb(12, 15, 20));
		try
		{
			g.FillRectangle((Brush)(object)val, 1, top, Width - 2, Height - top - 1);
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
		Pen val2 = new Pen(UiTheme.Border, 1f);
		try
		{
			g.DrawLine(val2, 1, top, Width - 2, top);
		}
		finally
		{
			((IDisposable)val2)?.Dispose();
		}
		bool inArmistice = cues != null && (cues.InArmistice || cues.ArmisticeCue == "ARMISTICE");
		List<AnnunciatorPill> list = AnnunciatorRow.Build(v, cues == null || cues.MajorFaultsEnabled, inArmistice, cues == null || cues.ArmisticeEnabled);
		int num = top + (Height - top) / 2;
		int num2 = Bs(10);
		int num3 = Width - Bs(8);
		if (v != null && v.MasterMode != 0)
		{
			string modeLabel = TelemetryOperatorModeFormatter.FormatMasterAndSubMode(v.MasterMode, (frame?.Actor?.OperatorMode).GetValueOrDefault());
			Color modeFg = ((v.MasterMode == ScMasterMode.Navigation) ? Color.FromArgb(108, 194, 255) : UiTheme.Accent);
			num2 = DrawPill(g, num2, num, modeLabel, UiTheme.PanelHi, modeFg);
		}
		if (cues != null && cues.DoorBreachFlash)
		{
			num2 = DrawPill(g, num2, num, "EXTERIOR DOOR OPENED!", blinkPhase ? UiTheme.Red : UiTheme.Amber, Color.White);
		}
		else if (cues != null && cues.DoorsOpen)
		{
			num2 = DrawPill(g, num2, num, "DOORS OPEN", Color.FromArgb(74, 51, 12), UiTheme.Amber);
		}
		if (cues != null && cues.ShieldFaceAlertActive && !string.IsNullOrEmpty(cues.ShieldFaceAlertLabel))
		{
			Color fill = (cues.ShieldFaceAlertDown ? Color.FromArgb(90, 26, 26) : Color.FromArgb(68, 46, 12));
			Color fg = (cues.ShieldFaceAlertDown ? Color.FromArgb(255, 138, 138) : UiTheme.Amber);
			num2 = DrawPill(g, num2, num, cues.ShieldFaceAlertLabel, fill, fg);
		}
		foreach (AnnunciatorPill item in list)
		{
			Color color;
			Color color2;
			Color color3;
			if (!item.Lit)
			{
				color = Color.FromArgb(20, 24, 30);
				color2 = Color.FromArgb(74, 82, 92);
				color3 = Color.FromArgb(36, 42, 50);
			}
			else if (item.Armistice)
			{
				color = Color.FromArgb(20, 58, 36);
				color2 = UiTheme.Green;
				color3 = UiTheme.Green;
			}
			else if (item.Major)
			{
				color = (blinkPhase ? Color.FromArgb(138, 30, 30) : Color.FromArgb(90, 24, 24));
				color2 = Color.White;
				color3 = UiTheme.Red;
			}
			else
			{
				color = Color.FromArgb(74, 51, 12);
				color2 = UiTheme.Amber;
				color3 = UiTheme.Amber;
			}
			Size size = TextRenderer.MeasureText(item.Label, fBadge);
			int num4 = size.Width + Bs(12);
			int num5 = Math.Min(Height - top - Bs(6), Math.Max(size.Height + Bs(2), Bs(18)));
			if (num2 + num4 > num3)
			{
				break;
			}
			Rectangle rectangle = new Rectangle(num2, num - num5 / 2, num4, num5);
			SolidBrush val3 = new SolidBrush(color);
			try
			{
				g.FillRectangle((Brush)(object)val3, rectangle);
			}
			finally
			{
				((IDisposable)val3)?.Dispose();
			}
			Pen val4 = new Pen(color3, 1f);
			try
			{
				g.DrawRectangle(val4, rectangle);
			}
			finally
			{
				((IDisposable)val4)?.Dispose();
			}
			TextRenderer.DrawText((IDeviceContext)(object)g, item.Label, fBadge, rectangle, color2, (TextFormatFlags)268435461);
			num2 += num4 + Bs(6);
		}
	}

	private void DrawOnFoot(Graphics g, int x, int cy, int maxX, TelemetryActor a)
	{
		string text = ((a.Locomotion == ScLocomotion.Eva) ? "EVA" : "ON-FOOT");
		x = DrawPill(g, x, cy, text, Color.FromArgb(28, 43, 34), UiTheme.Green);
		x = DrawCues(g, x, cy, maxX, cockpit: false);
		if (alerts.NoAir && x < maxX - 64)
		{
			x = DrawPill(g, x, cy, "NO AIR", blinkPhase ? UiTheme.Red : Color.FromArgb(166, 34, 34), Color.White);
		}
		if (alerts.HelmetOff && x < maxX - 88)
		{
			x = DrawPill(g, x, cy, "HELMET OFF", blinkPhase ? UiTheme.Red : Color.FromArgb(166, 34, 34), Color.White);
		}
		if (alerts.LowFood && x < maxX - 96)
		{
			x = DrawPill(g, x, cy, "LOW FOOD " + (a.Hunger.HasValue ? ((int)Math.Round(a.Hunger.Percent)) : 0) + "%", Color.FromArgb(74, 51, 12), UiTheme.Amber);
		}
		if (alerts.LowHydration && x < maxX - 102)
		{
			x = DrawPill(g, x, cy, "LOW WATER " + (a.Thirst.HasValue ? ((int)Math.Round(a.Thirst.Percent)) : 0) + "%", Color.FromArgb(20, 48, 74), Color.FromArgb(124, 212, 255));
		}
		if (a.Health.HasValue)
		{
			int num = (int)Math.Round(a.Health.Percent);
			x = DrawMetric(g, x, cy, maxX, "HP", num + "%", (num <= 35) ? UiTheme.Red : UiTheme.Green);
		}
		if (a.Oxygen.HasValue)
		{
			int num2 = (int)Math.Round(a.Oxygen.Percent);
			Color valColor = ((alerts.NoAir && num2 < 95) ? UiTheme.Red : ((num2 < 95) ? UiTheme.Amber : Color.FromArgb(108, 194, 255)));
			x = DrawMetric(g, x, cy, maxX, "O2", num2 + "%", valColor);
		}
		if (a.Hunger.HasValue)
		{
			x = DrawMetric(g, x, cy, maxX, "FOOD", (int)Math.Round(a.Hunger.Percent) + "%", alerts.LowFood ? UiTheme.Amber : UiTheme.Text);
		}
		if (a.Thirst.HasValue)
		{
			x = DrawMetric(g, x, cy, maxX, "H2O", (int)Math.Round(a.Thirst.Percent) + "%", alerts.LowHydration ? UiTheme.Amber : UiTheme.Text);
		}
		if (a.HasEnvironment && x < maxX - 65)
		{
			string val = (a.BreathableAtmosphere ? "AIR OK" : "VAC");
			Color valColor2 = (a.BreathableAtmosphere ? UiTheme.Green : UiTheme.Red);
			x = DrawMetric(g, x, cy, maxX, "ATM", val, valColor2);
		}
		if (a.HasEnvironment && !float.IsNaN(a.ExternalTemp) && x < maxX - 78)
		{
			string atmo = Math.Round(a.ExternalTemp).ToString("0", CultureInfo.InvariantCulture) + "°C";
			Color atmoCol = (a.ExternalTemp <= -60f) ? Color.FromArgb(140, 210, 255) : ((a.ExternalTemp >= 100f) ? UiTheme.Amber : UiTheme.Text);
			x = DrawPill(g, x, cy, "ATMO " + atmo, UiTheme.PanelHi, atmoCol);
		}
		if (a.BodyTemp.HasValue && x < maxX - 88)
		{
			CenterAlertKind body = BodyTempEvaluator.Evaluate(a);
			Color bodyCol = (body == CenterAlertKind.Hyperthermia) ? UiTheme.Amber : ((body == CenterAlertKind.Hypothermia) ? Color.FromArgb(140, 210, 255) : UiTheme.Text);
			Color bodyFill = (body == CenterAlertKind.None) ? UiTheme.PanelHi : ((body == CenterAlertKind.Hyperthermia) ? Color.FromArgb(74, 34, 12) : Color.FromArgb(20, 46, 74));
			x = DrawPill(g, x, cy, "BODY " + BodyTempEvaluator.FormatTemp(a), bodyFill, bodyCol);
		}
		if (!string.IsNullOrWhiteSpace(a.LocationName) && x < maxX - 80)
		{
			string text2 = ((a.LocationName.Length > 22) ? (a.LocationName.Substring(0, 21) + "…") : a.LocationName);
			DrawTextClipped(g, text2, x + 4, cy, maxX - x - 4, fLbl, UiTheme.Muted);
		}
	}

	private int DrawCues(Graphics g, int x, int cy, int maxX, bool cockpit)
	{
		if (cues == null)
		{
			return x;
		}
		if (cockpit && cues.ShieldHitFlash && x < maxX - 96)
		{
			x = DrawPill(g, x, cy, "SHIELDS HIT", blinkPhase ? UiTheme.Red : Color.FromArgb(166, 34, 34), Color.White);
		}
		if (cockpit && cues.LowFoodAlert && x < maxX - 96)
		{
			x = DrawPill(g, x, cy, "LOW FOOD " + cues.FoodPct + "%", Color.FromArgb(74, 51, 12), UiTheme.Amber);
		}
		if (cockpit && cues.LowHydrationAlert && x < maxX - 102)
		{
			x = DrawPill(g, x, cy, "LOW WATER " + cues.HydrationPct + "%", Color.FromArgb(20, 48, 74), Color.FromArgb(124, 212, 255));
		}
		if (cockpit && cues.QtCountdown && x < maxX - 110)
		{
			string text = (cues.QtEtaSeconds.HasValue ? (" " + Math.Ceiling(cues.QtEtaSeconds.Value).ToString("0", CultureInfo.InvariantCulture) + "s") : "");
			x = DrawPill(g, x, cy, "ARRIVING" + text, Color.FromArgb(18, 51, 68), Color.FromArgb(108, 194, 255));
		}
		if (!cockpit && cues.Temp != 0 && x < maxX - 140)
		{
			string text2 = Math.Round(cues.TempC).ToString("0", CultureInfo.InvariantCulture) + "°C";
			x = DrawPill(g, x, cy, ((cues.Temp == ExtremeTempKind.Cold) ? "EXTREME COLD " : "EXTREME HEAT ") + text2, (cues.Temp == ExtremeTempKind.Cold) ? Color.FromArgb(20, 46, 74) : Color.FromArgb(74, 34, 12), (cues.Temp == ExtremeTempKind.Cold) ? Color.FromArgb(140, 210, 255) : UiTheme.Amber);
		}
		if (cues.ArmisticeCue == "LEFT ARMISTICE" && x < maxX - 110)
		{
			x = DrawPill(g, x, cy, cues.ArmisticeCue, UiTheme.PanelHi, UiTheme.Amber);
		}
		return x;
	}

	private int DrawPill(Graphics g, int x, int cy, string text, Color fill, Color fg)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Expected O, but got Unknown
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Expected O, but got Unknown
		Size size = TextRenderer.MeasureText(text, fBadge);
		int num = size.Width + Bs(10);
		int num2 = Math.Max(size.Height + Bs(4), Bs(20));
		Rectangle rectangle = new Rectangle(x, cy - num2 / 2, num, num2);
		SolidBrush val = new SolidBrush(fill);
		try
		{
			g.FillRectangle((Brush)(object)val, rectangle);
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
		Pen val2 = new Pen(Color.FromArgb(90, fg), 1f);
		try
		{
			g.DrawRectangle(val2, rectangle);
		}
		finally
		{
			((IDisposable)val2)?.Dispose();
		}
		TextRenderer.DrawText((IDeviceContext)(object)g, text, fBadge, rectangle, fg, (TextFormatFlags)268435461);
		return x + num + Bs(6);
	}

	private int DrawMetric(Graphics g, int x, int cy, int maxX, string label, string val, Color valColor)
	{
		int width = TextRenderer.MeasureText(label, fLbl).Width;
		int width2 = TextRenderer.MeasureText(val, fVal).Width;
		int num = Bs(12);
		if (x + width + width2 + num > maxX)
		{
			return x;
		}
		DrawText(g, label, x, cy, fLbl, UiTheme.Muted);
		DrawText(g, val, x + width + Bs(2), cy, fVal, valColor);
		return x + width + width2 + num;
	}

	private int DrawText(Graphics g, string text, int x, int cy, Font font, Color color)
	{
		Size size = TextRenderer.MeasureText(text, font);
		Rectangle rectangle = new Rectangle(x, cy - size.Height / 2, size.Width + 2, size.Height);
		TextRenderer.DrawText((IDeviceContext)(object)g, text, font, rectangle, color, (TextFormatFlags)268435460);
		return x + size.Width;
	}

	private void DrawTextClipped(Graphics g, string text, int x, int cy, int width, Font font, Color color)
	{
		if (width > 10)
		{
			Rectangle rectangle = new Rectangle(x, cy - 10, width, 20);
			TextRenderer.DrawText((IDeviceContext)(object)g, text, font, rectangle, color, (TextFormatFlags)268468228);
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			Font obj = fBadge;
			if (obj != null)
			{
				obj.Dispose();
			}
			Font obj2 = fVal;
			if (obj2 != null)
			{
				obj2.Dispose();
			}
			Font obj3 = fLbl;
			if (obj3 != null)
			{
				obj3.Dispose();
			}
		}
		base.Dispose(disposing);
	}
}
