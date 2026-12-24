using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Media;
using System.Threading.Tasks;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class SettingsTab : Panel
{
	private readonly string root;

	private readonly UiTheme ui;

	private readonly LauncherSettings settings;

	private readonly Action saveSettings;

	private readonly Action<string, string, string> log;

	public Action HotkeysSaved;

	public Func<Action<string>, Task> CheckUpdatesRequested;

	public Action<CenterAlertKind> PreviewCenterAlert;

	public SettingsTab(string root, UiTheme ui, LauncherSettings settings, Action saveSettings, Action<string, string, string> log)
	{
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Expected O, but got Unknown
		//IL_054a: Unknown result type (might be due to invalid IL or missing references)
		//IL_054f: Unknown result type (might be due to invalid IL or missing references)
		//IL_055a: Unknown result type (might be due to invalid IL or missing references)
		//IL_056a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0577: Unknown result type (might be due to invalid IL or missing references)
		//IL_0594: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d5: Expected O, but got Unknown
		//IL_09d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_09dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_09fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a07: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a14: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a26: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a2e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a39: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a44: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a55: Expected O, but got Unknown
		//IL_0e68: Unknown result type (might be due to invalid IL or missing references)
		SettingsTab settingsTab = this;
		this.root = root;
		this.ui = ui;
		this.settings = settings;
		this.saveSettings = saveSettings;
		this.log = log;
		Dock = (DockStyle)5;
		BackColor = UiTheme.Bg;
		((ScrollableControl)this).AutoScroll = true;
		Padding = new Padding(16);
		FlowLayoutPanel val = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoScroll = true,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.Bg
		};
		((Control)val).Controls.Add((Control)(object)SectionTitle("Appearance"));
		Panel val2 = Card(104);
		Label val3 = ui.MakeLabel("App font (restart to apply):");
		((Control)val3).Location = new Point(14, 16);
		ComboBox cFont = ui.MakeComboBox();
		((Control)cFont).Location = new Point(250, 12);
		((Control)cFont).Width = 240;
		UiFontDef[] uiFonts = ToolsConfig.UiFonts;
		foreach (UiFontDef uiFontDef in uiFonts)
		{
			cFont.Items.Add((object)uiFontDef.Label);
		}
		int num = Array.FindIndex(ToolsConfig.UiFonts, (UiFontDef f) => f.Id == (settings.UiFont ?? "").ToLowerInvariant());
		((ListControl)cFont).SelectedIndex = ((num >= 0) ? num : 0);
		Label val4 = ui.MakeLabel("App UI scale (restart to apply):");
		((Control)val4).Location = new Point(14, 56);
		List<int> scalePresets = new List<int> { 85, 100, 115, 125, 140, 150 };
		int item = Math.Max(85, Math.Min(150, settings.UiTextScale));
		if (!scalePresets.Contains(item))
		{
			scalePresets.Add(item);
			scalePresets.Sort();
		}
		ComboBox cScale = ui.MakeComboBox();
		((Control)cScale).Location = new Point(250, 52);
		((Control)cScale).Width = 130;
		foreach (int item2 in scalePresets)
		{
			cScale.Items.Add((object)(item2 + "%"));
		}
		((ListControl)cScale).SelectedIndex = Math.Max(0, scalePresets.IndexOf(item));
		((Control)val2).Controls.AddRange((Control[])(object)new Control[4]
		{
			(Control)val3,
			(Control)cFont,
			(Control)val4,
			(Control)cScale
		});
		((Control)val).Controls.Add((Control)(object)val2);
		((Control)val).Controls.Add((Control)(object)SectionTitle("Updates (GitHub: Kermittheforg50/prg-sc-tools)"));
		Panel val5 = Card(106);
		CheckBox chkAutoUpd = ui.MakeCheck("Automatically check for app & UEX/Wiki data updates on startup", settings.AutoCheckUpdates);
		((Control)chkAutoUpd).Location = new Point(14, 14);
		Button bCheckUpd = ui.MakeButton("Check for updates now", primary: false, 185);
		((Control)bCheckUpd).Location = new Point(14, 50);
		Label lblUpdStatus = ui.MakeLabel("Current version: 3.0.3", muted: true, ui.Small);
		((Control)lblUpdStatus).Location = new Point(((Control)bCheckUpd).Right + 14, 58);
		((Control)lblUpdStatus).MaximumSize = new Size(560, 0);
		((Control)bCheckUpd).Click += async delegate
		{
			if (settingsTab.CheckUpdatesRequested == null)
			{
				return;
			}
			((Control)bCheckUpd).Enabled = false;
			((Control)lblUpdStatus).Text = "Checking GitHub for app & data updates...";
			try
			{
				await settingsTab.CheckUpdatesRequested(delegate(string msg)
				{
					if (!((Control)settingsTab).IsDisposed)
					{
						((Control)lblUpdStatus).Text = msg;
					}
				});
			}
			finally
			{
				if (!((Control)settingsTab).IsDisposed)
				{
					((Control)bCheckUpd).Enabled = true;
				}
			}
		};
		((Control)val5).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)chkAutoUpd,
			(Control)bCheckUpd,
			(Control)lblUpdStatus
		});
		((Control)val).Controls.Add((Control)(object)val5);
		((Control)val).Controls.Add((Control)(object)SectionTitle("Side Drawer Position"));
		DrawerSettings drawerSettings = Drawer.ReadSettings(root);
		Panel val6 = Card(104);
		Label val7 = ui.MakeLabel("Anchor side:");
		((Control)val7).Location = new Point(14, 16);
		ComboBox cDrEdge = ui.MakeComboBox();
		((Control)cDrEdge).Location = new Point(250, 12);
		((Control)cDrEdge).Width = 140;
		cDrEdge.Items.AddRange(new object[2] { "Left", "Right" });
		((ListControl)cDrEdge).SelectedIndex = (string.Equals(drawerSettings.Edge, "right", StringComparison.OrdinalIgnoreCase) ? 1 : 0);
		Label val8 = ui.MakeLabel("Vertical offset (px from top):");
		((Control)val8).Location = new Point(14, 56);
		NumericUpDown nDrOffY = new NumericUpDown
		{
			Minimum = 0m,
			Maximum = 4000m,
			Increment = 10m,
			Value = Math.Clamp(drawerSettings.OffsetY, 0, 4000),
			Location = new Point(250, 52),
			Width = 110,
			BackColor = UiTheme.PanelHi,
			ForeColor = UiTheme.Text,
			Font = ui.Body
		};
		Label val9 = ui.MakeLabel("Also adjustable live inside the Drawer's own Settings page.", muted: true, ui.Small);
		((Control)val9).Location = new Point(372, 58);
		((Control)val6).Controls.AddRange((Control[])(object)new Control[5]
		{
			(Control)val7,
			(Control)cDrEdge,
			(Control)val8,
			(Control)nDrOffY,
			(Control)val9
		});
		((Control)val).Controls.Add((Control)(object)val6);
		((Control)val).Controls.Add((Control)(object)SectionTitle("Behavior & Star Citizen"));
		Panel val10 = Card(266);
		CheckBox chkTray = ui.MakeCheck("Minimize to system tray when closed/minimized", settings.MinimizeToTray);
		((Control)chkTray).Location = new Point(14, 14);
		CheckBox chkStop = ui.MakeCheck("Stop my tools when Star Citizen closes (15s grace)", settings.StopToolsWhenGameCloses);
		((Control)chkStop).Location = new Point(14, 42);
		CheckBox chkStart = ui.MakeCheck("Start auto-start tools when Star Citizen launches", settings.StartToolsWhenGameLaunches);
		((Control)chkStart).Location = new Point(14, 70);
		CheckBox chkScan = ui.MakeCheck("Scan game logs for new blueprints when Star Citizen closes", settings.ScanLogsWhenGameCloses);
		((Control)chkScan).Location = new Point(14, 98);
		CheckBox chkProfanity = ui.MakeCheck("Profanity filter (clean HUD alert text; uncheck for spicy alerts)", settings.ProfanityFilter);
		((Control)chkProfanity).Location = new Point(14, 126);
		Label val11 = ui.MakeLabel("Game process name:");
		((Control)val11).Location = new Point(14, 162);
		TextBox tProc = ui.MakeTextBox();
		((Control)tProc).Location = new Point(210, 158);
		((Control)tProc).Width = 200;
		((Control)tProc).Text = settings.GameProcessName;
		Label val12 = ui.MakeLabel("Star Citizen LIVE folder:");
		((Control)val12).Location = new Point(14, 194);
		TextBox tFolder = ui.MakeTextBox();
		((Control)tFolder).Location = new Point(210, 190);
		((Control)tFolder).Width = 400;
		((Control)tFolder).Text = settings.GameFolder;
		Button val13 = ui.MakeButton("Browse...", primary: false, 96, 28);
		((Control)val13).Location = new Point(620, 188);
		((Control)val13).Click += delegate
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Expected O, but got Unknown
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Invalid comparison between Unknown and I4
			FolderBrowserDialog val23 = new FolderBrowserDialog();
			try
			{
				if ((int)((CommonDialog)val23).ShowDialog((IWin32Window)(object)settingsTab) == 1)
				{
					((Control)tFolder).Text = val23.SelectedPath;
				}
			}
			finally
			{
				((IDisposable)val23)?.Dispose();
			}
		};
		Label val14 = ui.MakeLabel("Account handle filter:");
		((Control)val14).Location = new Point(14, 226);
		TextBox tHandle = ui.MakeTextBox();
		((Control)tHandle).Location = new Point(210, 222);
		((Control)tHandle).Width = 200;
		((Control)tHandle).Text = settings.LogHandle;
		((Control)val10).Controls.AddRange((Control[])(object)new Control[12]
		{
			(Control)chkTray,
			(Control)chkStop,
			(Control)chkStart,
			(Control)chkScan,
			(Control)chkProfanity,
			(Control)val11,
			(Control)tProc,
			(Control)val12,
			(Control)tFolder,
			(Control)val13,
			(Control)val14,
			(Control)tHandle
		});
		((Control)val).Controls.Add((Control)(object)val10);
		((Control)val).Controls.Add((Control)(object)SectionTitle("Center-screen alert preview"));
		Panel previewCard = Card(78);
		Label previewHelp = ui.MakeLabel("Preview the live center-screen alerts on the selected telemetry monitor.", muted: true, ui.Small);
		previewHelp.Location = new Point(14, 10);
		FlowLayoutPanel previewRow = new FlowLayoutPanel
		{
			Location = new Point(10, 34),
			Size = new Size(860, 36),
			BackColor = UiTheme.Panel,
			WrapContents = false
		};
		void AddPreview(string label, CenterAlertKind kind)
		{
			Button b = ui.MakeButton(label, primary: false, 150, 28);
			b.Click += delegate
			{
				PreviewCenterAlert?.Invoke(kind);
			};
			previewRow.Controls.Add(b);
		}
		AddPreview("NO AIR", CenterAlertKind.NoAir);
		AddPreview("HELMET OFF", CenterAlertKind.HelmetOff);
		AddPreview("Hyperthermia", CenterAlertKind.Hyperthermia);
		AddPreview("Hypothermia", CenterAlertKind.Hypothermia);
		previewCard.Controls.Add(previewHelp);
		previewCard.Controls.Add(previewRow);
		((Control)val).Controls.Add((Control)(object)previewCard);
		((Control)val).Controls.Add((Control)(object)SectionTitle("Anti-AFK"));
		Panel val15 = Card(68);
		Label val16 = ui.MakeLabel("Mouse wiggle interval (seconds, 10 - 3600):");
		((Control)val16).Location = new Point(14, 22);
		int num2 = ToolsConfig.ReadAntiAfkInterval(SettingsStore.SettingsDir(root));
		NumericUpDown nAfk = new NumericUpDown
		{
			Minimum = 10m,
			Maximum = 3600m,
			Value = num2,
			Increment = 15m,
			Location = new Point(340, 18),
			Width = 96,
			BackColor = UiTheme.PanelHi,
			ForeColor = UiTheme.Text,
			Font = ui.Body
		};
		Label val17 = ui.MakeLabel("Default 240s (4 min). Saved to my-settings\\anti-afk.config.json.", muted: true, ui.Small);
		((Control)val17).Location = new Point(450, 24);
		((Control)val15).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)val16,
			(Control)nAfk,
			(Control)val17
		});
		((Control)val).Controls.Add((Control)(object)val15);
		((Control)val).Controls.Add((Control)(object)SectionTitle("Hotkeys & Sounds"));
		AppHotkeys appHotkeys = ToolsConfig.ReadAllHotkeys(root, settings);
		Panel val18 = Card(356);
		Label val19 = ui.MakeLabel("Click any box and press a key combo (Esc restores). Mining Overlay auto-reads the screen and uses no global hotkeys.", muted: true, ui.Small);
		((Control)val19).Location = new Point(14, 10);
		TextBox tDrToggle = null;
		TextBox tDrNext = null;
		TextBox tDrClick = null;
		TextBox tHaul = null;
		TextBox tTelToggle = null;
		TextBox tRefCap = null;
		TextBox tRefClrSt = null;
		TextBox tRefClrAll = null;
		TextBox tRefUndo = null;
		TextBox tRefMgr = null;
		Label lblClash = ui.MakeLabel("", muted: false, ui.Small);
		((Control)lblClash).Location = new Point(14, 258);
		((Control)lblClash).MaximumSize = new Size(810, 0);
		Action action = delegate
		{
			List<string> list2 = ToolsConfig.FindHotkeyClashes(new AppHotkeys
			{
				DrawerToggle = ((Control)tDrToggle).Text,
				DrawerNextPage = ((Control)tDrNext).Text,
				DrawerClickToggle = ((Control)tDrClick).Text,
				HaulManager = ((Control)tHaul).Text,
				RefineryCapture = ((Control)tRefCap).Text,
				RefineryClearStation = ((Control)tRefClrSt).Text,
				RefineryClearAll = ((Control)tRefClrAll).Text,
				RefineryUndo = ((Control)tRefUndo).Text,
				RefineryManager = ((Control)tRefMgr).Text,
				TelemetryToggle = ((Control)tTelToggle).Text
			});
			if (list2.Count > 0)
			{
				((Control)lblClash).ForeColor = UiTheme.Red;
				((Control)lblClash).Text = "Hotkey clash: " + string.Join("  |  ", list2);
			}
			else
			{
				((Control)lblClash).ForeColor = UiTheme.Green;
				((Control)lblClash).Text = "No hotkey clashes detected.";
			}
		};
		tDrToggle = AddHotkeyRow(val18, "Side Drawer toggle:", appHotkeys.DrawerToggle, 14, 38, action);
		tDrNext = AddHotkeyRow(val18, "Side Drawer next page:", appHotkeys.DrawerNextPage, 14, 74, action);
		tDrClick = AddHotkeyRow(val18, "Side Drawer click-through:", appHotkeys.DrawerClickToggle, 14, 110, action);
		tHaul = AddHotkeyRow(val18, "Hauling manager:", appHotkeys.HaulManager, 14, 146, action);
		tTelToggle = AddHotkeyRow(val18, "Telemetry bar toggle:", appHotkeys.TelemetryToggle, 14, 182, action);
		tRefCap = AddHotkeyRow(val18, "Refinery capture job:", appHotkeys.RefineryCapture, 430, 38, action);
		tRefClrSt = AddHotkeyRow(val18, "Refinery clear station:", appHotkeys.RefineryClearStation, 430, 74, action);
		tRefClrAll = AddHotkeyRow(val18, "Refinery clear all:", appHotkeys.RefineryClearAll, 430, 110, action);
		tRefUndo = AddHotkeyRow(val18, "Refinery undo clear:", appHotkeys.RefineryUndo, 430, 146, action);
		tRefMgr = AddHotkeyRow(val18, "Refinery job manager:", appHotkeys.RefineryManager, 430, 182, action);
		Label val20 = ui.MakeLabel("Refinery ready sound:");
		((Control)val20).Location = new Point(14, 218);
		ComboBox cSnd = ui.MakeComboBox();
		((Control)cSnd).Location = new Point(214, 214);
		((Control)cSnd).Width = 220;
		Tuple<string, string>[] bundledSounds = ToolsConfig.BundledSounds;
		foreach (Tuple<string, string> tuple in bundledSounds)
		{
			cSnd.Items.Add((object)tuple.Item2);
		}
		int num3 = Array.FindIndex(ToolsConfig.BundledSounds, (Tuple<string, string> x) => string.Equals(x.Item1, settings.ReadySound, StringComparison.OrdinalIgnoreCase));
		((ListControl)cSnd).SelectedIndex = ((num3 >= 0) ? num3 : 2);
		Button val21 = ui.MakeButton("Test sound", primary: false, 106, 28);
		((Control)val21).Location = new Point(444, 212);
		((Control)val21).Click += delegate
		{
			int selectedIndex = ((ListControl)cSnd).SelectedIndex;
			settingsTab.PlaySound(ToolsConfig.BundledSounds[(selectedIndex >= 0 && selectedIndex < ToolsConfig.BundledSounds.Length) ? selectedIndex : 2].Item1);
		};
		((Control)val18).Controls.AddRange((Control[])(object)new Control[5]
		{
			(Control)val19,
			(Control)val20,
			(Control)cSnd,
			(Control)val21,
			(Control)lblClash
		});
		action();
		((Control)val).Controls.Add((Control)(object)val18);
		Button val22 = ui.MakeButton("Save settings", primary: true, 145, 36);
		((Control)val22).Margin = new Padding(0, 10, 0, 16);
		((Control)val22).Click += delegate
		{
			//IL_0109: Unknown result type (might be due to invalid IL or missing references)
			//IL_0437: Unknown result type (might be due to invalid IL or missing references)
			AppHotkeys hk = new AppHotkeys
			{
				DrawerToggle = ((Control)tDrToggle).Text.Trim(),
				DrawerNextPage = ((Control)tDrNext).Text.Trim(),
				DrawerClickToggle = ((Control)tDrClick).Text.Trim(),
				HaulManager = ((Control)tHaul).Text.Trim(),
				RefineryCapture = ((Control)tRefCap).Text.Trim(),
				RefineryClearStation = ((Control)tRefClrSt).Text.Trim(),
				RefineryClearAll = ((Control)tRefClrAll).Text.Trim(),
				RefineryUndo = ((Control)tRefUndo).Text.Trim(),
				RefineryManager = ((Control)tRefMgr).Text.Trim()
			};
			List<string> list = ToolsConfig.FindHotkeyClashes(hk);
			if (list.Count > 0)
			{
				MessageBox.Show((IWin32Window)(object)settingsTab, "Two or more hotkeys clash:\n\n" + string.Join("\n", list) + "\n\nPick unique hotkeys before saving.", "SC Tools", (MessageBoxButtons)0, (MessageBoxIcon)48);
			}
			else
			{
				settings.UiFont = ToolsConfig.UiFonts[(((ListControl)cFont).SelectedIndex >= 0 && ((ListControl)cFont).SelectedIndex < ToolsConfig.UiFonts.Length) ? ((ListControl)cFont).SelectedIndex : 0].Id;
				settings.UiTextScale = scalePresets[(((ListControl)cScale).SelectedIndex < 0 || ((ListControl)cScale).SelectedIndex >= scalePresets.Count) ? 1 : ((ListControl)cScale).SelectedIndex];
				settings.AutoCheckUpdates = chkAutoUpd.Checked;
				settings.ProfanityFilter = chkProfanity.Checked;
				settings.MinimizeToTray = chkTray.Checked;
				settings.StopToolsWhenGameCloses = chkStop.Checked;
				settings.StartToolsWhenGameLaunches = chkStart.Checked;
				settings.ScanLogsWhenGameCloses = chkScan.Checked;
				settings.GameProcessName = ((Control)tProc).Text.Trim();
				settings.GameFolder = ((Control)tFolder).Text.Trim();
				settings.LogHandle = ((Control)tHandle).Text.Trim();
				settings.ReadySound = ToolsConfig.BundledSounds[(((ListControl)cSnd).SelectedIndex >= 0 && ((ListControl)cSnd).SelectedIndex < ToolsConfig.BundledSounds.Length) ? ((ListControl)cSnd).SelectedIndex : 2].Item1;
				string path = SettingsStore.SettingsFile(root, "drawer.config.json");
				string defaultsPath = Path.Combine(root, "tools", "drawer", "config.default.json");
				Drawer.SaveChangedKey(path, defaultsPath, "edge", (((ListControl)cDrEdge).SelectedIndex == 1) ? "right" : "left");
				Drawer.SaveChangedKey(path, defaultsPath, "offsetY", (int)nDrOffY.Value);
				ToolsConfig.SaveAllHotkeys(root, settings, hk);
				settingsTab.HotkeysSaved?.Invoke();
				ToolsConfig.SaveAntiAfkInterval(SettingsStore.SettingsDir(root), (int)nAfk.Value);
				saveSettings();
				log("Launcher", "info", "Settings saved (hotkeys, Anti-AFK interval " + (int)nAfk.Value + "s, launcher options).");
				MessageBox.Show((IWin32Window)(object)settingsTab, "Settings saved. Font, text size, and tool hotkey changes take effect the next time you restart SC Tools or the affected tool.", "SC Tools", (MessageBoxButtons)0, (MessageBoxIcon)64);
			}
		};
		((Control)val).Controls.Add((Control)(object)val22);
		Controls.Add((Control)(object)val);
	}

	private TextBox AddHotkeyRow(Panel parent, string label, string initial, int x, int y, Action onChanged)
	{
		Label val = ui.MakeLabel(label);
		((Control)val).Location = new Point(x, y + 4);
		TextBox val2 = MakeHotkeyBox(initial, onChanged);
		((Control)val2).Location = new Point(x + 200, y);
		((Control)val2).Width = 170;
		((Control)parent).Controls.Add((Control)(object)val);
		((Control)parent).Controls.Add((Control)(object)val2);
		return val2;
	}

	private Label SectionTitle(string t)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		Label obj = ui.MakeLabel(t, muted: false, ui.Name12);
		((Control)obj).Margin = new Padding(0, 8, 0, 6);
		return obj;
	}

	private Panel Card(int h)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Expected O, but got Unknown
		return new Panel
		{
			Width = 840,
			Height = h,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 0, 0, 8)
		};
	}

	private TextBox MakeHotkeyBox(string initial, Action onChanged)
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Expected O, but got Unknown
		TextBox tb = ui.MakeTextBox(multiline: false, readOnly: true);
		((Control)tb).Text = initial ?? "";
		string orig = ((Control)tb).Text;
		((Control)tb).KeyDown += (KeyEventHandler)delegate(object? s, KeyEventArgs e)
		{
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_000f: Invalid comparison between Unknown and I4
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Invalid comparison between Unknown and I4
			//IL_003e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0045: Invalid comparison between Unknown and I4
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_004f: Invalid comparison between Unknown and I4
			//IL_0093: Unknown result type (might be due to invalid IL or missing references)
			//IL_0098: Unknown result type (might be due to invalid IL or missing references)
			e.SuppressKeyPress = true;
			if ((int)e.KeyCode == 27)
			{
				((Control)tb).Text = orig;
				onChanged?.Invoke();
			}
			else if ((int)e.KeyCode != 17 && (int)e.KeyCode != 16 && (int)e.KeyCode != 18)
			{
				List<string> list = new List<string>();
				if (e.Control)
				{
					list.Add("Ctrl");
				}
				if (e.Alt)
				{
					list.Add("Alt");
				}
				if (e.Shift)
				{
					list.Add("Shift");
				}
				Keys keyCode = e.KeyCode;
				list.Add(keyCode.ToString());
				((Control)tb).Text = string.Join("+", list);
				orig = ((Control)tb).Text;
				onChanged?.Invoke();
			}
		};
		return tb;
	}

	private void PlaySound(string value)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected O, but got Unknown
		try
		{
			if (string.IsNullOrEmpty(value))
			{
				return;
			}
			if (value == "system")
			{
				SystemSounds.Asterisk.Play();
				return;
			}
			string text = Path.Combine(root, "tools", "refinery-timer", value.Replace('\\', Path.DirectorySeparatorChar));
			if (File.Exists(text))
			{
				SoundPlayer val = new SoundPlayer(text);
				try
				{
					val.Play();
					return;
				}
				finally
				{
					((IDisposable)val)?.Dispose();
				}
			}
			SystemSounds.Asterisk.Play();
		}
		catch (Exception ex)
		{
			log("Launcher", "warn", "Sound test failed: " + ex.Message);
		}
	}
}
