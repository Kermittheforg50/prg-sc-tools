using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Windows.Forms;
using System.Windows.Forms.Layout;
using ScTools.Core;

namespace ScTools.App;

public sealed class LoadoutForm : Form
{
	private sealed class PipHit
	{
		public Rectangle Rect;

		public string Cat;

		public int SlotIndex = -1;

		public int Delta;

		public bool IsPowerToggle;

		public int TargetPips;
	}

	private readonly string root;

	private readonly UiTheme ui;

	private readonly GameData game;

	private readonly Action<Loadout.StripData, string, bool> updateStrip;

	private readonly List<Loadout.ShipChoice> shipChoices;

	private readonly List<JsonElement> allModules;

	private LoadoutState state;

	private string currentPresetName = "";

	private bool loadingUi;

	private bool swapApplyPending;

	private bool shipChangePending;

	private List<string> loadedSwapLabels = new List<string>();

	private readonly ComboBox cShip;

	private readonly ComboBox cPresets;

	private readonly ComboBox cSwap;

	private readonly ComboBox cStripMon;

	private readonly Button bShields;

	private readonly Button bQuantum;

	private readonly Label lPower;

	private readonly Label lCooling;

	private readonly Label lLife;

	private readonly Panel pipPanel;

	private readonly Panel modHost;

	private readonly Panel qualHost;

	private readonly FlowLayoutPanel modFlow;

	private readonly FlowLayoutPanel qualFlow;

	private readonly ListBox slotList;

	private readonly TextBox tPartInfo;

	private readonly CheckBox chkStrip;

	public Func<TelemetryLiveState> GetLiveTelemetry;

	private Button bCurrentShip;

	private CheckBox chkAutoShip;

	private string lastAutoLoadoutKey = "";

	private List<JsonElement> currentSwaps = new List<JsonElement>();

	private List<string> presetRawList = new List<string>();

	private readonly List<PipHit> pipHits = new List<PipHit>();

	private bool loadoutSplitPlaced;

