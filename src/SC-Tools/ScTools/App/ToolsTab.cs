using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class ToolsTab : Panel
{
	private sealed class ToolCard
	{
		public ToolDef Def;

		public Panel Dot;

		public Label Status;

		public Button BtnToggle;

		public CheckBox ChkAuto;
	}

	private readonly string root;

	private readonly UiTheme ui;

	private readonly LauncherSettings settings;

	private readonly Action<string, string, string> log;

	private readonly Action saveSettings;

	private readonly Dictionary<string, ToolCard> cards = new Dictionary<string, ToolCard>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, ToolRunner> runners = new Dictionary<string, ToolRunner>(StringComparer.OrdinalIgnoreCase);

	private readonly Label lblGame;

	private readonly Panel welcomePanel;

	private Panel drawerDot;

	private Label drawerStatus;

	private Button btnDrawerToggle;

	private Panel telDot;

	private Label telStatus;

	private Label telProfit;

	private Button btnTelToggle;

	private Button btnTelDock;

	private Button btnTelDemo;

	public Func<TelemetryHost> GetTelemetryHost;

	public Action OpenHaulingManager;

	public Action OpenSuggestAHaul;

	public Action ToggleDrawer;

	public Action<bool> SetDrawerEnabledRequested;

	public Action TogglePreview;

	private Button btnPreview;

	private string antiAfkBaseStatus = "";

	public void SetPreviewOpen(bool on)
	{
		if (btnPreview != null)
		{
			((Control)btnPreview).Text = (on ? "Close preview" : "Preview layout");
		}
	}

	public ToolsTab(string root, UiTheme ui, LauncherSettings settings, Action<string, string, string> log, Action saveSettings)
	{
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Expected O, but got Unknown
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Expected O, but got Unknown
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Expected O, but got Unknown
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0242: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_025e: Expected O, but got Unknown
		//IL_02c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0303: Expected O, but got Unknown
		ToolsTab toolsTab = this;
		this.root = root;
		this.ui = ui;
		this.settings = settings;
		this.log = log;
		this.saveSettings = saveSettings;
		Dock = (DockStyle)5;
		BackColor = UiTheme.Bg;
		Padding = new Padding(14);
		FlowLayoutPanel val = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			Height = 42,
			BackColor = UiTheme.Bg,
			WrapContents = false
		};
		lblGame = ui.MakeLabel("Star Citizen: checking...", muted: true, ui.Bold);
		((Control)lblGame).Margin = new Padding(0, 8, 16, 0);
		btnPreview = ui.MakeButton("Preview layout", primary: false, 136);
		((Control)btnPreview).Click += delegate
		{
			toolsTab.TogglePreview?.Invoke();
		};
		((Control)val).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)lblGame,
			(Control)btnPreview
		});
		welcomePanel = new Panel
		{
			Dock = (DockStyle)1,
			Height = 82,
			BackColor = UiTheme.PanelHi,
			Padding = new Padding(12),
			Visible = !settings.WelcomeDismissed
		};
		Label val2 = new Label
		{
			Text = "Welcome to SC Tools 3.0 (desktop .exe). Start any helper tool below—no black PowerShell windows, and optional auto-updates keep the app & UEX/Wiki data fresh while leaving my-settings untouched.",
			Dock = (DockStyle)5,
			ForeColor = UiTheme.Text,
			Font = ui.Body,
			UseMnemonic = false
		};
		Button val3 = ui.MakeButton("Got it", primary: true, 88, 30);
		((Control)val3).Dock = (DockStyle)4;
		((Control)val3).Click += delegate
		{
			settings.WelcomeDismissed = true;
			((Control)toolsTab.welcomePanel).Visible = false;
			saveSettings();
		};
		((Control)welcomePanel).Controls.Add((Control)(object)val2);
		((Control)welcomePanel).Controls.Add((Control)(object)val3);
		FlowLayoutPanel val4 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoScroll = true,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.Bg,
			Padding = new Padding(0, 8, 0, 8)
		};
		foreach (ToolDef item in ToolsConfig.Definitions())
		{
			((Control)val4).Controls.Add((Control)(object)BuildCard(item));
		}
		((Control)val4).Controls.Add((Control)(object)BuildTelemetryCard());
		((Control)val4).Controls.Add((Control)(object)BuildDrawerCard());
		FlowLayoutPanel val5 = new FlowLayoutPanel
		{
			Dock = (DockStyle)2,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			WrapContents = true,
			BackColor = UiTheme.Bg,
			Padding = new Padding(0, 6, 0, 2)
		};
		Button val6 = ui.MakeButton("Open my-settings folder", primary: false, 195, 34);
		((Control)val6).Click += delegate
		{
			string text2 = SettingsStore.SettingsDir(root);
			Directory.CreateDirectory(text2);
			try
			{
				Process.Start(new ProcessStartInfo("explorer.exe", text2)
				{
					UseShellExecute = true
				});
			}
			catch (Exception ex2)
			{
				log("Launcher", "err", ex2.Message);
			}
		};
		Button val7 = ui.MakeButton("Back up settings", primary: false, 145);
		((Control)val7).Click += delegate
		{
			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
			//IL_0062: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				string text = ToolsConfig.BackupSettings(root);
				log("Launcher", "info", "Settings backed up to " + text);
				MessageBox.Show((IWin32Window)(object)toolsTab, "Backup saved:\n" + text, "SC Tools", (MessageBoxButtons)0, (MessageBoxIcon)64);
			}
			catch (Exception ex)
			{
				MessageBox.Show((IWin32Window)(object)toolsTab, ex.Message, "SC Tools", (MessageBoxButtons)0, (MessageBoxIcon)48);
			}
		};
		((Control)val5).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)val6,
			(Control)val7
		});
		Controls.Add((Control)(object)val4);
		Controls.Add((Control)(object)welcomePanel);
		Controls.Add((Control)(object)val);
		Controls.Add((Control)(object)val5);
	}

	private Panel BuildCard(ToolDef def)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Expected O, but got Unknown
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Expected O, but got Unknown
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Expected O, but got Unknown
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Expected O, but got Unknown
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Expected O, but got Unknown
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Expected O, but got Unknown
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0337: Unknown result type (might be due to invalid IL or missing references)
		//IL_033c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0343: Unknown result type (might be due to invalid IL or missing references)
		//IL_034a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Unknown result type (might be due to invalid IL or missing references)
		//IL_0358: Unknown result type (might be due to invalid IL or missing references)
		//IL_0363: Unknown result type (might be due to invalid IL or missing references)
		//IL_0365: Unknown result type (might be due to invalid IL or missing references)
		//IL_0371: Expected O, but got Unknown
		//IL_0320: Unknown result type (might be due to invalid IL or missing references)
		TableLayoutPanel val = new TableLayoutPanel
		{
			Width = Math.Max(860, ui.S(860)),
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 0, 0, 10),
			Padding = new Padding(14, 10, 14, 10),
			ColumnCount = 2,
			RowCount = 1
		};
		val.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		val.ColumnStyles.Add(new ColumnStyle((SizeType)0));
		FlowLayoutPanel val2 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 0, 12, 0)
		};
		FlowLayoutPanel val3 = new FlowLayoutPanel
		{
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			WrapContents = false,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 0, 0, 4)
		};
		Panel val4 = new Panel
		{
			Width = 12,
			Height = 12,
			Margin = new Padding(0, 6, 8, 0),
			BackColor = UiTheme.Gray
		};
		Label val5 = ui.MakeLabel(def.Name, muted: false, ui.Name12);
		((Control)val5).Margin = new Padding(0, 0, 12, 0);
		Label val6 = ui.MakeLabel("Stopped", muted: true, ui.Small);
		((Control)val6).Margin = new Padding(0, 5, 0, 0);
		((Control)val3).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)val4,
			(Control)val5,
			(Control)val6
		});
		Label val7 = ui.MakeLabel(def.Description, muted: true, ui.Body);
		((Control)val7).MaximumSize = new Size(Math.Max(600, ui.S(600)), 0);
		((Control)val7).Margin = new Padding(20, 0, 0, 6);
		ToolPref value;
		bool isChecked = (settings.Tools.TryGetValue(def.Id, out value) ? value.AutoStart : def.AutoStartDefault);
		CheckBox chk = ui.MakeCheck("Auto-start with SC Tools", isChecked);
		((Control)chk).Margin = new Padding(20, 0, 0, 2);
		chk.CheckedChanged += delegate
		{
			if (!settings.Tools.ContainsKey(def.Id))
			{
				settings.Tools[def.Id] = new ToolPref();
			}
			settings.Tools[def.Id].AutoStart = chk.Checked;
			saveSettings();
		};
		((Control)val2).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)val3,
			(Control)val7,
			(Control)chk
		});
		if (def.Note != "")
		{
			Label val8 = ui.MakeLabel(def.Note, muted: false, ui.Small);
			((Control)val8).ForeColor = UiTheme.Amber;
			((Control)val8).Margin = new Padding(20, 4, 0, 0);
			((Control)val2).Controls.Add((Control)(object)val8);
		}
		FlowLayoutPanel val9 = new FlowLayoutPanel
		{
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0)
		};
		Button val10 = ui.MakeButton("Start", primary: true, 134);
		((Control)val10).Click += delegate
		{
			ToggleTool(def.Id);
		};
		((Control)val9).Controls.Add((Control)(object)val10);
		if (def.Id == "mining-overlay")
		{
			Button val11 = ui.MakeButton("Alert settings", primary: false, 134, 30);
			((Control)val11).Click += delegate
			{
				OpenMiningAlerts();
			};
			((Control)val9).Controls.Add((Control)(object)val11);
		}
		else if (def.Id == "refinery-timer")
		{
			Button val12 = ui.MakeButton("Manage jobs", primary: false, 134, 30);
			((Control)val12).Click += delegate
			{
				OpenRefineryJobs();
			};
			((Control)val9).Controls.Add((Control)(object)val12);
		}
		val.Controls.Add((Control)(object)val2, 0, 0);
		val.Controls.Add((Control)(object)val9, 1, 0);
		cards[def.Id] = new ToolCard
		{
			Def = def,
			Dot = val4,
			Status = val6,
			BtnToggle = val10,
			ChkAuto = chk
		};
		return (Panel)(object)val;
	}

	private Panel BuildTelemetryCard()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Expected O, but got Unknown
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Expected O, but got Unknown
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Expected O, but got Unknown
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Expected O, but got Unknown
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Expected O, but got Unknown
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Expected O, but got Unknown
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		//IL_027e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0283: Unknown result type (might be due to invalid IL or missing references)
		//IL_028a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0291: Unknown result type (might be due to invalid IL or missing references)
		//IL_0298: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b5: Expected O, but got Unknown
		//IL_0388: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0394: Unknown result type (might be due to invalid IL or missing references)
		//IL_039b: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c2: Expected O, but got Unknown
		TableLayoutPanel val = new TableLayoutPanel
		{
			Width = Math.Max(860, ui.S(860)),
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 0, 0, 10),
			Padding = new Padding(14, 10, 14, 10),
			ColumnCount = 2,
			RowCount = 1
		};
		val.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		val.ColumnStyles.Add(new ColumnStyle((SizeType)0));
		FlowLayoutPanel val2 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 0, 12, 0)
		};
		FlowLayoutPanel val3 = new FlowLayoutPanel
		{
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			WrapContents = true,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 0, 0, 4)
		};
		telDot = new Panel
		{
			Width = 12,
			Height = 12,
			Margin = new Padding(0, 6, 8, 0),
			BackColor = UiTheme.Gray
		};
		Label val4 = ui.MakeLabel("Live Telemetry Bar (SC 5.0)", muted: false, ui.Name12);
		((Control)val4).Margin = new Padding(0, 0, 12, 0);
		telStatus = ui.MakeLabel("Off", muted: false, ui.Small);
		((Control)telStatus).Margin = new Padding(0, 5, 0, 0);
		((Control)telStatus).ForeColor = UiTheme.Muted;
		((Control)val3).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)telDot,
			(Control)val4,
			(Control)telStatus
		});
		Label val5 = ui.MakeLabel("Slim Cockpit / On-Foot HUD bar over SC 5.0 gRPC (127.0.0.1:2942) with NO AIR / HELMET OFF / low food & H2O alerts.", muted: true, ui.Body);
		((Control)val5).MaximumSize = new Size(Math.Max(600, ui.S(600)), 0);
		((Control)val5).Margin = new Padding(20, 0, 0, 6);
		telProfit = ui.MakeLabel("Session Profit: +0 aUEC  ·  +0/hr  ·  00:00", muted: false, ui.Small);
		((Control)telProfit).ForeColor = UiTheme.Muted;
		((Control)telProfit).Margin = new Padding(20, 0, 0, 6);
		FlowLayoutPanel val6 = new FlowLayoutPanel
		{
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			WrapContents = true,
			BackColor = UiTheme.Panel,
			Margin = new Padding(20, 0, 0, 0)
		};
		Button val7 = ui.MakeButton("Reset Session", primary: false, 124, 30);
		((Control)val7).Click += delegate
		{
			GetTelemetryHost?.Invoke()?.ResetSessionProfit();
		};
		btnTelDock = ui.MakeButton("Dock: Top", primary: false, 108, 30);
		((Control)btnTelDock).Click += delegate
		{
			GetTelemetryHost?.Invoke()?.ToggleDockEdge();
		};
		Button val8 = ui.MakeButton("Settings…", primary: false, 104, 30);
		((Control)val8).Click += delegate
		{
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Invalid comparison between Unknown and I4
			TelemetryHost telemetryHost3 = GetTelemetryHost?.Invoke();
			if (telemetryHost3 == null)
			{
				return;
			}
			TelemetrySettingsDialog telemetrySettingsDialog = new TelemetrySettingsDialog(ui, telemetryHost3.Settings, telemetryHost3.Features, root);
			try
			{
				if ((int)((Form)telemetrySettingsDialog).ShowDialog((IWin32Window)(object)this) == 1 && telemetrySettingsDialog.Result != null)
				{
					telemetryHost3.ApplySettings(telemetrySettingsDialog.Result);
					if (telemetrySettingsDialog.FeatureResult != null)
					{
						telemetryHost3.SaveFeatures(telemetrySettingsDialog.FeatureResult);
					}
					log("Telemetry", "info", "Saved Live Telemetry Bar settings (" + telemetrySettingsDialog.Result.Host + ":" + telemetrySettingsDialog.Result.Port + ", dock " + telemetrySettingsDialog.Result.DockEdge + ", scale " + telemetrySettingsDialog.Result.BarScale + "%).");
				}
			}
			finally
			{
				((IDisposable)(object)telemetrySettingsDialog)?.Dispose();
			}
		};
		((Control)val6).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)val7,
			(Control)btnTelDock,
			(Control)val8
		});
		((Control)val2).Controls.AddRange((Control[])(object)new Control[4]
		{
			(Control)val3,
			(Control)val5,
			(Control)telProfit,
			(Control)val6
		});
		FlowLayoutPanel val9 = new FlowLayoutPanel
		{
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0)
		};
		btnTelToggle = ui.MakeButton("Turn On", primary: true, 134);
		((Control)btnTelToggle).Click += delegate
		{
			TelemetryHost telemetryHost2 = GetTelemetryHost?.Invoke();
			telemetryHost2?.SetEnabled(!telemetryHost2.IsEnabled);
		};
		btnTelDemo = ui.MakeButton("Demo Mode", primary: false, 134, 30);
		((Control)btnTelDemo).Click += delegate
		{
			TelemetryHost telemetryHost = GetTelemetryHost?.Invoke();
			telemetryHost?.SetDemoMode(!telemetryHost.IsDemoMode);
		};
		Button val10 = ui.MakeButton("Show / Hide", primary: false, 134, 30);
		((Control)val10).Click += delegate
		{
			GetTelemetryHost?.Invoke()?.ToggleVisible();
		};
		((Control)val9).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)btnTelToggle,
			(Control)btnTelDemo,
			(Control)val10
		});
		val.Controls.Add((Control)(object)val2, 0, 0);
		val.Controls.Add((Control)(object)val9, 1, 0);
		return (Panel)(object)val;
	}

	public void RefreshTelemetryCard(TelemetryHost host)
	{
		if (telDot == null || host == null)
		{
			return;
		}
		TelemetryConnectionState connectionState = host.ConnectionState;
		if (!host.IsEnabled)
		{
			((Control)telDot).BackColor = UiTheme.Gray;
			((Control)telStatus).Text = "Off";
			((Control)telStatus).ForeColor = UiTheme.Muted;
		}
		else
		{
			switch (connectionState)
			{
			case TelemetryConnectionState.Connected:
				((Control)telDot).BackColor = UiTheme.Green;
				((Control)telStatus).Text = host.StatusSummary;
				((Control)telStatus).ForeColor = UiTheme.Green;
				break;
			case TelemetryConnectionState.Demo:
				((Control)telDot).BackColor = UiTheme.Amber;
				((Control)telStatus).Text = host.StatusSummary;
				((Control)telStatus).ForeColor = UiTheme.Amber;
				break;
			case TelemetryConnectionState.AuthError:
			case TelemetryConnectionState.Error:
				((Control)telDot).BackColor = UiTheme.Red;
				((Control)telStatus).Text = host.StatusSummary;
				((Control)telStatus).ForeColor = UiTheme.Red;
				break;
			default:
				((Control)telDot).BackColor = UiTheme.Amber;
				((Control)telStatus).Text = host.StatusSummary;
				((Control)telStatus).ForeColor = UiTheme.Amber;
				break;
			}
		}
		((Control)btnTelToggle).Text = (host.IsEnabled ? "Turn Off" : "Turn On");
		((Control)btnTelToggle).BackColor = (host.IsEnabled ? UiTheme.PanelHi : UiTheme.Accent);
		((Control)btnTelToggle).ForeColor = (host.IsEnabled ? UiTheme.Text : UiTheme.AccentDark);
		((Control)btnTelDemo).Text = (host.IsDemoMode ? "Demo: ON" : "Demo Mode");
		((Control)btnTelDemo).BackColor = (host.IsDemoMode ? UiTheme.Amber : UiTheme.PanelHi);
		((Control)btnTelDemo).ForeColor = (host.IsDemoMode ? UiTheme.AccentDark : UiTheme.Text);
		bool flag = string.Equals(host.Settings.DockEdge, "bottom", StringComparison.OrdinalIgnoreCase);
		((Control)btnTelDock).Text = (flag ? "Dock: Bottom" : "Dock: Top");
		SessionProfitSnapshot profitSnapshot = host.ProfitSnapshot;
		string text = ((profitSnapshot.Elapsed.TotalHours >= 1.0) ? ((int)profitSnapshot.Elapsed.TotalHours + "h " + profitSnapshot.Elapsed.Minutes.ToString("00") + "m") : (profitSnapshot.Elapsed.Minutes.ToString("00") + ":" + profitSnapshot.Elapsed.Seconds.ToString("00")));
		((Control)telProfit).Text = "Session Profit: " + SessionProfitTracker.FormatSignedAuec(profitSnapshot.NetDelta) + "  ·  " + SessionProfitTracker.FormatRate(profitSnapshot.AuecPerHour) + "  ·  " + text;
		((Control)telProfit).ForeColor = ((profitSnapshot.NetDelta > 0) ? UiTheme.Green : ((profitSnapshot.NetDelta < 0) ? UiTheme.Red : UiTheme.Muted));
	}

	private Panel BuildDrawerCard()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected O, but got Unknown
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Expected O, but got Unknown
		Panel val = new Panel
		{
			Width = 860,
			Height = 96,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 0, 0, 10),
			Padding = new Padding(14)
		};
		drawerDot = new Panel
		{
			Width = 12,
			Height = 12,
			Location = new Point(14, 18),
			BackColor = UiTheme.Green
		};
		Label val2 = ui.MakeLabel("Side Drawer", muted: false, ui.Name12);
		((Control)val2).Location = new Point(34, 12);
		drawerStatus = ui.MakeLabel("Active", muted: false, ui.Small);
		((Control)drawerStatus).Location = new Point(220, 16);
		((Control)drawerStatus).ForeColor = UiTheme.Green;
		Label val3 = ui.MakeLabel("Slide-out in-game edge tabs for Pinned recipes, Wishlist, Wikelo, Refinery, Minerals & Hauling.", muted: true, ui.Body);
		((Control)val3).Location = new Point(34, 38);
		((Control)val3).MaximumSize = new Size(650, 0);
		btnDrawerToggle = ui.MakeButton("Turn Off", primary: false, 124, 30);
		((Control)btnDrawerToggle).Location = new Point(716, 12);
		((Control)btnDrawerToggle).Click += delegate
		{
			bool enabled = Drawer.ReadSettings(root).Enabled;
			SetDrawerEnabledRequested?.Invoke(!enabled);
		};
		Button val4 = ui.MakeButton("Show / Hide", primary: false, 124, 28);
		((Control)val4).Location = new Point(716, 48);
		((Control)val4).Click += delegate
		{
			ToggleDrawer?.Invoke();
		};
		((Control)val).Controls.AddRange((Control[])(object)new Control[6]
		{
			(Control)drawerDot,
			(Control)val2,
			(Control)drawerStatus,
			(Control)val3,
			(Control)btnDrawerToggle,
			(Control)val4
		});
		SetDrawerEnabled(Drawer.ReadSettings(root).Enabled);
		return val;
	}

	public void SetDrawerEnabled(bool enabled)
	{
		if (drawerDot != null)
		{
			((Control)drawerDot).BackColor = (enabled ? UiTheme.Green : UiTheme.Gray);
			((Control)drawerStatus).Text = (enabled ? "Active" : "Off");
			((Control)drawerStatus).ForeColor = (enabled ? UiTheme.Green : UiTheme.Muted);
			((Control)btnDrawerToggle).Text = (enabled ? "Turn Off" : "Turn On");
			((Control)btnDrawerToggle).BackColor = (enabled ? UiTheme.PanelHi : UiTheme.Accent);
			((Control)btnDrawerToggle).ForeColor = (enabled ? UiTheme.Text : UiTheme.AccentDark);
		}
	}

	private void OpenMiningAlerts()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Invalid comparison between Unknown and I4
		MiningAlertsDialog miningAlertsDialog = new MiningAlertsDialog(root, ui);
		try
		{
			if ((int)((Form)miningAlertsDialog).ShowDialog((IWin32Window)(object)this) == 1)
			{
				log("Mining", "info", "Saved Mining Overlay alert & mineral tag settings.");
			}
		}
		finally
		{
			((IDisposable)(object)miningAlertsDialog)?.Dispose();
		}
	}

	private void OpenRefineryJobs()
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		RefineryJobsDialog refineryJobsDialog = new RefineryJobsDialog(root, ui, () => GetTelemetryHost?.Invoke()?.Live);
		try
		{
			((Form)refineryJobsDialog).ShowDialog((IWin32Window)(object)this);
		}
		finally
		{
			((IDisposable)(object)refineryJobsDialog)?.Dispose();
		}
	}

	public void RefreshAntiAfkStatus(TelemetryHost host)
	{
		if (host == null || !cards.TryGetValue("anti-afk", out var value) || !IsRunning("anti-afk"))
		{
			return;
		}
		string antiAfkStatus = host.AntiAfkStatus;
		if (antiAfkStatus != "")
		{
			if (((Control)value.Status).Text != antiAfkStatus)
			{
				if (((Control)value.Status).Text != "Paused (in menu / loading)")
				{
					antiAfkBaseStatus = ((Control)value.Status).Text;
				}
				((Control)value.Status).Text = antiAfkStatus;
				((Control)value.Status).ForeColor = UiTheme.Amber;
			}
		}
		else if (((Control)value.Status).Text == "Paused (in menu / loading)")
		{
			((Control)value.Status).Text = ((antiAfkBaseStatus == "") ? "Running" : antiAfkBaseStatus);
			((Control)value.Status).ForeColor = UiTheme.Text;
		}
	}

	public void SetGameStatus(bool running)
	{
		((Control)lblGame).Text = (running ? "Star Citizen: running" : "Star Citizen: not running");
		((Control)lblGame).ForeColor = (running ? UiTheme.Green : UiTheme.Muted);
	}

	public void StartAutoTools()
	{
		foreach (ToolDef item in ToolsConfig.Definitions())
		{
			if (settings.Tools.TryGetValue(item.Id, out var value) && value.AutoStart)
			{
				StartTool(item.Id);
			}
		}
	}

	public void StopAllTools(string reason = "")
	{
		foreach (string item in new List<string>(runners.Keys))
		{
			StopTool(item, reason);
		}
	}

	public void ToggleTool(string id)
	{
		if (IsRunning(id))
		{
			StopTool(id);
		}
		else
		{
			StartTool(id);
		}
	}

	public bool IsRunning(string id)
	{
		if (runners.TryGetValue(id, out var value))
		{
			return value.IsRunning;
		}
		return false;
	}

	public void StartTool(string id)
	{
		if (!cards.TryGetValue(id, out var value) || IsRunning(id))
		{
			return;
		}
		string text = ToolsConfig.ToolScriptPath(root, value.Def, settings);
		if (!File.Exists(text))
		{
			log(value.Def.Tag, "err", "Script not found: " + text);
			((Control)value.Dot).BackColor = UiTheme.Red;
			((Control)value.Status).Text = "Missing script";
			return;
		}
		try
		{
			string text2 = SettingsStore.SettingsDir(root);
			Directory.CreateDirectory(text2);
			string args = ToolsConfig.ToolArguments(value.Def, root, text, text2, settings);
			ToolRunner toolRunner = new ToolRunner();
			if (!toolRunner.Start(ToolsConfig.PowerShellExe(), args, Path.GetDirectoryName(text), out var error))
			{
				toolRunner.Dispose();
				throw new InvalidOperationException(error);
			}
			runners[id] = toolRunner;
			log(value.Def.Tag, "info", "Started " + value.Def.Name + ".");
			RefreshCard(value, running: true, "Running");
		}
		catch (Exception ex)
		{
			log(value.Def.Tag, "err", "Could not start: " + ex.Message);
			((Control)value.Dot).BackColor = UiTheme.Red;
			((Control)value.Status).Text = "Start failed";
		}
	}

	public void StopTool(string id, string reason = "")
	{
		if (!cards.TryGetValue(id, out var value))
		{
			return;
		}
		if (runners.TryGetValue(id, out var value2))
		{
			try
			{
				value2.StopRequested = true;
				value2.Kill();
				value2.WaitForExit(1500);
				value2.Dispose();
			}
			catch
			{
			}
			runners.Remove(id);
			log(value.Def.Tag, "info", "Stopped " + value.Def.Name + ((reason != "") ? (" (" + reason + ")") : "") + ".");
		}
		RefreshCard(value, running: false, "Stopped");
	}

	private void RefreshCard(ToolCard c, bool running, string text)
	{
		((Control)c.Dot).BackColor = (running ? UiTheme.Green : UiTheme.Gray);
		((Control)c.Status).Text = text;
		((Control)c.BtnToggle).Text = (running ? "Stop" : "Start");
		((Control)c.BtnToggle).BackColor = (running ? UiTheme.PanelHi : UiTheme.Accent);
		((Control)c.BtnToggle).ForeColor = (running ? UiTheme.Text : UiTheme.AccentDark);
	}

	public void PollRunners()
	{
		foreach (KeyValuePair<string, ToolRunner> item in new List<KeyValuePair<string, ToolRunner>>(runners))
		{
			ToolCard toolCard = cards[item.Key];
			ToolRunner value = item.Value;
			string result;
			while (value.Lines.TryDequeue(out result))
			{
				bool flag = result.StartsWith("E|", StringComparison.Ordinal);
				string arg = ((result.Length > 2 && result[1] == '|') ? result.Substring(2) : result);
				log(toolCard.Def.Tag, flag ? "err" : "out", arg);
			}
			if (!value.IsRunning)
			{
				int exitCode = value.ExitCode;
				value.Dispose();
				runners.Remove(item.Key);
				log(toolCard.Def.Tag, (exitCode == 0) ? "info" : "warn", toolCard.Def.Name + " exited (code " + exitCode + ").");
				RefreshCard(toolCard, running: false, (exitCode == 0) ? "Stopped" : ("Exited (" + exitCode + ")"));
				if (exitCode != 0)
				{
					((Control)toolCard.Dot).BackColor = UiTheme.Red;
				}
			}
		}
	}
}
