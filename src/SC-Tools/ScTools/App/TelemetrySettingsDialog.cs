using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class TelemetrySettingsDialog : Form
{
	public TelemetrySettings Result { get; private set; }

	public TelemetryFeatureSettings FeatureResult { get; private set; }

	public TelemetrySettingsDialog(UiTheme ui, TelemetrySettings current)
		: this(ui, current, null, "")
	{
	}

	public TelemetrySettingsDialog(UiTheme ui, TelemetrySettings current, TelemetryFeatureSettings feat)
		: this(ui, current, feat, "")
	{
	}

	public TelemetrySettingsDialog(UiTheme ui, TelemetrySettings current, TelemetryFeatureSettings feat, string root)
	{
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Expected O, but got Unknown
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Expected O, but got Unknown
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0394: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_047f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0542: Unknown result type (might be due to invalid IL or missing references)
		//IL_0771: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0920: Unknown result type (might be due to invalid IL or missing references)
		//IL_0993: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a4c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a81: Unknown result type (might be due to invalid IL or missing references)
		//IL_0af2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b27: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b97: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bf8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c81: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d22: Unknown result type (might be due to invalid IL or missing references)
		//IL_0db4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e23: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ec9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fb4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fe9: Unknown result type (might be due to invalid IL or missing references)
		//IL_105a: Unknown result type (might be due to invalid IL or missing references)
		//IL_108f: Unknown result type (might be due to invalid IL or missing references)
		//IL_10ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_1136: Unknown result type (might be due to invalid IL or missing references)
		//IL_113b: Unknown result type (might be due to invalid IL or missing references)
		//IL_1142: Unknown result type (might be due to invalid IL or missing references)
		//IL_1161: Unknown result type (might be due to invalid IL or missing references)
		//IL_1168: Unknown result type (might be due to invalid IL or missing references)
		//IL_1173: Unknown result type (might be due to invalid IL or missing references)
		//IL_117c: Unknown result type (might be due to invalid IL or missing references)
		//IL_1188: Expected O, but got Unknown
		TelemetrySettingsDialog telemetrySettingsDialog = this;
		Text = "Live Telemetry Bar — Settings (SC 5.0)";
		StartPosition = (FormStartPosition)4;
		FormBorderStyle = (FormBorderStyle)4;
		MaximizeBox = false;
		MinimizeBox = false;
		TelemetrySettings s = current ?? new TelemetrySettings();
		TelemetryFeatureSettings telemetryFeatureSettings = feat ?? new TelemetryFeatureSettings();
		string appRoot = (string.IsNullOrEmpty(root) ? SettingsStore.FindRoot() : root);
		BackColor = UiTheme.Bg;
		ForeColor = UiTheme.Text;
		Font = ui.Body;
		int W = Math.Max(860, ui.S(840));
		Panel val2 = new Panel
		{
			Dock = (DockStyle)5,
			AutoScroll = true,
			BackColor = UiTheme.Bg,
			Padding = new Padding(18, 16, 18, 16)
		};
		FlowLayoutPanel val3 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.Bg,
			Padding = new Padding(0, 0, 0, 16)
		};
		Label val4 = ui.MakeLabel("Star Citizen 5.0 Live Telemetry (GameTelemetryService gRPC)", muted: false, ui.Name12);
		((Control)val4).Margin = new Padding(0, 0, 0, 6);
		((Control)val3).Controls.Add((Control)(object)val4);
		Label val5 = ui.MakeLabel("In SC 5.0: Options > Comms, FOIP, VR & Head Tracking > set Game Telemetry = Yes, then click Game Telemetry Passphrase and paste it below (default 127.0.0.1:2942)." + Environment.NewLine + "Note: SC 5.0 exposes breathable_atmosphere (NO AIR) and blood oxygen directly; HELMET OFF is inferred when air is unbreathable and blood O2 drops.", muted: true, ui.Small);
		((Control)val5).MaximumSize = new Size(W - 64, 0);
		((Control)val5).Margin = new Padding(0, 0, 0, 12);
		((Control)val3).Controls.Add((Control)(object)val5);
		FlowLayoutPanel val6 = Row();
		((Control)val6).Controls.Add((Control)(object)FieldLbl("Host:", 110));
		TextBox tHost = ui.MakeTextBox();
		((Control)tHost).Width = ui.S(190);
		((Control)tHost).Text = s.Host;
		((Control)tHost).Margin = new Padding(0, 2, 18, 2);
		((Control)val6).Controls.Add((Control)(object)tHost);
		((Control)val6).Controls.Add((Control)(object)FieldLbl("Port:"));
		NumericUpDown nPort = MakeNum(s.Port, 1024, 65535, 92);
		((Control)val6).Controls.Add((Control)(object)nPort);
		((Control)val3).Controls.Add((Control)(object)val6);
		FlowLayoutPanel val7 = Row(12);
		((Control)val7).Controls.Add((Control)(object)FieldLbl("Passphrase:", 110));
		TextBox tPass = ui.MakeTextBox();
		((Control)tPass).Width = ui.S(320);
		tPass.UseSystemPasswordChar = true;
		((Control)tPass).Text = s.Passphrase ?? "";
		((Control)tPass).Margin = new Padding(0, 2, 10, 2);
		CheckBox chkShowPass = ui.MakeCheck("Show");
		((Control)chkShowPass).Margin = new Padding(0, 5, 0, 2);
		chkShowPass.CheckedChanged += delegate
		{
			tPass.UseSystemPasswordChar = !chkShowPass.Checked;
		};
		((Control)val7).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)tPass,
			(Control)chkShowPass
		});
		((Control)val3).Controls.Add((Control)(object)val7);
		FlowLayoutPanel val8 = Row();
		((Control)val8).Controls.Add((Control)(object)FieldLbl("Dock edge:", 110));
		ComboBox cDock = ui.MakeComboBox();
		((Control)cDock).Width = ui.S(140);
		((Control)cDock).Margin = new Padding(0, 2, 18, 2);
		cDock.Items.AddRange(new object[2] { "Top", "Bottom" });
		((ListControl)cDock).SelectedIndex = (string.Equals(s.DockEdge, "bottom", StringComparison.OrdinalIgnoreCase) ? 1 : 0);
		((Control)val8).Controls.Add((Control)(object)cDock);
		((Control)val8).Controls.Add((Control)(object)FieldLbl("Monitor:"));
		ComboBox cMon = ui.MakeComboBox();
		((Control)cMon).Width = ui.S(220);
		((Control)cMon).Margin = new Padding(0, 2, 0, 2);
		cMon.Items.Add((object)"Primary monitor");
		for (int i = 0; i < Screen.AllScreens.Length; i++)
		{
			cMon.Items.Add((object)("Monitor " + (i + 1) + (Screen.AllScreens[i].Primary ? " (Primary)" : "") + " — " + Screen.AllScreens[i].Bounds.Width + "x" + Screen.AllScreens[i].Bounds.Height));
		}
		int selectedIndex = 0;
		if (int.TryParse(s.Monitor, out var result) && result >= 0 && result < Screen.AllScreens.Length)
		{
			selectedIndex = result + 1;
		}
		((ListControl)cMon).SelectedIndex = selectedIndex;
		((Control)val8).Controls.Add((Control)(object)cMon);
		((Control)val3).Controls.Add((Control)(object)val8);
		FlowLayoutPanel val9 = Row(12);
		((Control)val9).Controls.Add((Control)(object)FieldLbl("Opacity (%):", 110));
		NumericUpDown nOp = MakeNum((int)Math.Round(s.Opacity * 100.0), 35, 100, 76, 5);
		((Control)val9).Controls.Add((Control)(object)nOp);
		((Control)val9).Controls.Add((Control)(object)FieldLbl("Bar scale (%):"));
		NumericUpDown nScale = MakeNum(s.BarScale, 80, 200, 78, 10);
		((Control)val9).Controls.Add((Control)(object)nScale);
		CheckBox chkClick = ui.MakeCheck("Click-through (mouse passes into the game)", s.ClickThrough);
		((Control)chkClick).Margin = new Padding(4, 5, 0, 2);
		((Control)val9).Controls.Add((Control)(object)chkClick);
		((Control)val3).Controls.Add((Control)(object)val9);
		Label val10 = ui.MakeLabel("Alert Thresholds (On-Foot / EVA / Cockpit Vitals)", muted: false, ui.Bold);
		((Control)val10).Margin = new Padding(0, 4, 0, 6);
		((Control)val3).Controls.Add((Control)(object)val10);
		FlowLayoutPanel val11 = Row();
		((Control)val11).Controls.Add((Control)(object)FieldLbl("Low Food <= %:"));
		NumericUpDown nFood = MakeNum(s.LowFoodPercent, 5, 80, 70);
		((Control)val11).Controls.Add((Control)(object)nFood);
		((Control)val11).Controls.Add((Control)(object)FieldLbl("Low H2O <= %:"));
		NumericUpDown nHyd = MakeNum(s.LowHydrationPercent, 5, 80, 70);
		((Control)val11).Controls.Add((Control)(object)nHyd);
		((Control)val11).Controls.Add((Control)(object)FieldLbl("O2 Drop Alert < %:"));
		NumericUpDown nO2 = MakeNum(s.LowOxygenPercent, 20, 99, 70);
		((Control)val11).Controls.Add((Control)(object)nO2);
		((Control)val3).Controls.Add((Control)(object)val11);
		FlowLayoutPanel val12 = Row(6);
		CheckBox chkHydSnd = ui.MakeCheck("Low Hydration sound alert:", telemetryFeatureSettings.LowHydrationSoundAlert);
		((Control)chkHydSnd).Margin = new Padding(0, 5, 8, 2);
		((Control)val12).Controls.Add((Control)(object)chkHydSnd);
		Func<string> getHydSound = AddSoundPicker(val12, telemetryFeatureSettings.LowHydrationSound);
		((Control)val3).Controls.Add((Control)(object)val12);
		FlowLayoutPanel val13 = Row(10);
		CheckBox chkFoodSnd = ui.MakeCheck("Low Hunger sound alert:", telemetryFeatureSettings.LowFoodSoundAlert);
		((Control)chkFoodSnd).Margin = new Padding(0, 5, 8, 2);
		((Control)val13).Controls.Add((Control)(object)chkFoodSnd);
		Func<string> getFoodSound = AddSoundPicker(val13, telemetryFeatureSettings.LowFoodSound);
		((Control)val3).Controls.Add((Control)(object)val13);
		Label val14 = ui.MakeLabel("Cockpit Indicators & Alerts (Contextual)", muted: false, ui.Bold);
		((Control)val14).Margin = new Padding(0, 4, 0, 6);
		((Control)val3).Controls.Add((Control)(object)val14);
		FlowLayoutPanel val15 = Row(6);
		CheckBox chkAtmo = ui.MakeCheck("Show Radar Alt & Vertical Speed in atmosphere / near surface", telemetryFeatureSettings.ShowAtmoInstruments);
		((Control)chkAtmo).Margin = new Padding(0, 5, 16, 2);
		CheckBox chkCruLgt = ui.MakeCheck("Show CRU & LGT pills when active", telemetryFeatureSettings.ShowCruiseAndLights);
		((Control)chkCruLgt).Margin = new Padding(0, 5, 0, 2);
		((Control)val15).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)chkAtmo,
			(Control)chkCruLgt
		});
		((Control)val3).Controls.Add((Control)(object)val15);
		FlowLayoutPanel val16 = Row(6);
		CheckBox chkFaults = ui.MakeCheck("Major ship faults light up on the lower annunciator row", telemetryFeatureSettings.MajorFaultsAlert);
		((Control)chkFaults).Margin = new Padding(0, 5, 16, 2);
		CheckBox chkShdFace = ui.MakeCheck("Per-Face Shield alert (FRONT/REAR/LEFT/RIGHT low/down)", telemetryFeatureSettings.ShieldFaceAlert);
		((Control)chkShdFace).Margin = new Padding(0, 5, 0, 2);
		((Control)val16).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)chkFaults,
			(Control)chkShdFace
		});
		((Control)val3).Controls.Add((Control)(object)val16);
		FlowLayoutPanel val17 = Row(6);
		CheckBox chkDoors = ui.MakeCheck("DOORS OPEN anti-boarding alert (flashes & sounds when a closed door pops open)", telemetryFeatureSettings.DoorOpenAlert);
		((Control)chkDoors).Margin = new Padding(0, 5, 0, 2);
		((Control)val17).Controls.Add((Control)(object)chkDoors);
		((Control)val3).Controls.Add((Control)(object)val17);
		FlowLayoutPanel val18 = Row(10);
		CheckBox chkDoorLanded = ui.MakeCheck("Also alert with sound/flash while landed", telemetryFeatureSettings.DoorBreachAlertWhileLanded);
		((Control)chkDoorLanded).Margin = new Padding(18, 5, 14, 2);
		((Control)val18).Controls.Add((Control)(object)chkDoorLanded);
		((Control)val18).Controls.Add((Control)(object)FieldLbl("Breach sound:"));
		Func<string> getDoorSound = AddSoundPicker(val18, telemetryFeatureSettings.DoorBreachSound);
		((Control)val3).Controls.Add((Control)(object)val18);
		Label val19 = ui.MakeLabel("Telemetry Integrations", muted: false, ui.Bold);
		((Control)val19).Margin = new Padding(0, 4, 0, 6);
		((Control)val3).Controls.Add((Control)(object)val19);
		FlowLayoutPanel val20 = Row(6);
		CheckBox chkQt = ui.MakeCheck("Quantum arrival alert", telemetryFeatureSettings.QtArrivalDing);
		((Control)chkQt).Margin = new Padding(0, 5, 10, 2);
		Label val21 = FieldLbl("lead time (s):");
		NumericUpDown nQtLead = MakeNum(telemetryFeatureSettings.QtArrivalLeadSeconds, 3, 60, 72);
		Label val22 = FieldLbl("min jump (s):");
		((Control)val22).Margin = new Padding(14, 6, 6, 2);
		NumericUpDown nQtMin = MakeNum(telemetryFeatureSettings.QuantumArrivalMinJumpSeconds, 0, 300, 72);
		((Control)val20).Controls.AddRange((Control[])(object)new Control[5]
		{
			(Control)chkQt,
			(Control)val21,
			(Control)nQtLead,
			(Control)val22,
			(Control)nQtMin
		});
		((Control)val3).Controls.Add((Control)(object)val20);
		FlowLayoutPanel val23 = Row();
		Label val24 = FieldLbl("Quantum arrival sound:");
		((Control)val24).Margin = new Padding(18, 6, 6, 2);
		((Control)val23).Controls.Add((Control)(object)val24);
		Func<string> getQtSound = AddSoundPicker(val23, telemetryFeatureSettings.QtArrivalSound);
		((Control)val3).Controls.Add((Control)(object)val23);
		FlowLayoutPanel val25 = Row(6);
		CheckBox chkShd = ui.MakeCheck("Shield hit flash & beep", telemetryFeatureSettings.ShieldHitAlert);
		((Control)chkShd).Margin = new Padding(0, 5, 10, 2);
		Label val26 = FieldLbl("drop >= %:");
		NumericUpDown nShdDrop = MakeNum(telemetryFeatureSettings.ShieldDropPercent, 2, 50, 72);
		((Control)val25).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)chkShd,
			(Control)val26,
			(Control)nShdDrop
		});
		((Control)val3).Controls.Add((Control)(object)val25);
		FlowLayoutPanel val27 = Row(6);
		CheckBox chkTemp = ui.MakeCheck("Extreme temp warning", telemetryFeatureSettings.ExtremeTempWarning);
		((Control)chkTemp).Margin = new Padding(0, 5, 10, 2);
		Label val28 = FieldLbl("cold <= (°C):");
		NumericUpDown nCold = MakeNum(telemetryFeatureSettings.ExtremeColdC, -200, 0);
		Label val29 = FieldLbl("heat >= (°C):");
		NumericUpDown nHeat = MakeNum(telemetryFeatureSettings.ExtremeHeatC, 30, 300);
		((Control)val27).Controls.AddRange((Control[])(object)new Control[5]
		{
			(Control)chkTemp,
			(Control)val28,
			(Control)nCold,
			(Control)val29,
			(Control)nHeat
		});
		((Control)val3).Controls.Add((Control)(object)val27);
		FlowLayoutPanel val30 = Row(6);
		CheckBox chkArm = ui.MakeCheck("Armistice zone indicator", telemetryFeatureSettings.ArmisticeIndicator);
		((Control)chkArm).Margin = new Padding(0, 5, 18, 2);
		CheckBox chkAfk = ui.MakeCheck("Smarter Anti-AFK (pause in menus / loading)", telemetryFeatureSettings.AntiAfkPauseInMenus);
		((Control)chkAfk).Margin = new Padding(0, 5, 0, 2);
		((Control)val30).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)chkArm,
			(Control)chkAfk
		});
		((Control)val3).Controls.Add((Control)(object)val30);
		FlowLayoutPanel val31 = Row(6);
		CheckBox chkHaulLoc = ui.MakeCheck("Hauling: auto-sync start/destination to where I am", telemetryFeatureSettings.HaulingAutoLocation);
		((Control)chkHaulLoc).Margin = new Padding(0, 5, 18, 2);
		CheckBox chkHaulShip = ui.MakeCheck("Hauling: auto-sync ship", telemetryFeatureSettings.HaulingAutoShip);
		((Control)chkHaulShip).Margin = new Padding(0, 5, 0, 2);
		((Control)val31).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)chkHaulLoc,
			(Control)chkHaulShip
		});
		((Control)val3).Controls.Add((Control)(object)val31);
		FlowLayoutPanel val32 = Row();
		CheckBox chkCenter = ui.MakeCheck("Center-screen NO AIR (5 s) & HELMET OFF (persistent until O2 is safe) alerts", telemetryFeatureSettings.CenterScreenAlerts);
		((Control)chkCenter).Margin = new Padding(0, 5, 0, 2);
		((Control)val32).Controls.Add((Control)(object)chkCenter);
		((Control)val3).Controls.Add((Control)(object)val32);
		((Control)val2).Controls.Add((Control)(object)val3);
		FlowLayoutPanel val33 = new FlowLayoutPanel
		{
			Dock = (DockStyle)2,
			Height = Math.Max(52, ui.S(52)),
			FlowDirection = (FlowDirection)2,
			BackColor = UiTheme.Panel,
			Padding = new Padding(14, 9, 14, 9)
		};
		Button val34 = ui.MakeButton("Cancel", primary: false, 96);
		Button val35 = ui.MakeButton("Save", primary: true, 96);
		((Control)val35).Click += delegate
		{
			telemetrySettingsDialog.FeatureResult = new TelemetryFeatureSettings
			{
				QtArrivalDing = chkQt.Checked,
				QtArrivalLeadSeconds = (int)nQtLead.Value,
				QuantumArrivalMinJumpSeconds = (int)nQtMin.Value,
				QtArrivalSound = getQtSound(),
				LowHydrationSoundAlert = chkHydSnd.Checked,
				LowHydrationSound = getHydSound(),
				LowFoodSoundAlert = chkFoodSnd.Checked,
				LowFoodSound = getFoodSound(),
				ShowAtmoInstruments = chkAtmo.Checked,
				ShowCruiseAndLights = chkCruLgt.Checked,
				DoorOpenAlert = chkDoors.Checked,
				DoorBreachAlertWhileLanded = chkDoorLanded.Checked,
				DoorBreachSound = getDoorSound(),
				MajorFaultsAlert = chkFaults.Checked,
				ShieldFaceAlert = chkShdFace.Checked,
				ShieldHitAlert = chkShd.Checked,
				ShieldDropPercent = (int)nShdDrop.Value,
				ExtremeTempWarning = chkTemp.Checked,
				ExtremeColdC = (int)nCold.Value,
				ExtremeHeatC = (int)nHeat.Value,
				ArmisticeIndicator = chkArm.Checked,
				AntiAfkPauseInMenus = chkAfk.Checked,
				HaulingAutoLocation = chkHaulLoc.Checked,
				HaulingAutoShip = chkHaulShip.Checked,
				CenterScreenAlerts = chkCenter.Checked
			};
			telemetrySettingsDialog.Result = new TelemetrySettings
			{
				Enabled = s.Enabled,
				Host = (string.IsNullOrWhiteSpace(((Control)tHost).Text) ? "127.0.0.1" : ((Control)tHost).Text.Trim()),
				Port = (int)nPort.Value,
				Passphrase = ((Control)tPass).Text.Trim(),
				DockEdge = ((((ListControl)cDock).SelectedIndex == 1) ? "bottom" : "top"),
				Monitor = ((((ListControl)cMon).SelectedIndex <= 0) ? "primary" : (((ListControl)cMon).SelectedIndex - 1).ToString()),
				Opacity = (double)(int)nOp.Value / 100.0,
				BarScale = (int)nScale.Value,
				ClickThrough = chkClick.Checked,
				Hotkey = s.Hotkey,
				LowFoodPercent = (int)nFood.Value,
				LowHydrationPercent = (int)nHyd.Value,
				LowOxygenPercent = (int)nO2.Value,
				DemoMode = s.DemoMode
			};
			((Form)telemetrySettingsDialog).DialogResult = (DialogResult)1;
			((Form)telemetrySettingsDialog).Close();
		};
		((Control)val34).Click += delegate
		{
			((Form)telemetrySettingsDialog).DialogResult = (DialogResult)2;
			((Form)telemetrySettingsDialog).Close();
		};
		((Control)val33).Controls.Add((Control)(object)val34);
		((Control)val33).Controls.Add((Control)(object)val35);
		Controls.Add((Control)(object)val2);
		Controls.Add((Control)(object)val33);
		AcceptButton = (IButtonControl)(object)val35;
		CancelButton = (IButtonControl)(object)val34;
		Rectangle rectangle = ((Screen.PrimaryScreen != null) ? Screen.PrimaryScreen.WorkingArea : new Rectangle(0, 0, 1280, 720));
		int width2 = Math.Min(W, rectangle.Width - 40);
		int height = Math.Min(Math.Max(660, ui.S(660)), rectangle.Height - 60);
		ClientSize = new Size(width2, height);
		MinimumSize = new Size(Math.Min(700, rectangle.Width - 40), Math.Min(480, rectangle.Height - 60));
		Func<string> AddSoundPicker(FlowLayoutPanel row, string initialValue)
		{
			//IL_00da: Unknown result type (might be due to invalid IL or missing references)
			//IL_0159: Unknown result type (might be due to invalid IL or missing references)
			//IL_0195: Unknown result type (might be due to invalid IL or missing references)
			List<(string Id, string Label)> items = new List<(string, string)>(TelemetryAlertSounds.BuiltInChoices);
			string init = (initialValue ?? "").Trim();
			int num = items.FindIndex(((string Id, string Label) x) => string.Equals(x.Id, init, StringComparison.OrdinalIgnoreCase));
			if (num < 0 && !string.IsNullOrEmpty(init))
			{
				items.Add((init, "Custom: " + Path.GetFileName(init)));
				num = items.Count - 1;
			}
			if (num < 0)
			{
				num = 0;
			}
			ComboBox cb = ui.MakeComboBox();
			((Control)cb).Width = ui.S(210);
			((Control)cb).Margin = new Padding(4, 2, 6, 2);
			foreach (var item in items)
			{
				cb.Items.Add((object)item.Label);
			}
			((ListControl)cb).SelectedIndex = num;
			Button val36 = ui.MakeButton("Browse .wav", primary: false, 94, 26);
			((Control)val36).Margin = new Padding(0, 2, 6, 2);
			((Control)val36).Click += delegate
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				//IL_0005: Unknown result type (might be due to invalid IL or missing references)
				//IL_0010: Unknown result type (might be due to invalid IL or missing references)
				//IL_001c: Expected O, but got Unknown
				//IL_002d: Unknown result type (might be due to invalid IL or missing references)
				//IL_0033: Invalid comparison between Unknown and I4
				OpenFileDialog val38 = new OpenFileDialog
				{
					Filter = "WAV audio (*.wav)|*.wav|All files (*.*)|*.*",
					Title = "Choose alert sound (.wav)"
				};
				try
				{
					if ((int)((CommonDialog)val38).ShowDialog((IWin32Window)(object)telemetrySettingsDialog) == 1 && !string.IsNullOrWhiteSpace(((FileDialog)val38).FileName))
					{
						string fp = ((FileDialog)val38).FileName;
						int num2 = items.FindIndex(((string Id, string Label) x) => string.Equals(x.Id, fp, StringComparison.OrdinalIgnoreCase));
						if (num2 < 0)
						{
							items.Add((fp, "Custom: " + Path.GetFileName(fp)));
							cb.Items.Add((object)("Custom: " + Path.GetFileName(fp)));
							num2 = items.Count - 1;
						}
						((ListControl)cb).SelectedIndex = num2;
					}
				}
				finally
				{
					((IDisposable)val38)?.Dispose();
				}
			};
			Button val37 = ui.MakeButton("Test", primary: false, 58, 26);
			((Control)val37).Margin = new Padding(0, 2, 0, 2);
			((Control)val37).Click += delegate
			{
				int selectedIndex2 = ((ListControl)cb).SelectedIndex;
				if (selectedIndex2 >= 0 && selectedIndex2 < items.Count)
				{
					PlayTestSound(items[selectedIndex2].Id);
				}
			};
			((Control)row).Controls.AddRange((Control[])(object)new Control[3]
			{
				(Control)cb,
				(Control)val36,
				(Control)val37
			});
			return () => (((ListControl)cb).SelectedIndex < 0 || ((ListControl)cb).SelectedIndex >= items.Count) ? "" : items[((ListControl)cb).SelectedIndex].Id;
		}
		Label FieldLbl(string text, int minW = 0)
		{
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			Label val39 = ui.MakeLabel(text);
			((Control)val39).Margin = new Padding(0, 6, 6, 2);
			if (minW > 0)
			{
				((Control)val39).MinimumSize = new Size(ui.S(minW), 0);
			}
			return val39;
		}
		NumericUpDown MakeNum(int val, int min, int max, int width = 76, int inc = 1)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			//IL_005b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0066: Unknown result type (might be due to invalid IL or missing references)
			//IL_0077: Unknown result type (might be due to invalid IL or missing references)
			//IL_007d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0088: Expected O, but got Unknown
			return new NumericUpDown
			{
				Minimum = min,
				Maximum = max,
				Value = Math.Clamp(val, min, max),
				Increment = inc,
				Width = ui.S(width),
				BackColor = UiTheme.PanelHi,
				ForeColor = UiTheme.Text,
				Font = ui.Body,
				Margin = new Padding(4, 2, 14, 2)
			};
		}
		void PlayTestSound(string soundId)
		{
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				string text2 = TelemetryAlertSounds.ResolvePath(appRoot, soundId);
				if (!string.IsNullOrEmpty(text2))
				{
					if (string.Equals(text2, "system", StringComparison.OrdinalIgnoreCase))
					{
						SystemSounds.Asterisk.Play();
					}
					else if (File.Exists(text2))
					{
						new SoundPlayer(text2).Play();
					}
					else
					{
						SystemSounds.Asterisk.Play();
					}
				}
			}
			catch
			{
			}
		}
		FlowLayoutPanel Row(int bottomGap = 8)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0051: Expected O, but got Unknown
			return new FlowLayoutPanel
			{
				AutoSize = true,
				AutoSizeMode = (AutoSizeMode)0,
				FlowDirection = (FlowDirection)0,
				WrapContents = true,
				BackColor = UiTheme.Bg,
				Margin = new Padding(0, 0, 0, bottomGap),
				MaximumSize = new Size(W - 56, 0)
			};
		}
	}
}