	public LoadoutForm(string root, UiTheme ui, GameData game, List<HangarRow> hangarRows, Action<Loadout.StripData, string, bool> updateStrip)
	{
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Expected O, but got Unknown
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Expected O, but got Unknown
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Expected O, but got Unknown
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Expected O, but got Unknown
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Expected O, but got Unknown
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0309: Unknown result type (might be due to invalid IL or missing references)
		//IL_0407: Unknown result type (might be due to invalid IL or missing references)
		//IL_040c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0413: Unknown result type (might be due to invalid IL or missing references)
		//IL_041a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0421: Unknown result type (might be due to invalid IL or missing references)
		//IL_0428: Unknown result type (might be due to invalid IL or missing references)
		//IL_0433: Unknown result type (might be due to invalid IL or missing references)
		//IL_0435: Unknown result type (might be due to invalid IL or missing references)
		//IL_0441: Expected O, but got Unknown
		//IL_0482: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_060e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0613: Unknown result type (might be due to invalid IL or missing references)
		//IL_061a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0621: Unknown result type (might be due to invalid IL or missing references)
		//IL_0628: Unknown result type (might be due to invalid IL or missing references)
		//IL_062f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0636: Unknown result type (might be due to invalid IL or missing references)
		//IL_0641: Unknown result type (might be due to invalid IL or missing references)
		//IL_0648: Unknown result type (might be due to invalid IL or missing references)
		//IL_0654: Expected O, but got Unknown
		//IL_0676: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0706: Unknown result type (might be due to invalid IL or missing references)
		//IL_070b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0712: Unknown result type (might be due to invalid IL or missing references)
		//IL_072d: Unknown result type (might be due to invalid IL or missing references)
		//IL_073d: Expected O, but got Unknown
		//IL_074a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0754: Expected O, but got Unknown
		//IL_0761: Unknown result type (might be due to invalid IL or missing references)
		//IL_076b: Expected O, but got Unknown
		//IL_0799: Unknown result type (might be due to invalid IL or missing references)
		//IL_079e: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_07bc: Expected O, but got Unknown
		//IL_0835: Unknown result type (might be due to invalid IL or missing references)
		//IL_083a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0841: Unknown result type (might be due to invalid IL or missing references)
		//IL_084c: Unknown result type (might be due to invalid IL or missing references)
		//IL_084e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0858: Unknown result type (might be due to invalid IL or missing references)
		//IL_085f: Unknown result type (might be due to invalid IL or missing references)
		//IL_086b: Expected O, but got Unknown
		//IL_087c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0886: Expected O, but got Unknown
		//IL_0893: Unknown result type (might be due to invalid IL or missing references)
		//IL_089d: Expected O, but got Unknown
		//IL_08aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b4: Expected O, but got Unknown
		//IL_08c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_08cb: Expected O, but got Unknown
		//IL_08dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_08e7: Expected O, but got Unknown
		//IL_08e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_08f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_08fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0906: Unknown result type (might be due to invalid IL or missing references)
		//IL_090d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0914: Unknown result type (might be due to invalid IL or missing references)
		//IL_0919: Unknown result type (might be due to invalid IL or missing references)
		//IL_0925: Expected O, but got Unknown
		//IL_092d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0937: Expected O, but got Unknown
		//IL_0945: Unknown result type (might be due to invalid IL or missing references)
		//IL_094f: Expected O, but got Unknown
		//IL_096d: Unknown result type (might be due to invalid IL or missing references)
		//IL_09e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_09eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_09f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_09f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a00: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a07: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a0e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a1e: Expected O, but got Unknown
		//IL_0a1f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a24: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a2b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a32: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a39: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a44: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a4b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a4d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a5c: Expected O, but got Unknown
		//IL_0a73: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a78: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a7f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a86: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a8d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a94: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a9b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aab: Expected O, but got Unknown
		//IL_0aac: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ab1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ab8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0abf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ac6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ad1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ad8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0add: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aec: Expected O, but got Unknown
		//IL_0b23: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b96: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ba0: Expected O, but got Unknown
		this.root = root;
		this.ui = ui;
		this.game = game;
		this.updateStrip = updateStrip;
		shipChoices = Loadout.ShipChoices(game.LoadoutPlan, hangarRows);
		allModules = Loadout.ModuleList(game.LoadoutPlan);
		Text = "Loadout planner";
		StartPosition = (FormStartPosition)4;
		ClientSize = new Size(1160, 740);
		MinimumSize = new Size(1000, 660);
		BackColor = UiTheme.Bg;
		ForeColor = UiTheme.Text;
		Font = ui.Body;
		TableLayoutPanel val = new TableLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			BackColor = UiTheme.Panel,
			Padding = new Padding(10, 8, 10, 8),
			ColumnCount = 1,
			RowCount = 2
		};
		val.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		FlowLayoutPanel val2 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			WrapContents = true,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 0, 0, 4)
		};
		Label val3 = ui.MakeLabel("Ship:");
		((Control)val3).Margin = new Padding(0, 7, 6, 2);
		cShip = ui.MakeComboBox();
		((Control)cShip).Width = ui.S(250);
		((Control)cShip).Margin = new Padding(0, 3, 10, 2);
		MakeSearchable(cShip);
		foreach (Loadout.ShipChoice shipChoice in shipChoices)
		{
			cShip.Items.Add((object)shipChoice.Label);
		}
		cShip.SelectedIndexChanged += delegate
		{
			if (loadingUi || shipChangePending || ((ListControl)cShip).SelectedIndex < 0)
			{
				return;
			}
			int shipIndex = ((ListControl)cShip).SelectedIndex;
			shipChangePending = true;
			BeginInvoke((Action)delegate
			{
				shipChangePending = false;
				if (((Control)this).IsDisposed || loadingUi || shipIndex < 0 || shipIndex >= shipChoices.Count)
				{
					return;
				}
				SelectShip(shipChoices[shipIndex].Key);
			});
		};
		bShields = ui.MakeButton("SCM mode", primary: true, 108, 28);
		((Control)bShields).Click += delegate
		{
			if (state != null)
			{
				Loadout.SetMode(state, "shields");
				RefreshAll();
			}
		};
		bQuantum = ui.MakeButton("NAV mode", primary: false, 108, 28);
		((Control)bQuantum).Click += delegate
		{
			if (state != null)
			{
				Loadout.SetMode(state, "quantum");
				RefreshAll();
			}
		};
		Label val4 = ui.MakeLabel("Preset:");
		((Control)val4).Margin = new Padding(8, 7, 6, 2);
		cPresets = ui.MakeComboBox();
		((Control)cPresets).Width = ui.S(165);
		((Control)cPresets).Margin = new Padding(0, 3, 6, 2);
		Button val5 = ui.MakeButton("Load", primary: false, 60, 28);
		((Control)val5).Click += delegate
		{
			LoadSelectedPreset();
		};
		Button val6 = ui.MakeButton("Save...", primary: true, 68, 28);
		((Control)val6).Click += delegate
		{
			SaveCurrentPreset();
		};
		Button val7 = ui.MakeButton("Del", primary: false, 48, 28);
		((Control)val7).Click += delegate
		{
			DeleteSelectedPreset();
		};
		bCurrentShip = ui.MakeButton("Current Ship", primary: false, 108, 28);
		((Control)bCurrentShip).Click += delegate
		{
			ApplyLiveShip(announce: true);
		};
		Button bAutoAlloc = ui.MakeButton("Auto-allocate", primary: false, 118, 28);
		((Control)bAutoAlloc).Click += delegate
		{
			if (state != null)
			{
				Loadout.AutoAllocate(state);
				RefreshAll();
			}
		};
		Button bResetStock = ui.MakeButton("Reset to Stock", primary: false, 122, 28);
		((Control)bResetStock).Click += delegate
		{
			if (state != null)
			{
				Loadout.ResetToStock(game.LoadoutPlan, state);
				RefreshAll();
			}
		};
		((Control)val2).Controls.AddRange((Control[])(object)new Control[12]
		{
			(Control)val3,
			(Control)cShip,
			(Control)bShields,
			(Control)bQuantum,
			(Control)val4,
			(Control)cPresets,
			(Control)val5,
			(Control)val6,
			(Control)val7,
			(Control)bCurrentShip,
			(Control)bAutoAlloc,
			(Control)bResetStock
		});
		FlowLayoutPanel val8 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			WrapContents = true,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0)
		};
		Loadout.StripSettings stripSettings = Loadout.ReadStripSettings(SettingsStore.SettingsFile(root, "loadout-overlay.json"));
		chkStrip = ui.MakeCheck("Show top cooling & life-support overlay strip", stripSettings.Show);
		((ButtonBase)chkStrip).UseMnemonic = false;
		((Control)chkStrip).Margin = new Padding(0, 6, 18, 2);
		chkStrip.CheckedChanged += delegate
		{
			PushStrip();
		};
		Label val9 = ui.MakeLabel("Monitor:");
		((Control)val9).Margin = new Padding(0, 7, 6, 2);
		cStripMon = ui.MakeComboBox();
		((Control)cStripMon).Width = ui.S(140);
		((Control)cStripMon).Margin = new Padding(0, 3, 18, 2);
		cStripMon.Items.Add((object)"game");
		for (int i = 0; i < Screen.AllScreens.Length; i++)
		{
			cStripMon.Items.Add((object)i.ToString());
		}
		int num = cStripMon.Items.IndexOf((object)stripSettings.Monitor);
		((ListControl)cStripMon).SelectedIndex = ((num >= 0) ? num : 0);
		cStripMon.SelectedIndexChanged += delegate
		{
			PushStrip();
		};
		chkAutoShip = ui.MakeCheck("Auto-sync ship & power with Live Telemetry", isChecked: true);
		chkAutoShip.CheckedChanged += delegate
		{
			if (chkAutoShip.Checked)
			{
				lastAutoLoadoutKey = "";
				OnTelemetryLive(GetLiveTelemetry?.Invoke());
			}
		};
		((Control)chkAutoShip).Margin = new Padding(0, 6, 0, 2);
		((Control)val8).Controls.AddRange((Control[])(object)new Control[4]
		{
			(Control)chkStrip,
			(Control)val9,
			(Control)cStripMon,
			(Control)chkAutoShip
		});
		val.Controls.Add((Control)(object)val2, 0, 0);
		val.Controls.Add((Control)(object)val8, 0, 1);
		FlowLayoutPanel val10 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.PanelHi,
			Padding = new Padding(12, 6, 12, 6)
		};
		lPower = ui.MakeLabel("Power:", muted: false, ui.Bold);
		((Control)lPower).Margin = new Padding(0, 1, 0, 2);
		lCooling = ui.MakeLabel("Cooling:", muted: false, ui.Bold);
		((Control)lCooling).Margin = new Padding(0, 1, 0, 2);
		lLife = ui.MakeLabel("Life support:", muted: false, ui.Bold);
		((Control)lLife).Margin = new Padding(0, 1, 0, 1);
		((Control)val10).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)lPower,
			(Control)lCooling,
			(Control)lLife
		});
		pipPanel = new Panel
		{
			Dock = (DockStyle)1,
			Height = Math.Max(286, ui.S(286)),
			BackColor = UiTheme.LogBg,
			AutoScroll = true
		};
		((Control)pipPanel).Paint += (PaintEventHandler)delegate(object? s, PaintEventArgs e)
		{
			PaintPips(e.Graphics);
		};
		((Control)pipPanel).MouseClick += (MouseEventHandler)delegate(object? s, MouseEventArgs e)
		{
			PipClick(e.Location);
		};
		typeof(Panel).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(pipPanel, true);
		((Control)pipPanel).Resize += delegate
		{
			UpdatePipScroll();
		};
		SplitContainer split = new SplitContainer
		{
			Dock = (DockStyle)5,
			Orientation = (Orientation)1,
			BackColor = UiTheme.Bg
		};
		((Control)split).HandleCreated += delegate
		{
			ApplyLoadoutSplit(split);
		};
		((Control)split).SizeChanged += delegate
		{
			if (!loadoutSplitPlaced)
			{
				ApplyLoadoutSplit(split);
			}
		};
		slotList = ui.MakeListBox();
		((Control)slotList).Dock = (DockStyle)5;
		slotList.SelectedIndexChanged += delegate
		{
			RefreshSlotPanel();
		};
		((Control)split.Panel1).Controls.Add((Control)(object)slotList);
		TableLayoutPanel right = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			BackColor = UiTheme.Bg,
			Padding = new Padding(8),
			ColumnCount = 1,
			RowCount = 4
		};
		right.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		right.RowStyles.Add(new RowStyle((SizeType)0));
		right.RowStyles.Add(new RowStyle((SizeType)0));
		right.RowStyles.Add(new RowStyle((SizeType)0));
		right.RowStyles.Add(new RowStyle((SizeType)2, 100f));
		TableLayoutPanel val11 = new TableLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			BackColor = UiTheme.Bg,
			ColumnCount = 2,
			RowCount = 1,
			Margin = new Padding(0, 0, 0, 6)
		};
		val11.ColumnStyles.Add(new ColumnStyle((SizeType)0));
		val11.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		Label val12 = ui.MakeLabel("Swap to:");
		((Control)val12).Anchor = (AnchorStyles)4;
		((Control)val12).Margin = new Padding(0, 6, 6, 0);
		val11.Controls.Add((Control)(object)val12, 0, 0);
		cSwap = ui.MakeComboBox();
		((Control)cSwap).Dock = (DockStyle)5;
		cSwap.DropDownWidth = 520;
		MakeSearchable(cSwap);
		cSwap.SelectedIndexChanged += delegate
		{
			if (loadingUi || swapApplyPending)
			{
				return;
			}
			swapApplyPending = true;
			BeginInvoke((Action)delegate
			{
				swapApplyPending = false;
				if (!((Control)this).IsDisposed)
				{
					ApplySwap();
				}
			});
		};
		val11.Controls.Add((Control)(object)cSwap, 1, 0);
		modFlow = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.Bg
		};
		modHost = new Panel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			BackColor = UiTheme.Bg,
			AutoScroll = true,
			Margin = new Padding(0)
		};
		((Control)modHost).Controls.Add((Control)(object)modFlow);
		qualFlow = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.Bg
		};
		qualHost = new Panel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			BackColor = UiTheme.Bg,
			AutoScroll = true,
			Margin = new Padding(0, 0, 0, 6)
		};
		((Control)qualHost).Controls.Add((Control)(object)qualFlow);
		tPartInfo = ui.MakeTextBox(multiline: true, readOnly: true);
		((Control)tPartInfo).Dock = (DockStyle)5;
		((Control)tPartInfo).Margin = new Padding(0);
		right.Controls.Add((Control)(object)val11, 0, 0);
		right.Controls.Add((Control)(object)modHost, 0, 1);
		right.Controls.Add((Control)(object)qualHost, 0, 2);
		right.Controls.Add((Control)(object)tPartInfo, 0, 3);
		((Control)right).Layout += (LayoutEventHandler)delegate
		{
			if (((ArrangedElementCollection)((Control)qualFlow).Controls).Count == 0)
			{
				if (((Control)qualHost).Height != 0)
				{
					((Control)qualHost).Height = 0;
				}
			}
			else
			{
				int val13 = Math.Max(90, (int)((double)((Control)right).ClientSize.Height * 0.45));
				Size preferredSize = ((Control)qualFlow).PreferredSize;
				int num3 = preferredSize.Height + 2 + ((preferredSize.Width > ((Control)qualHost).ClientSize.Width) ? SystemInformation.HorizontalScrollBarHeight : 0);
				int num4 = Math.Min(num3, val13);
				if (((Control)qualHost).AutoSize && num4 < num3)
				{
					((Control)qualHost).AutoSize = false;
				}
				if (!((Control)qualHost).AutoSize && num4 >= num3)
				{
					((Control)qualHost).AutoSize = true;
				}
				if (!((Control)qualHost).AutoSize && ((Control)qualHost).Height != num4)
				{
					((Control)qualHost).Height = num4;
				}
			}
		};
		((Control)split.Panel2).Controls.Add((Control)(object)right);
		Controls.Add((Control)(object)split);
		Controls.Add((Control)(object)pipPanel);
		Controls.Add((Control)(object)val10);
		Controls.Add((Control)(object)val);
		ReloadPresets();
		if (shipChoices.Count > 0)
		{
			loadingUi = true;
			int num2 = shipChoices.FindIndex((Loadout.ShipChoice x) => x.Key == "argo_mole");
			((ListControl)cShip).SelectedIndex = ((num2 >= 0) ? num2 : 0);
			loadingUi = false;
			SelectShip(shipChoices[((ListControl)cShip).SelectedIndex].Key);
		}
	}

	private static Color LevelCol(string lvl)
	{
		if (!(lvl == "red"))
		{
			if (!(lvl == "amber"))
			{
				return UiTheme.Green;
			}
			return UiTheme.Amber;
		}
		return UiTheme.Red;
	}

	private static int Sc(int v, float scale)
	{
		return (int)Math.Round((float)v * scale);
	}

	private void PaintPips(Graphics g)
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Expected O, but got Unknown
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Expected O, but got Unknown
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Expected O, but got Unknown
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Expected O, but got Unknown
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Expected O, but got Unknown
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Expected O, but got Unknown
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Expected O, but got Unknown
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Expected O, but got Unknown
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Expected O, but got Unknown
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Expected O, but got Unknown
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Expected O, but got Unknown
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Expected O, but got Unknown
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Expected O, but got Unknown
		pipHits.Clear();
		g.Clear(UiTheme.LogBg);
		if (state == null)
		{
			return;
		}
		float scale = g.DpiX / 96f * ((float)ui.TextScale / 100f);
		g.TranslateTransform(pipPanel.AutoScrollPosition.X, pipPanel.AutoScrollPosition.Y);
		List<LoadoutCategory> list = Loadout.DisplayColumns(state);
		SolidBrush val = new SolidBrush(UiTheme.Text);
		try
		{
			SolidBrush val2 = new SolidBrush(UiTheme.Muted);
			try
			{
				SolidBrush val3 = new SolidBrush(UiTheme.Accent);
				try
				{
					SolidBrush val4 = new SolidBrush(UiTheme.Green);
					try
					{
						SolidBrush val5 = new SolidBrush(UiTheme.Red);
						try
						{
							SolidBrush val6 = new SolidBrush(UiTheme.Gray);
							try
							{
								SolidBrush val7 = new SolidBrush(Color.FromArgb(40, 20, 20));
								try
								{
									SolidBrush val8 = new SolidBrush(Color.FromArgb(20, 40, 27));
									try
									{
										Pen val9 = new Pen(Color.FromArgb(74, 83, 96));
										try
										{
											Pen val10 = new Pen(Color.FromArgb(46, 52, 62));
											try
											{
												Pen val11 = new Pen(UiTheme.Accent);
												try
												{
													Pen val12 = new Pen(UiTheme.Green);
													try
													{
														Pen val13 = new Pen(UiTheme.Red);
														try
														{
															Readouts readouts = Loadout.GetReadouts(state, game.Quality);
															g.DrawString("Power pips - " + Fmt.Pips(readouts.Power.Used) + " of " + Fmt.Pips(readouts.Power.Avail) + " in use. Click a pip bar to set pips, or ON/OFF to power a system down.", ui.Small, (Brush)(object)val, (float)Sc(8, scale), (float)Sc(6, scale));
															int coolPct = (readouts.Cooling.Avail > 0.0) ? (int)Math.Round(100.0 * readouts.Cooling.Used / readouts.Cooling.Avail) : 0;
															coolPct = Math.Max(0, Math.Min(100, coolPct));
															int barX = Sc(8, scale);
															int barY = Sc(22, scale);
															int barW = Math.Max(80, pipPanel.ClientSize.Width - Sc(16, scale));
															g.DrawRectangle(val9, barX, barY, barW, Sc(10, scale));
															g.FillRectangle((Brush)(object)((coolPct >= 100) ? val5 : ((coolPct >= 85) ? val3 : val4)), barX + 1, barY + 1, Math.Max(0, (int)((barW - 1) * coolPct / 100.0)), Math.Max(1, Sc(10, scale) - 1));
															g.DrawString("Cooling " + coolPct + "%", ui.Small, (Brush)(object)val2, (float)(barX + barW - Sc(78, scale)), (float)Sc(6, scale));
															if (list.Count == 0)
															{
																g.DrawString("This ship has no parts with power pips in the data.", ui.Small, (Brush)(object)val2, (float)Sc(8, scale), (float)Sc(34, scale));
																return;
															}
															int height = ((Control)pipPanel).ClientSize.Height;
															int num = PipColumnWidth(scale, list.Count);
															int num2 = Sc(68, scale);
															int num3 = Sc(24, scale);
															int num4 = Sc(24, scale);
															int num5 = Math.Max(36, height - num2 - Sc(26, scale) - num3 - num4 - Sc(14, scale));
															for (int i = 0; i < list.Count; i++)
															{
																LoadoutCategory loadoutCategory = list[i];
																int num6 = Sc(8, scale) + i * num;
																int num7 = Math.Max(2, num - Sc(16, scale));
																g.DrawString(loadoutCategory.Name, ui.Small, (Brush)(object)((loadoutCategory.PoweredOff || loadoutCategory.ModeDisabled) ? val2 : val), (float)(num6 + Sc(8, scale)), (float)Sc(46, scale));
																if (loadoutCategory.ModeDisabled)
																{
																	g.DrawString("off in mode", ui.Small, (Brush)(object)val2, (float)(num6 + Sc(8, scale)), (float)(num2 + Sc(4, scale)));
																	continue;
																}
																bool flag = loadoutCategory.Name == "Weapons";
																int num8 = Math.Max(1, (int)Math.Ceiling(loadoutCategory.Max));
																int num9 = Math.Max(3, Math.Min(Sc(16, scale), num5 / num8));
																for (int j = 0; j < num8; j++)
																{
																	int num10 = num2 + num5 - (j + 1) * num9;
																	Rectangle rectangle = new Rectangle(num6 + Sc(8, scale), num10 + 1, num7, Math.Max(1, num9 - 2));
																	if (loadoutCategory.PoweredOff)
																	{
																		g.DrawRectangle(val10, rectangle);
																	}
																	else if (flag)
																	{
																		g.DrawRectangle(val9, rectangle);
																		double num11 = Math.Max(0.0, Math.Min(1.0, loadoutCategory.Pips - (double)j));
																		if (num11 > 0.0)
																		{
																			g.FillRectangle((Brush)(object)val3, rectangle.X + 1, rectangle.Y + 1, (int)Math.Round((double)(rectangle.Width - 1) * num11), Math.Max(1, rectangle.Height - 1));
																		}
																	}
																	else if (j < (int)Math.Floor(loadoutCategory.Min + 0.0001))
																	{
																		g.FillRectangle((Brush)(object)val6, rectangle);
																	}
																	else if (j < (int)Math.Floor(loadoutCategory.Pips + 0.0001))
																	{
																		g.FillRectangle((Brush)(object)val3, rectangle);
																	}
																	else
																	{
																		g.DrawRectangle(val9, rectangle);
																	}
																	if (!flag && !loadoutCategory.PoweredOff)
																	{
																		pipHits.Add(new PipHit
																		{
																			Rect = rectangle,
																			Cat = loadoutCategory.Cat ?? loadoutCategory.Name,
																			SlotIndex = loadoutCategory.SlotIndex,
																			TargetPips = j + 1
																		});
																	}
																}
																int num12 = num2 + num5 + Sc(4, scale);
																string text = (loadoutCategory.PoweredOff ? ("0 / " + Fmt.Pips(loadoutCategory.Max)) : (Fmt.Pips(loadoutCategory.Pips) + " / " + Fmt.Pips(loadoutCategory.Max)));
																g.DrawString(text, ui.Small, (Brush)(object)(loadoutCategory.PoweredOff ? val2 : val), (float)(num6 + Sc(8, scale)), (float)num12);
																int num13 = num12 + Sc(20, scale);
																if (!flag && !loadoutCategory.PoweredOff)
																{
																	int num14 = Math.Max(2, (num7 - Sc(4, scale)) / 2);
																	int[] array = new int[2] { -1, 1 };
																	foreach (int num15 in array)
																	{
																		int num16 = num6 + Sc(8, scale) + ((num15 > 0) ? (num14 + Sc(4, scale)) : 0);
																		Rectangle rectangle2 = new Rectangle(num16, num13, num14, num3);
																		bool flag2 = loadoutCategory.SlotIndex >= 0 ? Loadout.CanStepSlot(state, loadoutCategory.SlotIndex, num15) : Loadout.CanStep(state, loadoutCategory.Name, num15);
																		g.DrawRectangle(flag2 ? val11 : val9, rectangle2);
																		string text2 = ((num15 < 0) ? "-" : "+");
																		SizeF sizeF = g.MeasureString(text2, ui.Body);
																		g.DrawString(text2, ui.Body, (Brush)(object)(flag2 ? val3 : val2), (float)num16 + (float)num14 / 2f - sizeF.Width / 2f, (float)num13 + (float)num3 / 2f - sizeF.Height / 2f);
																		pipHits.Add(new PipHit
																		{
																			Rect = rectangle2,
																			Cat = loadoutCategory.Cat ?? loadoutCategory.Name,
																			SlotIndex = loadoutCategory.SlotIndex,
																			Delta = num15
																		});
																	}
																}
																int y = num13 + num3 + Sc(4, scale);
																Rectangle rectangle3 = new Rectangle(num6 + Sc(8, scale), y, num7, num4);
																g.FillRectangle((Brush)(object)(loadoutCategory.PoweredOff ? val7 : val8), rectangle3);
																g.DrawRectangle(loadoutCategory.PoweredOff ? val13 : val12, rectangle3);
																string text3 = (loadoutCategory.PoweredOff ? "OFF" : "ON");
																SizeF sizeF2 = g.MeasureString(text3, ui.Small);
																g.DrawString(text3, ui.Small, (Brush)(object)(loadoutCategory.PoweredOff ? val5 : val4), (float)rectangle3.X + (float)rectangle3.Width / 2f - sizeF2.Width / 2f, (float)rectangle3.Y + (float)rectangle3.Height / 2f - sizeF2.Height / 2f);
																pipHits.Add(new PipHit
																{
																	Rect = rectangle3,
																	Cat = loadoutCategory.Cat ?? loadoutCategory.Name,
																	SlotIndex = loadoutCategory.SlotIndex,
																	IsPowerToggle = true
																});
															}
														}
														finally
														{
															((IDisposable)val13)?.Dispose();
														}
													}
													finally
													{
														((IDisposable)val12)?.Dispose();
													}
												}
												finally
												{
													((IDisposable)val11)?.Dispose();
												}
											}
											finally
											{
												((IDisposable)val10)?.Dispose();
											}
										}
										finally
										{
											((IDisposable)val9)?.Dispose();
										}
									}
									finally
									{
										((IDisposable)val8)?.Dispose();
									}
								}
								finally
								{
									((IDisposable)val7)?.Dispose();
								}
							}
							finally
							{
								((IDisposable)val6)?.Dispose();
							}
						}
						finally
						{
							((IDisposable)val5)?.Dispose();
						}
					}
					finally
					{
						((IDisposable)val4)?.Dispose();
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
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	private void PipClick(Point p)
	{
		if (state == null)
		{
			return;
		}
		p = new Point(p.X - pipPanel.AutoScrollPosition.X, p.Y - pipPanel.AutoScrollPosition.Y);
		foreach (PipHit pipHit in pipHits)
		{
			if (!pipHit.Rect.Contains(p))
			{
				continue;
			}
			if (pipHit.IsPowerToggle)
			{
				bool changed = pipHit.SlotIndex >= 0 ? Loadout.ToggleSplitSlot(state, pipHit.SlotIndex) : Loadout.ToggleCategoryPower(state, pipHit.Cat);
				if (changed)
				{
					RefreshAll();
				}
			}
			else if (pipHit.TargetPips > 0)
			{
				bool changed = pipHit.SlotIndex >= 0 ? Loadout.SetSlotPips(state, pipHit.SlotIndex, pipHit.TargetPips) : Loadout.SetCategoryPips(state, pipHit.Cat, pipHit.TargetPips);
				if (changed)
				{
					RefreshAll();
				}
			}
			else if (pipHit.SlotIndex >= 0 ? Loadout.StepSlotPips(state, pipHit.SlotIndex, pipHit.Delta) : Loadout.StepPips(state, pipHit.Cat, pipHit.Delta))
			{
				RefreshAll();
			}
			break;
		}
	}

	private void ApplyLoadoutSplit(SplitContainer split)
	{
		if (split == null || ((Control)split).IsDisposed || loadoutSplitPlaced)
		{
			return;
		}
		try
		{
			int num = ((Control)split).Width - split.Panel2MinSize - split.SplitterWidth;
			int num2 = Math.Max(0, split.Panel1MinSize);
			if (num >= num2 && ((Control)split).Width >= 200)
			{
				int val = Math.Max(320, (int)((double)((Control)split).Width * 0.42));
				split.SplitterDistance = Math.Max(num2, Math.Min(num, val));
				loadoutSplitPlaced = true;
			}
		}
		catch
		{
		}
	}

	public void OnTelemetryLive(TelemetryLiveState live)
	{
		if (IsDisposed || bCurrentShip == null)
		{
			return;
		}
		TelemetryShipMatch telemetryShipMatch = MatchLive(live);
		((Control)bCurrentShip).Enabled = telemetryShipMatch != null && telemetryShipMatch.LoadoutKey != "";
		if (chkAutoShip.Checked && telemetryShipMatch != null && telemetryShipMatch.LoadoutKey != "")
		{
			if (telemetryShipMatch.LoadoutKey != lastAutoLoadoutKey)
			{
				lastAutoLoadoutKey = telemetryShipMatch.LoadoutKey;
				ApplyLiveShip(announce: false, live);
			}
			else if (state != null && string.Equals(state.Key, telemetryShipMatch.LoadoutKey, StringComparison.OrdinalIgnoreCase) && live?.Frame?.Vehicle != null && TelemetryLoadoutSync.SyncPowerToggles(state, live.Frame.Vehicle))
			{
				RefreshAll();
			}
		}
	}

	private TelemetryShipMatch MatchLive(TelemetryLiveState live)
	{
		if (live == null || !live.Connected || live.Mode != TelemetryMode.Cockpit)
		{
			return null;
		}
		if (live.VehicleName == "" && live.VehicleClassName == "")
		{
			return null;
		}
		return TelemetryShipMatcher.Match(live.VehicleName, live.VehicleClassName, live.VehicleManufacturer, game.Ships, game.LoadoutPlan);
	}

	private void ApplyLiveShip(bool announce, TelemetryLiveState liveOverride = null)
	{
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		TelemetryLiveState telemetryLiveState = liveOverride ?? GetLiveTelemetry?.Invoke();
		TelemetryShipMatch i = MatchLive(telemetryLiveState);
		if (i == null || i.LoadoutKey == "")
		{
			if (announce)
			{
				MessageBox.Show((IWin32Window)(object)this, "No current ship from live telemetry. Turn on the Live Telemetry Bar (Tools) and sit in a ship's pilot seat.", "Loadout planner", (MessageBoxButtons)0, (MessageBoxIcon)64);
			}
			return;
		}
		int num = shipChoices.FindIndex((Loadout.ShipChoice x) => x.Key == i.LoadoutKey);
		if (num >= 0)
		{
			loadingUi = true;
			((ListControl)cShip).SelectedIndex = num;
			loadingUi = false;
			SelectShip(i.LoadoutKey);
			if (state != null && telemetryLiveState?.Frame?.Vehicle != null && TelemetryLoadoutSync.SyncPowerToggles(state, telemetryLiveState.Frame.Vehicle))
			{
				RefreshAll();
			}
			lastAutoLoadoutKey = i.LoadoutKey;
		}
	}

	private void SelectShip(string key)
	{
		state = Loadout.NewState(game.LoadoutPlan, key);
		currentPresetName = "";
		RefreshAll();
	}


	private int PipColumnWidth(float scale, int count)
	{
		int minCol = Sc(78, scale);
		int stableWidth = Math.Max(1, ((Control)pipPanel).Width);
		int fitCol = Math.Max(1, (stableWidth - Sc(16, scale)) / Math.Max(1, count));
		return Math.Max(minCol, Math.Min(Sc(128, scale), fitCol));
	}

	private void UpdatePipScroll()
	{
		if (pipPanel == null || ((Control)pipPanel).IsDisposed)
		{
			return;
		}
		float scale = ((Control)pipPanel).DeviceDpi / 96f * ((float)ui.TextScale / 100f);
		int count = state == null ? 0 : Loadout.DisplayColumns(state).Count;
		int contentW = count <= 0 ? 0 : Sc(16, scale) + PipColumnWidth(scale, count) * count;
		if (pipPanel.AutoScrollMinSize.Width != contentW || pipPanel.AutoScrollMinSize.Height != 0)
		{
			pipPanel.AutoScrollMinSize = new Size(contentW, 0);
		}
	}

	private void RefreshAll()
	{
		if (state == null)
		{
			return;
		}
		ui.SetTabActive(bShields, state.Mode == "shields");
		ui.SetTabActive(bQuantum, state.Mode == "quantum");
		Readouts readouts = Loadout.GetReadouts(state, game.Quality);
		((Control)lPower).Text = readouts.Power.Text;
		((Control)lPower).ForeColor = LevelCol(readouts.Power.Level);
		((Control)lCooling).Text = readouts.Cooling.Text;
		((Control)lCooling).ForeColor = LevelCol(readouts.Cooling.Level);
		((Control)lLife).Text = readouts.Life.Text;
		((Control)lLife).ForeColor = LevelCol(readouts.Life.Level);
		UpdatePipScroll();
		((Control)pipPanel).Invalidate();
		int selectedIndex = ((ListControl)slotList).SelectedIndex;
		slotList.BeginUpdate();
		slotList.Items.Clear();
		foreach (LoadoutSlot slot in state.Slots)
		{
			string value;
			string text = (Loadout.TypeLabel.TryGetValue(slot.Type, out value) ? value : slot.Type);
			slotList.Items.Add((object)("[" + text + " S" + slot.Size + "] " + Loadout.ItemName(slot.Item)));
		}
		slotList.EndUpdate();
		if (selectedIndex >= 0 && selectedIndex < slotList.Items.Count)
		{
			((ListControl)slotList).SelectedIndex = selectedIndex;
		}
		else if (slotList.Items.Count > 0)
		{
			((ListControl)slotList).SelectedIndex = 0;
		}
		else
		{
			RefreshSlotPanel();
		}
		PushStrip();
	}

	private LoadoutSlot SelectedSlot()
	{
		int selectedIndex = ((ListControl)slotList).SelectedIndex;
		if (state == null || selectedIndex < 0 || selectedIndex >= state.Slots.Count)
		{
			return null;
		}
		return state.Slots[selectedIndex];
	}

	private void RefreshSlotPanel()
	{
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Expected O, but got Unknown
		//IL_0407: Unknown result type (might be due to invalid IL or missing references)
		//IL_040c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0413: Unknown result type (might be due to invalid IL or missing references)
		//IL_0420: Expected O, but got Unknown
		//IL_0458: Unknown result type (might be due to invalid IL or missing references)
		//IL_045d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0468: Unknown result type (might be due to invalid IL or missing references)
		//IL_0478: Unknown result type (might be due to invalid IL or missing references)
		//IL_049a: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ce: Expected O, but got Unknown
		LoadoutSlot s = SelectedSlot();
		loadingUi = true;
		((Control)modFlow).Controls.Clear();
		((Control)qualFlow).Controls.Clear();
		if (s == null)
		{
			cSwap.BeginUpdate();
			cSwap.Items.Clear();
			cSwap.EndUpdate();
			currentSwaps.Clear();
			loadedSwapLabels.Clear();
			((Control)tPartInfo).Text = "";
			loadingUi = false;
			return;
		}
		currentSwaps = Loadout.SwapList(game.LoadoutPlan, s);
		List<string> swapLabels = new List<string> { "(empty)" };
		foreach (JsonElement swap in currentSwaps)
		{
			swapLabels.Add(Loadout.ItemName(swap));
		}
		bool sameSwaps = swapLabels.Count == loadedSwapLabels.Count && swapLabels.SequenceEqual(loadedSwapLabels);
		if (!sameSwaps)
		{
			cSwap.BeginUpdate();
			cSwap.Items.Clear();
			foreach (string label in swapLabels)
			{
				cSwap.Items.Add((object)label);
			}
			cSwap.EndUpdate();
			loadedSwapLabels = swapLabels;
		}
		int selectedIndex = 0;
		string text = (s.Item.HasValue ? J.Str(s.Item.Value, "u") : "");
		for (int i = 0; i < currentSwaps.Count; i++)
		{
			if (text != "" && J.Str(currentSwaps[i], "u") == text)
			{
				selectedIndex = i + 1;
			}
		}
		((ListControl)cSwap).SelectedIndex = selectedIndex;
		if (s.Type == "Cooler" || s.Type == "PowerPlant")
		{
			Button toggle = ui.MakeButton(s.Enabled ? "Turn OFF" : "Turn ON", primary: s.Enabled, 110, 28);
			int slotIndex = s.N;
			((Control)toggle).Click += delegate
			{
				if (s.Type == "PowerPlant" ? Loadout.SetSlotEnabled(state, slotIndex, !s.Enabled) : Loadout.ToggleSplitSlot(state, slotIndex))
				{
					RefreshAll();
				}
			};
			((Control)modFlow).Controls.Add((Control)(object)ui.MakeLabel(s.Type == "Cooler" ? "This cooler:" : "This power plant:"));
			((Control)modFlow).Controls.Add((Control)(object)toggle);
		}
		if (s.Type == "WeaponMining")
		{
			Button miningToggle = ui.MakeButton(s.Enabled && !Loadout.IsCategoryPoweredOff(state, "Mining") ? "Turn OFF" : "Turn ON", primary: s.Enabled, 110, 28);
			int miningIndex = s.N;
			((Control)miningToggle).Click += delegate
			{
				if (Loadout.ToggleSplitSlot(state, miningIndex))
				{
					RefreshAll();
				}
			};
			((Control)modFlow).Controls.Add((Control)(object)ui.MakeLabel("This mining head:"));
			((Control)modFlow).Controls.Add((Control)(object)miningToggle);
		}
		if (s.Type == "WeaponMining" && s.Modules.Count > 0)
		{
			for (int j = 0; j < s.Modules.Count; j++)
			{
				int modIdx = j;
				FlowLayoutPanel val = new FlowLayoutPanel
				{
					AutoSize = true,
					BackColor = UiTheme.Bg
				};
				((Control)val).Controls.Add((Control)(object)ui.MakeLabel("Module " + (j + 1) + ":"));
				ComboBox cm = ui.MakeComboBox();
				((Control)cm).Width = 280;
				cm.Items.Add((object)"(empty)");
				int selectedIndex2 = 0;
				string text2 = (s.Modules[j].HasValue ? J.Str(s.Modules[j].Value, "u") : "");
				for (int k = 0; k < allModules.Count; k++)
				{
					cm.Items.Add((object)Loadout.ModuleName(allModules[k]));
					if (text2 != "" && J.Str(allModules[k], "u") == text2)
					{
						selectedIndex2 = k + 1;
					}
				}
				((ListControl)cm).SelectedIndex = selectedIndex2;
				cm.SelectedIndexChanged += delegate
				{
					if (!loadingUi)
					{
						JsonElement? item = ((((ListControl)cm).SelectedIndex > 0) ? new JsonElement?(allModules[((ListControl)cm).SelectedIndex - 1]) : null);
						Loadout.SetModule(state, s.N, modIdx, item);
						RefreshPartInfoText(s);
					}
				};
				((Control)val).Controls.Add((Control)(object)cm);
				((Control)modFlow).Controls.Add((Control)(object)val);
			}
		}
		QualityRows qualityRows = Loadout.QualityRowsFor(game.Quality, s);
		if (qualityRows.Status == "ok" && qualityRows.Rows.Count > 0)
		{
			((Control)qualFlow).Controls.Add((Control)(object)ui.MakeLabel("Crafting quality (1 - 1000, default 500):", muted: false, ui.Bold));
			foreach (QualityRow row in qualityRows.Rows)
			{
				FlowLayoutPanel val2 = new FlowLayoutPanel
				{
					AutoSize = true,
					BackColor = UiTheme.Bg
				};
				((Control)val2).Controls.Add((Control)(object)ui.MakeLabel(row.Slot + " (" + row.Input + "):"));
				NumericUpDown num = new NumericUpDown
				{
					Minimum = 1m,
					Maximum = 1000m,
					Value = Math.Max(1, Math.Min(1000, row.Value)),
					Width = 72,
					BackColor = UiTheme.PanelHi,
					ForeColor = UiTheme.Text,
					Font = ui.Body
				};
				string slotKey = row.Slot;
				num.ValueChanged += delegate
				{
					if (!loadingUi)
					{
						s.Quality[slotKey] = (int)num.Value;
						RefreshAll();
					}
				};
				((Control)val2).Controls.Add((Control)(object)num);
				if (row.Effects.Count > 0)
				{
					((Control)val2).Controls.Add((Control)(object)ui.MakeLabel(string.Join(", ", row.Effects.Select((QualityEffect e) => e.Text)), muted: true, ui.Small));
				}
				((Control)qualFlow).Controls.Add((Control)(object)val2);
			}
		}
		loadingUi = false;
		RefreshPartInfoText(s);
	}

	private void RefreshPartInfoText(LoadoutSlot s)
	{
		Dictionary<string, double> mults = Loadout.QualityMults(game.Quality, s);
		List<string> list = Loadout.ItemLines(s.Item, mults);
		if (s.Type == "WeaponMining")
		{
			list.Add("");
			list.AddRange(Loadout.MiningLines(s));
		}
		((Control)tPartInfo).Text = string.Join(Environment.NewLine, list);
	}

	private void ApplySwap()
	{
		if (!loadingUi)
		{
			LoadoutSlot loadoutSlot = SelectedSlot();
			if (loadoutSlot != null)
			{
				JsonElement? item = ((((ListControl)cSwap).SelectedIndex > 0) ? new JsonElement?(currentSwaps[((ListControl)cSwap).SelectedIndex - 1]) : null);
				Loadout.SetItem(state, loadoutSlot.N, item);
				RefreshAll();
			}
		}
	}

	private void ReloadPresets()
	{
		JsonDocument doc;
		List<JsonElement> list = Loadout.ReadPresets(SettingsStore.SettingsFile(root, "loadout-presets.json"), out doc);
		presetRawList = list.Select((JsonElement x) => x.GetRawText()).ToList();
		cPresets.Items.Clear();
		foreach (JsonElement item in list)
		{
			cPresets.Items.Add((object)(J.Str(item, "name") + " (" + J.Str(item, "ship") + ")"));
		}
		doc?.Dispose();
	}

	private void SaveCurrentPreset()
	{
		if (state != null)
		{
			string text = ui.Prompt((IWin32Window)(object)this, "Save loadout preset", "Preset name for " + state.Name + ":", currentPresetName);
			if (!string.IsNullOrWhiteSpace(text))
			{
				currentPresetName = text.Trim();
				presetRawList = Loadout.SetPresetList(presetRawList, Loadout.ToPresetJson(state, currentPresetName));
				Loadout.SavePresets(SettingsStore.SettingsFile(root, "loadout-presets.json"), presetRawList);
				ReloadPresets();
				PushStrip();
			}
		}
	}

	private void LoadSelectedPreset()
	{
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		int selectedIndex = ((ListControl)cPresets).SelectedIndex;
		if (selectedIndex < 0 || selectedIndex >= presetRawList.Count)
		{
			return;
		}
		using JsonDocument jsonDocument = J.ParseText(presetRawList[selectedIndex]);
		LoadoutState loadoutState = Loadout.RestorePreset(game.LoadoutPlan, jsonDocument.RootElement);
		if (loadoutState == null)
		{
			MessageBox.Show((IWin32Window)(object)this, "Could not restore preset.", "Loadout planner");
			return;
		}
		state = loadoutState;
		currentPresetName = J.Str(jsonDocument.RootElement, "name");
		loadingUi = true;
		int num = shipChoices.FindIndex((Loadout.ShipChoice x) => x.Key == state.Key);
		if (num >= 0)
		{
			((ListControl)cShip).SelectedIndex = num;
		}
		loadingUi = false;
		RefreshAll();
	}

	private void DeleteSelectedPreset()
	{
		int selectedIndex = ((ListControl)cPresets).SelectedIndex;
		if (selectedIndex >= 0 && selectedIndex < presetRawList.Count)
		{
			presetRawList.RemoveAt(selectedIndex);
			Loadout.SavePresets(SettingsStore.SettingsFile(root, "loadout-presets.json"), presetRawList);
			ReloadPresets();
		}
	}

	private void PushStrip()
	{
		if (state != null)
		{
			string text = cStripMon.SelectedItem?.ToString() ?? "game";
			string lastJson = Loadout.ToPresetJson(state, currentPresetName);
			Loadout.SaveStripSettings(SettingsStore.SettingsFile(root, "loadout-overlay.json"), chkStrip.Checked, text, lastJson);
			Loadout.StripData stripData = Loadout.GetStripData(state, game.Quality, currentPresetName);
			updateStrip?.Invoke(stripData, text, chkStrip.Checked);
		}
	}

	private static void MakeSearchable(ComboBox cb)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Expected O, but got Unknown
		cb.DropDownStyle = (ComboBoxStyle)1;
		cb.AutoCompleteMode = (AutoCompleteMode)3;
		cb.AutoCompleteSource = (AutoCompleteSource)256;
		EventHandler commit = delegate
		{
			string text = (((Control)cb).Text ?? "").Trim();
			if (!(text == ""))
			{
				int num = cb.FindStringExact(text);
				if (num < 0)
				{
					for (int i = 0; i < cb.Items.Count; i++)
					{
						if ((cb.Items[i]?.ToString() ?? "").StartsWith(text, StringComparison.OrdinalIgnoreCase))
						{
							num = i;
							break;
						}
					}
				}
				if (num >= 0 && num != ((ListControl)cb).SelectedIndex)
				{
					((ListControl)cb).SelectedIndex = num;
				}
				else if (num < 0 && ((ListControl)cb).SelectedIndex >= 0)
				{
					((Control)cb).Text = cb.Items[((ListControl)cb).SelectedIndex]?.ToString() ?? "";
				}
			}
		};
		((Control)cb).Leave += commit;
		((Control)cb).KeyDown += (KeyEventHandler)delegate(object? s, KeyEventArgs e)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Invalid comparison between Unknown and I4
			if ((int)e.KeyCode == 13)
			{
				commit(s, (EventArgs)(object)e);
				e.Handled = true;
				e.SuppressKeyPress = true;
			}
		};
	}
}
