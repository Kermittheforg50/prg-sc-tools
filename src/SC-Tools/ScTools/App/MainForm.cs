using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class MainForm : Form
{
	private readonly string root;

	private readonly UiTheme ui;

	private readonly GameData game;

	private readonly LauncherSettings settings;

	private readonly GameWatcher watcher = new GameWatcher();

	private readonly Timer tickTimer;

	private readonly NotifyIcon tray;

	private bool reallyClosing;

	private readonly Dictionary<string, Button> tabBtns = new Dictionary<string, Button>();

	private readonly Dictionary<string, Control> tabPages = new Dictionary<string, Control>();

	private readonly LogTab logTab;

	private readonly ToolsTab toolsTab;

	private readonly BlueprintsTab blueprintsTab;

	private readonly HangarTab hangarTab;

	private readonly HaulingTab haulingTab;

	private readonly RepTab repTab;

	private readonly SettingsTab settingsTab;

	private readonly WhatsNewTab whatsNewTab;

	private readonly CreditsTab creditsTab;

	private readonly OverlayStripForm overlayStrip;

	private readonly DrawerHost drawerHost;

	private readonly TelemetryHost telemetryHost;

	private LayoutPreviewHost layoutPreview;

	private LoadoutForm loadoutForm;

	private readonly Label lblHeaderStatus;

	public MainForm(string root)
	{
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Expected O, but got Unknown
		//IL_0306: Unknown result type (might be due to invalid IL or missing references)
		//IL_030b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0312: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		//IL_0320: Unknown result type (might be due to invalid IL or missing references)
		//IL_0340: Unknown result type (might be due to invalid IL or missing references)
		//IL_034b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0352: Unknown result type (might be due to invalid IL or missing references)
		//IL_035c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0365: Expected O, but got Unknown
		//IL_0365: Unknown result type (might be due to invalid IL or missing references)
		//IL_036a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0371: Unknown result type (might be due to invalid IL or missing references)
		//IL_037e: Expected O, but got Unknown
		//IL_09a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a4a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a4f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a5a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a6f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a7b: Expected O, but got Unknown
		//IL_0a7b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a82: Expected O, but got Unknown
		//IL_0b61: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b6b: Expected O, but got Unknown
		//IL_0bdd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0be7: Expected O, but got Unknown
		//IL_0c1d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c22: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c32: Expected O, but got Unknown
		MainForm mainForm = this;
		this.root = root;
		settings = ToolsConfig.ReadSettings(SettingsStore.SettingsFile(root, "launcher-settings.json"));
		ui = new UiTheme(root, settings.UiFont, settings.UiTextScale);
		game = GameData.Load(root);
		Text = "SC Tools 3.1.2 - Promethean Recovery Group";
		StartPosition = (FormStartPosition)1;
		Rectangle rectangle = ((Screen.PrimaryScreen != null) ? Screen.PrimaryScreen.WorkingArea : new Rectangle(0, 0, 1280, 720));
		ClientSize = new Size(Math.Min(Math.Max(980, ui.S(980)), rectangle.Width - 40), Math.Min(Math.Max(700, ui.S(700)), rectangle.Height - 60));
		MinimumSize = new Size(Math.Min(880, rectangle.Width - 40), Math.Min(580, rectangle.Height - 60));
		BackColor = UiTheme.Bg;
		ForeColor = UiTheme.Text;
		Font = ui.Body;
		try
		{
			Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch
		{
		}
		Panel val = new Panel
		{
			Dock = (DockStyle)1,
			Height = Math.Max(58, ui.S(58)),
			BackColor = UiTheme.Panel,
			Padding = new Padding(14, 6, 14, 6)
		};
		Label val2 = ui.MakeLabel("SC Tools 3.1.2", muted: false, ui.Title);
		((Control)val2).Location = new Point(14, 4);
		Label val3 = ui.MakeLabel("Promethean Recovery Group", muted: true, ui.Small);
		((Control)val3).Location = new Point(18, Math.Max(34, ui.S(34)));
		lblHeaderStatus = ui.MakeLabel("", muted: false, ui.Small);
		((Control)lblHeaderStatus).ForeColor = UiTheme.Green;
		((Control)lblHeaderStatus).Anchor = (AnchorStyles)9;
		((Control)lblHeaderStatus).AutoSize = true;
		((Control)lblHeaderStatus).Location = new Point(ClientSize.Width - 280, 18);
		((Control)val).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)val2,
			(Control)val3,
			(Control)lblHeaderStatus
		});
		FlowLayoutPanel val4 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			MinimumSize = new Size(0, Math.Max(42, ui.S(42))),
			BackColor = UiTheme.Panel,
			Padding = new Padding(10, 4, 10, 6),
			WrapContents = true
		};
		Panel val5 = new Panel
		{
			Dock = (DockStyle)5,
			BackColor = UiTheme.Bg
		};
		logTab = new LogTab(ui, root);
		Action<string, string, string> log = delegate(string tag, string kind, string msg)
		{
			if (!((Control)mainForm).IsDisposed)
			{
				if (((Control)mainForm).InvokeRequired)
				{
					if (((Control)mainForm).IsHandleCreated)
					{
						try
						{
							((Control)mainForm).BeginInvoke((Action)delegate
							{
								if (!((Control)mainForm).IsDisposed)
								{
									mainForm.logTab.Add(tag, kind, msg);
								}
							});
						}
						catch
						{
						}
					}
				}
				else
				{
					mainForm.logTab.Add(tag, kind, msg);
				}
			}
		};
		Action saveSettings = delegate
		{
			ToolsConfig.SaveSettings(SettingsStore.SettingsFile(root, "launcher-settings.json"), mainForm.settings);
		};
		toolsTab = new ToolsTab(root, ui, settings, log, saveSettings);
		blueprintsTab = new BlueprintsTab(root, ui, game, settings, log, saveSettings);
		hangarTab = new HangarTab(root, ui, game, log, settings, saveSettings);
		haulingTab = new HaulingTab(root, ui, game, () => mainForm.hangarTab.CurrentOwnedRows());
		repTab = new RepTab(root, ui, game, settings, log, saveSettings);
		blueprintsTab.OpenRepContract = delegate(string contractId)
		{
			ShowTab("rep");
			return repTab.ShowMissionContract(contractId);
		};
		settingsTab = new SettingsTab(root, ui, settings, saveSettings, log);
		whatsNewTab = new WhatsNewTab(root, ui);
		creditsTab = new CreditsTab(root, ui, game);
		overlayStrip = new OverlayStripForm(ui);
		drawerHost = new DrawerHost(root, ui, game, settings);
		telemetryHost = new TelemetryHost(root, ui, log);
		toolsTab.GetTelemetryHost = () => mainForm.telemetryHost;
		telemetryHost.SoundChoice = () => mainForm.settings.ReadySound;
		telemetryHost.ProfanityFilter = () => mainForm.settings.ProfanityFilter;
		settingsTab.CheckUpdatesRequested = (Action<string> report) => mainForm.RunUpdateCheckAsync(manual: true, report);
		settingsTab.PreviewCenterAlert = kind => mainForm.telemetryHost.PreviewCenterAlert(kind);
		haulingTab.GetTelemetryHost = () => mainForm.telemetryHost;
		telemetryHost.LiveUpdated += delegate
		{
			if (((Control)mainForm).IsDisposed || !((Control)mainForm).IsHandleCreated)
			{
				return;
			}
			try
			{
				((Control)mainForm).BeginInvoke((Action)delegate
				{
					if (!((Control)mainForm).IsDisposed)
					{
						TelemetryLiveState live = mainForm.telemetryHost.Live;
						mainForm.haulingTab.OnTelemetryLive(live);
						if (mainForm.loadoutForm != null && !((Control)mainForm.loadoutForm).IsDisposed)
						{
							mainForm.loadoutForm.OnTelemetryLive(live);
						}
						mainForm.toolsTab.RefreshAntiAfkStatus(mainForm.telemetryHost);
					}
				});
			}
			catch
			{
			}
		};
		telemetryHost.StatusChanged += delegate
		{
			if (!((Control)mainForm).IsDisposed && ((Control)mainForm).IsHandleCreated)
			{
				((Control)mainForm).BeginInvoke((Action)delegate
				{
					if (!((Control)mainForm).IsDisposed)
					{
						mainForm.toolsTab.RefreshTelemetryCard(mainForm.telemetryHost);
					}
				});
			}
		};
		settingsTab.HotkeysSaved = delegate
		{
			mainForm.telemetryHost.ReloadHotkey();
			mainForm.drawerHost.ReloadSettings();
		};
		toolsTab.OpenHaulingManager = OpenHaulingManager;
		toolsTab.OpenSuggestAHaul = OpenSuggestAHaul;
		toolsTab.ToggleDrawer = delegate
		{
			mainForm.drawerHost.Toggle();
		};
		toolsTab.SetDrawerEnabledRequested = delegate(bool on)
		{
			mainForm.drawerHost.SetEnabled(on);
		};
		toolsTab.SetDrawerEnabled(drawerHost.IsEnabled);
		drawerHost.EnabledChanged = delegate(bool on)
		{
			if (!((Control)mainForm).IsDisposed)
			{
				if (((Control)mainForm).InvokeRequired)
				{
					if (((Control)mainForm).IsHandleCreated)
					{
						try
						{
							((Control)mainForm).BeginInvoke((Action)delegate
							{
								if (!((Control)mainForm).IsDisposed)
								{
									mainForm.toolsTab.SetDrawerEnabled(on);
								}
							});
						}
						catch
						{
						}
					}
				}
				else
				{
					mainForm.toolsTab.SetDrawerEnabled(on);
				}
			}
		};
		layoutPreview = new LayoutPreviewHost(root, settings, log);
		toolsTab.TogglePreview = delegate
		{
			mainForm.layoutPreview.Toggle();
			mainForm.toolsTab.SetPreviewOpen(mainForm.layoutPreview.IsOpen);
		};
		layoutPreview.Closed += delegate
		{
			mainForm.toolsTab.SetPreviewOpen(on: false);
		};
		drawerHost.Log = log;
		drawerHost.OpenHaulingManager = OpenHaulingManager;
		drawerHost.GetTelemetryLive = () => mainForm.telemetryHost?.Live;
		drawerHost.StartToolById = delegate(string id)
		{
			if (!mainForm.toolsTab.IsRunning(id))
			{
				mainForm.toolsTab.StartTool(id);
			}
		};
		drawerHost.IsToolRunning = (string id) => mainForm.toolsTab.IsRunning(id);
		hangarTab.OpenLoadoutPlanner = OpenLoadoutPlanner;
		hangarTab.ToggleLoadoutStrip = delegate(bool on)
		{
			mainForm.ApplySavedOverlayStrip(on);
		};
		(string, string, int, Control)[] array = new(string, string, int, Control)[9]
		{
			("tools", "Tools", 84, (Control)(object)toolsTab),
			("blueprints", "Blueprints", 104, (Control)(object)blueprintsTab),
			("hangar", "Hangar", 90, (Control)(object)hangarTab),
			("hauling", "Hauling", 92, (Control)(object)haulingTab),
			("rep", "Rep", 76, (Control)(object)repTab),
			("log", "Log", 72, (Control)(object)logTab),
			("settings", "Settings", 94, (Control)(object)settingsTab),
			("whatsnew", "What's New", 112, (Control)(object)whatsNewTab),
			("credits", "Credits", 86, (Control)(object)creditsTab)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string, int, Control) tuple = array[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			int item3 = tuple.Item3;
			Control item4 = tuple.Item4;
			Button val6 = ui.MakeButton(item2, primary: false, item3, 34);
			((Control)val6).Font = ui.Tab;
			Size size = TextRenderer.MeasureText(item2, ui.Tab, new Size(int.MaxValue, int.MaxValue), (TextFormatFlags)268435456);
			((Control)val6).Width = Math.Max(ui.S(item3), size.Width + ui.S(26));
			((Control)val6).Height = Math.Max(ui.S(34), size.Height + ui.S(12));
			((Control)val6).Margin = new Padding(0, 0, 5, 2);
			string key = item;
			((Control)val6).Click += delegate
			{
				mainForm.ShowTab(key);
			};
			tabBtns[item] = val6;
			tabPages[item] = item4;
			item4.Dock = (DockStyle)5;
			item4.Visible = false;
			((Control)val4).Controls.Add((Control)(object)val6);
			((Control)val5).Controls.Add(item4);
		}
		Controls.Add((Control)(object)val5);
		Controls.Add((Control)(object)val4);
		Controls.Add((Control)(object)val);
		tray = new NotifyIcon
		{
			Text = "SC Tools 3.1.2",
			Icon = (Icon ?? SystemIcons.Application),
			Visible = true
		};
		ContextMenuStrip val7 = new ContextMenuStrip();
		((ToolStrip)val7).Items.Add("Open SC Tools", (Image)null, (EventHandler)delegate
		{
			mainForm.RestoreFromTray();
		});
		((ToolStrip)val7).Items.Add("Hauling manager", (Image)null, (EventHandler)delegate
		{
			mainForm.OpenHaulingManager();
		});
		((ToolStrip)val7).Items.Add("Suggest a haul", (Image)null, (EventHandler)delegate
		{
			mainForm.OpenSuggestAHaul();
		});
		((ToolStrip)val7).Items.Add("Loadout planner", (Image)null, (EventHandler)delegate
		{
			mainForm.OpenLoadoutPlanner();
		});
		((ToolStrip)val7).Items.Add("Toggle side drawer", (Image)null, (EventHandler)delegate
		{
			mainForm.drawerHost.Toggle();
		});
		((ToolStrip)val7).Items.Add("Toggle telemetry bar", (Image)null, (EventHandler)delegate
		{
			mainForm.telemetryHost.ToggleVisible();
		});
		((ToolStrip)val7).Items.Add((ToolStripItem)new ToolStripSeparator());
		((ToolStrip)val7).Items.Add("Exit", (Image)null, (EventHandler)delegate
		{
			mainForm.reallyClosing = true;
			((Form)mainForm).Close();
		});
		tray.ContextMenuStrip = val7;
		tray.DoubleClick += delegate
		{
			mainForm.RestoreFromTray();
		};
		Resize += delegate
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Invalid comparison between Unknown and I4
			if ((int)((Form)mainForm).WindowState == 1 && mainForm.settings.MinimizeToTray)
			{
				((Control)mainForm).Hide();
			}
		};
		FormClosing += (FormClosingEventHandler)delegate(object? s, FormClosingEventArgs e)
		{
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Invalid comparison between Unknown and I4
			if (!mainForm.reallyClosing && mainForm.settings.MinimizeToTray && (int)e.CloseReason == 3)
			{
				((CancelEventArgs)(object)e).Cancel = true;
				((Control)mainForm).Hide();
			}
			else
			{
				Timer obj2 = mainForm.tickTimer;
				if (obj2 != null)
				{
					obj2.Stop();
				}
				mainForm.toolsTab.StopAllTools("launcher closed");
				mainForm.telemetryHost?.Dispose();
				mainForm.drawerHost?.Dispose();
				mainForm.layoutPreview?.Dispose();
				((Component)(object)mainForm.overlayStrip)?.Dispose();
				mainForm.tray.Visible = false;
				((Component)(object)mainForm.tray).Dispose();
				mainForm.ui.Dispose();
			}
		};
		ShowTab("tools");
		log("Launcher", "info", "SC Tools 3.1.2 ready. Folder: " + root);
		tickTimer = new Timer
		{
			Interval = 1000
		};
		tickTimer.Tick += delegate
		{
			mainForm.OnTick();
		};
		tickTimer.Start();
		Shown += delegate
		{
			mainForm.toolsTab.RefreshTelemetryCard(mainForm.telemetryHost);
			mainForm.MaybeShowWhatsNew();
			try
			{
				mainForm.ApplySavedOverlayStrip(null);
			}
			catch (Exception ex)
			{
				log("Launcher", "warn", "Could not restore the top overlay strip: " + ex.Message);
			}
			if (mainForm.settings.AutoCheckUpdates)
			{
				mainForm.RunUpdateCheckAsync(manual: false, null);
			}
		};
	}

	private async Task RunUpdateCheckAsync(bool manual, Action<string> reportStatus)
	{
		DataUpdateResult dataUpdateResult = await Updater.CheckAndApplyDataUpdatesAsync(root);
		if (IsDisposed)
		{
			return;
		}
		string dataNote = "";
		if (dataUpdateResult.Status == UpdateCheckStatus.UpdateAvailable && dataUpdateResult.UpdatedFiles.Count > 0)
		{
			game.Reload();
			hangarTab.ReloadData();
			blueprintsTab.ReloadData();
			haulingTab.ReloadData();
			repTab.OnDataReloaded();
			dataNote = dataUpdateResult.Message;
			logTab.Add("Updates", "info", dataUpdateResult.Message);
			((Control)lblHeaderStatus).Text = "Data updated";
			((Control)lblHeaderStatus).Location = new Point(Math.Max(220, ClientSize.Width - ((Control)lblHeaderStatus).Width - 18), 18);
		}
		else if (manual)
		{
			dataNote = dataUpdateResult.Message;
		}
		AppUpdateCheckResult appUpdateCheckResult = await Updater.CheckAppUpdateAsync("3.1.2");
		if (IsDisposed)
		{
			return;
		}
		if (appUpdateCheckResult.Status == UpdateCheckStatus.UpdateAvailable && appUpdateCheckResult.Info != null)
		{
			string obj = appUpdateCheckResult.Message + ((dataNote != "") ? ("  |  " + dataNote) : "");
			reportStatus?.Invoke(obj);
			logTab.Add("Updates", "info", appUpdateCheckResult.Message);
			UpdateDialog updateDialog = new UpdateDialog(root, ui, appUpdateCheckResult.Info);
			try
			{
				if ((int)((Form)updateDialog).ShowDialog((IWin32Window)(object)this) == 1)
				{
					reallyClosing = true;
					Close();
				}
				return;
			}
			finally
			{
				((IDisposable)(object)updateDialog)?.Dispose();
			}
		}
		if (manual)
		{
			string text = appUpdateCheckResult.Message;
			if (dataNote != "")
			{
				text = text + "  " + dataNote;
			}
			reportStatus?.Invoke(text);
			logTab.Add("Updates", "info", text);
		}
		else if (appUpdateCheckResult.Status == UpdateCheckStatus.OfflineOrError || appUpdateCheckResult.Status == UpdateCheckStatus.NotFound)
		{
			logTab.Add("Updates", "info", "Startup update check skipped: " + appUpdateCheckResult.Message);
		}
	}

	private void OpenHaulingManager()
	{
		RestoreFromTray();
		ShowTab("hauling");
		haulingTab.ShowSub("manager");
	}

	private void OpenSuggestAHaul()
	{
		RestoreFromTray();
		ShowTab("hauling");
		haulingTab.ShowSub("suggest");
	}

	private void OpenLoadoutPlanner()
	{
		if (loadoutForm == null || ((Control)loadoutForm).IsDisposed)
		{
			loadoutForm = new LoadoutForm(root, ui, game, hangarTab.CurrentOwnedRows(), delegate(Loadout.StripData sd, string mon, bool vis)
			{
				overlayStrip.UpdateStrip(sd, mon, vis);
			});
		}
		loadoutForm.GetLiveTelemetry = () => telemetryHost.Live;
		loadoutForm.OnTelemetryLive(telemetryHost.Live);
		((Form)loadoutForm).Show((IWin32Window)(object)this);
		((Control)loadoutForm).BringToFront();
	}

	private void ApplySavedOverlayStrip(bool? overrideShow)
	{
		Loadout.StripSettings stripSettings = Loadout.ReadStripSettings(SettingsStore.SettingsFile(root, "loadout-overlay.json"));
		if (!(overrideShow ?? stripSettings.Show) || !stripSettings.Last.HasValue)
		{
			overlayStrip.UpdateStrip(null, stripSettings.Monitor, visible: false);
			return;
		}
		LoadoutState loadoutState = Loadout.RestorePreset(game.LoadoutPlan, stripSettings.Last);
		if (loadoutState == null)
		{
			overlayStrip.UpdateStrip(null, stripSettings.Monitor, visible: false);
		}
		else
		{
			overlayStrip.UpdateStrip(Loadout.GetStripData(loadoutState, game.Quality, J.Str(stripSettings.Last.Value, "name")), stripSettings.Monitor, visible: true);
		}
	}

	public void ShowTab(string id)
	{
		foreach (KeyValuePair<string, Control> tabPage in tabPages)
		{
			tabPage.Value.Visible = tabPage.Key == id;
		}
		foreach (KeyValuePair<string, Button> tabBtn in tabBtns)
		{
			ui.SetTabActive(tabBtn.Value, tabBtn.Key == id);
		}
	}

	private void RestoreFromTray()
	{
		Show();
		WindowState = (FormWindowState)0;
		Activate();
	}

	private void MaybeShowWhatsNew()
	{
		if (string.Equals(settings.LastSeenVersion, ToolsConfig.AppVersion, StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		ShowTab("whatsnew");
		settings.LastSeenVersion = ToolsConfig.AppVersion;
		ToolsConfig.SaveSettings(SettingsStore.SettingsFile(root, "launcher-settings.json"), settings);
	}

	private void OnTick()
	{
		toolsTab.PollRunners();
		string processName = GameProcess.NormalizeName(settings.GameProcessName);
		bool flag = false;
		try
		{
			flag = Process.GetProcessesByName(processName).Length != 0;
		}
		catch
		{
		}
		toolsTab.SetGameStatus(flag);
		drawerHost.SetGameRunning(flag);
		string text = watcher.Step(flag, DateTime.UtcNow);
		if (text == "started" && settings.StartToolsWhenGameLaunches)
		{
			toolsTab.StartAutoTools();
		}
		else if (text == "stopped")
		{
			if (settings.StopToolsWhenGameCloses)
			{
				toolsTab.StopAllTools("Star Citizen closed");
			}
			if (settings.ScanLogsWhenGameCloses)
			{
				blueprintsTab.RunLogScan(full: false);
			}
		}
	}
}
