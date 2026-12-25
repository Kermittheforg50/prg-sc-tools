using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class HaulingTab : Panel
{
	private readonly string root;

	private readonly UiTheme ui;

	private readonly GameData game;

	private readonly Func<List<HangarRow>> getHangarRows;

	private readonly Dictionary<string, Button> subBtns = new Dictionary<string, Button>();

	private readonly Dictionary<string, Panel> subPanels = new Dictionary<string, Panel>();

	private List<HaulLoad> loads;

	private bool suppressCheck;

	private CheckedListBox loadList;

	private Label lblTotals;

	private TextBox tCom;

	private TextBox tScu;

	private TextBox tDest;

	private TextBox tPaid;

	private TextBox tSell;

	private TextBox tOrigin;

	private TextBox tAutoLoad;

	private TextBox tAutoUnload;

	private AutocompletePopup acCom;

	private AutocompletePopup acDest;

	private AutocompletePopup acOrigin;

	private List<string> allCommodities;

	private List<string> allDestinations;

	private List<HaulShips.Choice> shipChoices = new List<HaulShips.Choice>();

	private List<TradeTerminal> startTerms = new List<TradeTerminal>();

	private TextBox tCapital;

	private TextBox tShipSearch;

	private TextBox tCustomScu;

	private TextBox tStartSearch;

	private TextBox tOut;

	private AutocompletePopup acShip;

	private AutocompletePopup acStart;

	private ComboBox cLegs;

	private CheckBox chkAutoLoad;

	private int selectedStartId;

	private List<Trade.HaulPlan> lastPlans = new List<Trade.HaulPlan>();

	private double lastPlanCapital;

	private int lastPlanScu;

	private ListBox planList;

	private ListBox savedList;

	private CheckedListBox legList;

	private Label lblRunInfo;

	private TextBox tLegLoad;

	private TextBox tLegUnload;

	private List<SavedHaulRun> savedRuns = new List<SavedHaulRun>();

	private SavedHaulRun activeRun;

	private bool suppressLegCheck;

	public Func<TelemetryHost> GetTelemetryHost;

	private Panel liveBar;

	private Label lblLive;

	private CheckBox chkLiveLoc;

	private CheckBox chkLiveShip;

	private Button bHereDest;

	private Button bHereStart;

	private Button bCurShip;

	private TelemetryLocationMatch liveLoc;

	private TelemetryShipMatch liveShip;

	private string lastAutoShipKey = "";

	private string lastAutoLocKey = "";

	private string lastAppliedStartLabel = "";

	private string lastAppliedShipLabel = "";

	private bool applyingLive;

	public HaulingTab(string root, UiTheme ui, GameData game, Func<List<HangarRow>> getHangarRows)
	{
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Expected O, but got Unknown
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Expected O, but got Unknown
		this.root = root;
		this.ui = ui;
		this.game = game;
		this.getHangarRows = getHangarRows;
		loads = Hauling.ReadHauling(SettingsStore.SettingsFile(root, "hauling.json"), out var skipped);
		allCommodities = Hauling.Commodities(game.UexPrices);
		allDestinations = Hauling.Destinations(game.UexPrices);
		startTerms = game.Trade?.BuyTerminals ?? new List<TradeTerminal>();
		Dock = (DockStyle)5;
		BackColor = UiTheme.Bg;
		Padding = new Padding(12);
		FlowLayoutPanel val = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			Height = 40,
			BackColor = UiTheme.Bg
		};
		Panel val2 = new Panel
		{
			Dock = (DockStyle)5,
			BackColor = UiTheme.Bg
		};
		(string, string)[] array = new(string, string)[2]
		{
			("manager", "Hauling manager"),
			("suggest", "Suggest a haul")
		};
		for (skipped = 0; skipped < array.Length; skipped++)
		{
			(string, string) tuple = array[skipped];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			Button val3 = ui.MakeButton(item2, primary: false, 150);
			string key = item;
			((Control)val3).Click += delegate
			{
				ShowSub(key);
			};
			subBtns[item] = val3;
			((Control)val).Controls.Add((Control)(object)val3);
		}
		liveBar = BuildLiveBar();
		subPanels["manager"] = BuildManager();
		subPanels["suggest"] = BuildSuggest();
		foreach (Panel value in subPanels.Values)
		{
			((Control)value).Dock = (DockStyle)5;
			((Control)value).Visible = false;
			((Control)val2).Controls.Add((Control)(object)value);
		}
		Controls.Add((Control)(object)val2);
		Controls.Add((Control)(object)liveBar);
		Controls.Add((Control)(object)val);
		ShowSub("manager");
	}

	public void ReloadData()
	{
		allCommodities = Hauling.Commodities(game.UexPrices);
		allDestinations = Hauling.Destinations(game.UexPrices);
		startTerms = game.Trade?.BuyTerminals ?? new List<TradeTerminal>();
		RefreshLoads();
	}

	private Panel BuildLiveBar()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Expected O, but got Unknown
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Expected O, but got Unknown
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Expected O, but got Unknown
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Expected O, but got Unknown
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Expected O, but got Unknown
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		TableLayoutPanel val = new TableLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			BackColor = UiTheme.Panel,
			Padding = new Padding(10, 6, 10, 6),
			ColumnCount = 1,
			RowCount = 2
		};
		val.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		lblLive = ui.MakeLabel("Live telemetry: off — turn on the Live Telemetry Bar in Tools to use Here / Current Ship.", muted: true, ui.Small);
		lblLive.AutoEllipsis = true;
		((Control)lblLive).Dock = (DockStyle)1;
		((Control)lblLive).Margin = new Padding(0, 0, 0, 6);
		FlowLayoutPanel val2 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			WrapContents = true,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0)
		};
		bHereDest = ui.MakeButton("Here → Destination", primary: false, 156, 30);
		((Control)bHereDest).Click += delegate
		{
			ApplyHereDestination(announce: true);
		};
		bHereStart = ui.MakeButton("Here → Start", primary: false, 124, 30);
		((Control)bHereStart).Click += delegate
		{
			ApplyHereStart(announce: true);
		};
		chkLiveLoc = ui.MakeCheck("Auto-sync location");
		((Control)chkLiveLoc).Margin = new Padding(6, 7, 14, 2);
		chkLiveLoc.CheckedChanged += delegate
		{
			SaveLiveToggles();
		};
		bCurShip = ui.MakeButton("Current Ship", primary: false, 120, 30);
		((Control)bCurShip).Click += delegate
		{
			ApplyCurrentShip(announce: true);
		};
		chkLiveShip = ui.MakeCheck("Auto ship", isChecked: true);
		((Control)chkLiveShip).Margin = new Padding(6, 7, 0, 2);
		chkLiveShip.CheckedChanged += delegate
		{
			SaveLiveToggles();
		};
		TelemetryFeatureSettings telemetryFeatureSettings = TelemetryFeatureSettings.Read(root);
		chkLiveLoc.Checked = telemetryFeatureSettings.HaulingAutoLocation;
		chkLiveShip.Checked = telemetryFeatureSettings.HaulingAutoShip;
		((Control)val2).Controls.AddRange((Control[])(object)new Control[5]
		{
			(Control)bHereDest,
			(Control)bHereStart,
			(Control)chkLiveLoc,
			(Control)bCurShip,
			(Control)chkLiveShip
		});
		val.Controls.Add((Control)(object)lblLive, 0, 0);
		val.Controls.Add((Control)(object)val2, 0, 1);
		return (Panel)(object)val;
	}

	private void LayoutLiveBar()
	{
		int num = ((Control)liveBar).ClientSize.Width - 10;
		((Control)chkLiveShip).Location = new Point(num - ((Control)chkLiveShip).Width, 10);
		((Control)bCurShip).Location = new Point(((Control)chkLiveShip).Left - ((Control)bCurShip).Width - 6, 6);
	}

	private void SaveLiveToggles()
	{
		if (!applyingLive)
		{
			TelemetryFeatureSettings telemetryFeatureSettings = TelemetryFeatureSettings.Read(root);
			telemetryFeatureSettings.HaulingAutoLocation = chkLiveLoc.Checked;
			telemetryFeatureSettings.HaulingAutoShip = chkLiveShip.Checked;
			TelemetryFeatureSettings.Save(root, telemetryFeatureSettings);
			lastAutoLocKey = "";
			GetTelemetryHost?.Invoke()?.ReloadFeatures();
		}
	}

	public void OnTelemetryLive(TelemetryLiveState live)
	{
		if (liveBar == null || IsDisposed)
		{
			return;
		}
		bool flag = live?.Connected ?? false;
		liveLoc = (flag ? TelemetryLocationMatcher.Match(live.LocationHierarchy, game.Trade, game.UexPrices) : null);
		liveShip = ((flag && live.Mode == TelemetryMode.Cockpit && (live.VehicleName != "" || live.VehicleClassName != "")) ? TelemetryShipMatcher.Match(live.VehicleName, live.VehicleClassName, live.VehicleManufacturer, game.Ships, game.LoadoutPlan) : null);
		string text;
		if (!flag)
		{
			text = "Live telemetry: offline";
		}
		else
		{
			string text2 = ((live.LocationHierarchy.Count > 0) ? string.Join(" › ", live.LocationHierarchy) : "location unknown");
			text = "Live: " + text2;
			if (liveLoc != null && liveLoc.Found)
			{
				text += ((liveLoc.MatchedName == live.LocationText) ? "  (Here)" : ("  (Nearby: " + liveLoc.MatchedName + ")"));
			}
			else if (liveLoc != null && live.LocationHierarchy.Count > 0)
			{
				text += "  (no UEX terminal here)";
			}
			if (liveShip != null && liveShip.Found)
			{
				text = text + "  ·  Ship: " + liveShip.CatalogName;
			}
		}
		if (((Control)lblLive).Text != text)
		{
			((Control)lblLive).Text = text;
		}
		((Control)lblLive).ForeColor = (flag ? UiTheme.Green : UiTheme.Muted);
		bool flag2 = liveLoc != null && liveLoc.Found;
		((Control)bHereDest).Enabled = flag2 && liveLoc.HaulDestination != "";
		((Control)bHereStart).Enabled = flag2 && liveLoc.TradeTerminalId != 0;
		((Control)bCurShip).Enabled = liveShip != null && liveShip.Found;
		if (chkLiveLoc.Checked && flag2)
		{
			string text3 = liveLoc.MatchedName + "|" + liveLoc.TradeTerminalId + "|" + liveLoc.HaulDestination;
			if (text3 != lastAutoLocKey)
			{
				lastAutoLocKey = text3;
				ApplyHereDestination(announce: false);
				ApplyHereStart(announce: false);
			}
		}
		if (chkLiveShip.Checked && liveShip != null && liveShip.Found)
		{
			string text4 = Names.Key(liveShip.CatalogName);
			if (text4 != lastAutoShipKey)
			{
				lastAutoShipKey = text4;
				ApplyCurrentShip(announce: false);
			}
		}
	}

	private void ApplyHereDestination(bool announce)
	{
		if (liveLoc != null && liveLoc.Found && !(liveLoc.HaulDestination == ""))
		{
			acDest?.SetTextSilently(liveLoc.HaulDestination);
		}
	}

	private void ApplyHereStart(bool announce)
	{
		if (liveLoc == null || !liveLoc.Found || liveLoc.TradeTerminalId == 0 || tStartSearch == null)
		{
			return;
		}
		applyingLive = true;
		try
		{
			acStart?.SetTextSilently(liveLoc.TradeTerminalLabel);
			selectedStartId = liveLoc.TradeTerminalId;
			lastAppliedStartLabel = liveLoc.TradeTerminalLabel;
		}
		finally
		{
			applyingLive = false;
		}
	}

	private void ApplyCurrentShip(bool announce)
	{
		if (liveShip == null || !liveShip.Found || tShipSearch == null)
		{
			return;
		}
		HaulShips.Choice choice = shipChoices.FirstOrDefault((HaulShips.Choice s) => string.Equals(s.Name, liveShip.CatalogName, StringComparison.OrdinalIgnoreCase));
		applyingLive = true;
		try
		{
			if (choice != null)
			{
				acShip?.SetTextSilently(choice.Label);
				((Control)tCustomScu).Text = choice.Cargo.ToString(CultureInfo.InvariantCulture);
			}
			else if (liveShip.Cargo > 0)
			{
				acShip?.SetTextSilently(liveShip.CatalogName);
				((Control)tCustomScu).Text = liveShip.Cargo.ToString(CultureInfo.InvariantCulture);
			}
			lastAppliedShipLabel = ((Control)tShipSearch).Text;
		}
		finally
		{
			applyingLive = false;
		}
	}

	public void ShowSub(string id)
	{
		acCom?.Hide();
		acDest?.Hide();
		acShip?.Hide();
		acStart?.Hide();
		foreach (KeyValuePair<string, Panel> subPanel in subPanels)
		{
			((Control)subPanel.Value).Visible = subPanel.Key == id;
		}
		foreach (KeyValuePair<string, Button> subBtn in subBtns)
		{
			ui.SetTabActive(subBtn.Value, subBtn.Key == id);
		}
		if (id == "manager")
		{
			loads = Hauling.ReadHauling(SettingsStore.SettingsFile(root, "hauling.json"), out var _);
			RefreshLoads();
		}
		else if (id == "suggest")
		{
			shipChoices = HaulShips.Choices(game.Ships, (getHangarRows != null) ? getHangarRows() : new List<HangarRow>());
		}
	}

	private Panel BuildManager()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected O, but got Unknown
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Expected O, but got Unknown
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Expected O, but got Unknown
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Expected O, but got Unknown
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Expected O, but got Unknown
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Expected O, but got Unknown
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Expected O, but got Unknown
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_020a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0254: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02de: Unknown result type (might be due to invalid IL or missing references)
		//IL_0302: Unknown result type (might be due to invalid IL or missing references)
		//IL_0335: Unknown result type (might be due to invalid IL or missing references)
		//IL_037f: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0409: Unknown result type (might be due to invalid IL or missing references)
		//IL_0413: Unknown result type (might be due to invalid IL or missing references)
		//IL_0418: Unknown result type (might be due to invalid IL or missing references)
		//IL_041f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0426: Unknown result type (might be due to invalid IL or missing references)
		//IL_042d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0434: Unknown result type (might be due to invalid IL or missing references)
		//IL_043f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0441: Unknown result type (might be due to invalid IL or missing references)
		//IL_044d: Expected O, but got Unknown
		//IL_0674: Unknown result type (might be due to invalid IL or missing references)
		//IL_0679: Unknown result type (might be due to invalid IL or missing references)
		//IL_0680: Unknown result type (might be due to invalid IL or missing references)
		//IL_0687: Unknown result type (might be due to invalid IL or missing references)
		//IL_0692: Unknown result type (might be due to invalid IL or missing references)
		//IL_069d: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c1: Expected O, but got Unknown
		//IL_06ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d8: Expected O, but got Unknown
		//IL_06ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0703: Unknown result type (might be due to invalid IL or missing references)
		//IL_070e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0715: Unknown result type (might be due to invalid IL or missing references)
		//IL_0721: Expected O, but got Unknown
		Panel val = new Panel
		{
			BackColor = UiTheme.Bg
		};
		TableLayoutPanel val2 = new TableLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			BackColor = UiTheme.Panel,
			Padding = new Padding(12, 10, 12, 10),
			ColumnCount = 5,
			RowCount = 5
		};
		val2.ColumnStyles.Add(new ColumnStyle((SizeType)2, 26f));
		val2.ColumnStyles.Add(new ColumnStyle((SizeType)2, 10f));
		val2.ColumnStyles.Add(new ColumnStyle((SizeType)2, 30f));
		val2.ColumnStyles.Add(new ColumnStyle((SizeType)2, 17f));
		val2.ColumnStyles.Add(new ColumnStyle((SizeType)2, 17f));
		for (int i = 0; i < 5; i++)
		{
			val2.RowStyles.Add(new RowStyle((SizeType)0));
		}
		Label val3 = ui.MakeLabel("Commodity (search):");
		((Control)val3).Margin = new Padding(0, 0, 8, 3);
		tCom = ui.MakeTextBox();
		((Control)tCom).Dock = (DockStyle)5;
		((Control)tCom).Margin = new Padding(0, 0, 8, 8);
		acCom = new AutocompletePopup(tCom, ui, () => allCommodities);
		Label val4 = ui.MakeLabel("SCU:");
		((Control)val4).Margin = new Padding(0, 0, 8, 3);
		tScu = ui.MakeTextBox();
		((Control)tScu).Dock = (DockStyle)5;
		((Control)tScu).Margin = new Padding(0, 0, 8, 8);
		Label val5 = ui.MakeLabel("Destination (search):");
		((Control)val5).Margin = new Padding(0, 0, 8, 3);
		tDest = ui.MakeTextBox();
		((Control)tDest).Dock = (DockStyle)5;
		((Control)tDest).Margin = new Padding(0, 0, 8, 8);
		acDest = new AutocompletePopup(tDest, ui, () => allDestinations);
		Label val6 = ui.MakeLabel("Paid (aUEC, opt):");
		((Control)val6).Margin = new Padding(0, 0, 8, 3);
		tPaid = ui.MakeTextBox();
		((Control)tPaid).Dock = (DockStyle)5;
		((Control)tPaid).Margin = new Padding(0, 0, 8, 8);
		Label val7 = ui.MakeLabel("Sell/SCU (opt):");
		((Control)val7).Margin = new Padding(0, 0, 0, 3);
		tSell = ui.MakeTextBox();
		((Control)tSell).Dock = (DockStyle)5;
		((Control)tSell).Margin = new Padding(0, 0, 0, 8);
		Label val8 = ui.MakeLabel("Starting point (search, opt):");
		((Control)val8).Margin = new Padding(0, 0, 8, 3);
		tOrigin = ui.MakeTextBox();
		((Control)tOrigin).Dock = (DockStyle)5;
		((Control)tOrigin).Margin = new Padding(0, 0, 8, 8);
		acOrigin = new AutocompletePopup(tOrigin, ui, () => allDestinations);
		Label val9 = ui.MakeLabel("Auto-load cost at pickup (aUEC, opt):");
		((Control)val9).Margin = new Padding(0, 0, 8, 3);
		tAutoLoad = ui.MakeTextBox();
		((Control)tAutoLoad).Dock = (DockStyle)5;
		((Control)tAutoLoad).Margin = new Padding(0, 0, 8, 8);
		Label val10 = ui.MakeLabel("Auto-unload cost at dropoff (aUEC, opt):");
		((Control)val10).Margin = new Padding(0, 0, 8, 3);
		tAutoUnload = ui.MakeTextBox();
		((Control)tAutoUnload).Dock = (DockStyle)5;
		((Control)tAutoUnload).Margin = new Padding(0, 0, 8, 8);
		FlowLayoutPanel val11 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			WrapContents = true,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0)
		};
		Button val12 = ui.MakeButton("Add load", primary: true, 105, 30);
		((Control)val12).Click += delegate
		{
			AddOrUpdateLoad(update: false);
		};
		Button val13 = ui.MakeButton("Update selected", primary: false, 136, 30);
		((Control)val13).Click += delegate
		{
			AddOrUpdateLoad(update: true);
		};
		Button val14 = ui.MakeButton("Remove", primary: false, 90, 30);
		((Control)val14).Click += delegate
		{
			RemoveSelectedLoad();
		};
		Button val15 = ui.MakeButton("Clear delivered", primary: false, 132, 30);
		((Control)val15).Click += delegate
		{
			loads.RemoveAll((HaulLoad l) => l.Delivered);
			SaveLoads();
			RefreshLoads();
		};
		((Control)val11).Controls.AddRange((Control[])(object)new Control[4]
		{
			(Control)val12,
			(Control)val13,
			(Control)val14,
			(Control)val15
		});
		val2.Controls.Add((Control)(object)val3, 0, 0);
		val2.Controls.Add((Control)(object)val4, 1, 0);
		val2.Controls.Add((Control)(object)val5, 2, 0);
		val2.Controls.Add((Control)(object)val6, 3, 0);
		val2.Controls.Add((Control)(object)val7, 4, 0);
		val2.Controls.Add((Control)(object)tCom, 0, 1);
		val2.Controls.Add((Control)(object)tScu, 1, 1);
		val2.Controls.Add((Control)(object)tDest, 2, 1);
		val2.Controls.Add((Control)(object)tPaid, 3, 1);
		val2.Controls.Add((Control)(object)tSell, 4, 1);
		val2.Controls.Add((Control)(object)val8, 0, 2);
		val2.SetColumnSpan((Control)(object)val8, 2);
		val2.Controls.Add((Control)(object)val9, 2, 2);
		val2.Controls.Add((Control)(object)val10, 3, 2);
		val2.SetColumnSpan((Control)(object)val10, 2);
		val2.Controls.Add((Control)(object)tOrigin, 0, 3);
		val2.SetColumnSpan((Control)(object)tOrigin, 2);
		val2.Controls.Add((Control)(object)tAutoLoad, 2, 3);
		val2.Controls.Add((Control)(object)tAutoUnload, 3, 3);
		val2.SetColumnSpan((Control)(object)tAutoUnload, 2);
		val2.Controls.Add((Control)(object)val11, 0, 4);
		val2.SetColumnSpan((Control)(object)val11, 5);
		loadList = new CheckedListBox
		{
			Dock = (DockStyle)5,
			CheckOnClick = true,
			BackColor = UiTheme.Bg,
			ForeColor = UiTheme.Text,
			BorderStyle = (BorderStyle)1,
			Font = ui.Body,
			IntegralHeight = false
		};
		loadList.ItemCheck += (ItemCheckEventHandler)delegate(object? s, ItemCheckEventArgs e)
		{
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Invalid comparison between Unknown and I4
			if (!suppressCheck && e.Index >= 0 && e.Index < loads.Count)
			{
				loads[e.Index].Delivered = (int)e.NewValue == 1;
				SaveLoads();
				if (IsHandleCreated && !IsDisposed)
				{
					try
					{
						BeginInvoke((Action)UpdateTotals);
						return;
					}
					catch
					{
						return;
					}
				}
				UpdateTotals();
			}
		};
		((ListBox)loadList).SelectedIndexChanged += delegate
		{
			FillEditorFromSelection();
		};
		Panel val16 = new Panel
		{
			Dock = (DockStyle)2,
			Height = 62,
			BackColor = UiTheme.Panel,
			Padding = new Padding(12, 8, 12, 8)
		};
		lblTotals = ui.MakeLabel("", muted: false, ui.Bold);
		((Control)lblTotals).Location = new Point(12, 8);
		Label val17 = ui.MakeLabel("Prices from UEX (" + (game.UexPrices?.Date ?? "unknown") + "). Check the terminal in game.", muted: true, ui.Small);
		((Control)val17).Location = new Point(12, 34);
		((Control)val16).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)lblTotals,
			(Control)val17
		});
		((Control)val).Controls.Add((Control)(object)loadList);
		((Control)val).Controls.Add((Control)(object)val2);
		((Control)val).Controls.Add((Control)(object)val16);
		RefreshLoads();
		return val;
	}

	private void SaveLoads()
	{
		SettingsStore.WriteTextSafe(SettingsStore.SettingsFile(root, "hauling.json"), Hauling.ToJson(loads));
	}

	private void AddOrUpdateLoad(bool update)
	{
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		int selectedIndex = ((ListControl)loadList).SelectedIndex;
		string id = ((update && selectedIndex >= 0 && selectedIndex < loads.Count) ? loads[selectedIndex].Id : "");
		bool delivered = update && selectedIndex >= 0 && selectedIndex < loads.Count && loads[selectedIndex].Delivered;
		string error;
		HaulLoad haulLoad = Hauling.NewLoad(((Control)tCom).Text, ((Control)tScu).Text, ((Control)tDest).Text, out error, id, delivered, ((Control)tPaid).Text, ((Control)tSell).Text, ((Control)tOrigin).Text, ((Control)tAutoLoad).Text, ((Control)tAutoUnload).Text);
		if (haulLoad == null)
		{
			MessageBox.Show((IWin32Window)(object)this, error, "Hauling manager", (MessageBoxButtons)0, (MessageBoxIcon)48);
			return;
		}
		if (update && selectedIndex >= 0 && selectedIndex < loads.Count)
		{
			loads[selectedIndex] = haulLoad;
		}
		else
		{
			loads.Add(haulLoad);
		}
		SaveLoads();
		RefreshLoads();
		if (!update)
		{
			acCom.SetTextSilently("");
			((TextBoxBase)tScu).Clear();
			((TextBoxBase)tPaid).Clear();
			((TextBoxBase)tSell).Clear();
			((TextBoxBase)tAutoLoad).Clear();
			((TextBoxBase)tAutoUnload).Clear();
		}
	}

	private void RemoveSelectedLoad()
	{
		int selectedIndex = ((ListControl)loadList).SelectedIndex;
		if (selectedIndex >= 0 && selectedIndex < loads.Count)
		{
			loads.RemoveAt(selectedIndex);
			SaveLoads();
			RefreshLoads();
		}
	}

	private void FillEditorFromSelection()
	{
		int selectedIndex = ((ListControl)loadList).SelectedIndex;
		if (selectedIndex >= 0 && selectedIndex < loads.Count)
		{
			HaulLoad haulLoad = loads[selectedIndex];
			acCom.SetTextSilently(haulLoad.Commodity);
			((Control)tScu).Text = haulLoad.Scu.ToString(CultureInfo.InvariantCulture);
			acDest.SetTextSilently(haulLoad.Destination);
			acOrigin.SetTextSilently(haulLoad.Origin ?? "");
			((Control)tAutoLoad).Text = (haulLoad.AutoLoadCost.HasValue ? haulLoad.AutoLoadCost.Value.ToString(CultureInfo.InvariantCulture) : "");
			((Control)tAutoUnload).Text = (haulLoad.AutoUnloadCost.HasValue ? haulLoad.AutoUnloadCost.Value.ToString(CultureInfo.InvariantCulture) : "");
			((Control)tPaid).Text = (haulLoad.Paid.HasValue ? haulLoad.Paid.Value.ToString(CultureInfo.InvariantCulture) : "");
			((Control)tSell).Text = (haulLoad.SellPrice.HasValue ? haulLoad.SellPrice.Value.ToString(CultureInfo.InvariantCulture) : "");
		}
	}

	private void RefreshLoads()
	{
		suppressCheck = true;
		((ListBox)loadList).BeginUpdate();
		loadList.Items.Clear();
		foreach (HaulLoad load in loads)
		{
			string text = Hauling.EstimateText(Hauling.Estimate(game.UexPrices, load));
			string text2 = (string.IsNullOrWhiteSpace(load.Origin) ? "" : (load.Origin + "  ->  "));
			string text3 = load.Scu + " SCU " + load.Commodity + "   " + text2 + ((text2 == "") ? "->  " : "") + load.Destination + ((text != "") ? ("   |   " + text) : "");
			loadList.Items.Add((object)text3, load.Delivered);
		}
		((ListBox)loadList).EndUpdate();
		suppressCheck = false;
		UpdateTotals();
	}

	private void UpdateTotals()
	{
		int num = loads.Count((HaulLoad l) => l.Delivered);
		int num2 = loads.Where((HaulLoad l) => !l.Delivered).Sum((HaulLoad l) => l.Scu);
		Hauling.MoneyTotals moneyTotals = Hauling.Totals(game.UexPrices, loads);
		((Control)lblTotals).Text = loads.Count + " loads (" + num + " delivered, " + num2 + " SCU left)  |  Paid " + Fmt.Auec(moneyTotals.Paid) + "  |  Est. payout " + Fmt.Auec(moneyTotals.Payout) + "  |  Est. profit " + Fmt.Auec(moneyTotals.Profit, sign: true) + " aUEC";
	}

	private Panel BuildSuggest()
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Expected O, but got Unknown
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Expected O, but got Unknown
		shipChoices = HaulShips.Choices(game.Ships, (getHangarRows != null) ? getHangarRows() : new List<HangarRow>());
		Panel val = new Panel
		{
			BackColor = UiTheme.Bg
		};
		Panel val2 = new Panel
		{
			Dock = (DockStyle)1,
			Height = 138,
			BackColor = UiTheme.Panel,
			Padding = new Padding(12)
		};
		Label val3 = ui.MakeLabel("Starting capital (aUEC):");
		((Control)val3).Location = new Point(12, 10);
		tCapital = ui.MakeTextBox();
		((Control)tCapital).Location = new Point(12, 30);
		((Control)tCapital).Width = 140;
		((Control)tCapital).Text = "500000";
		Label val4 = ui.MakeLabel("Ship (type to search):");
		((Control)val4).Location = new Point(162, 10);
		tShipSearch = ui.MakeTextBox();
		((Control)tShipSearch).Location = new Point(162, 30);
		((Control)tShipSearch).Width = 240;
		if (shipChoices.Count > 0)
		{
			((Control)tShipSearch).Text = shipChoices[0].Label;
		}
		acShip = new AutocompletePopup(tShipSearch, ui, () => shipChoices.Select((HaulShips.Choice s) => s.Label), delegate(string picked)
		{
			HaulShips.Choice choice = shipChoices.FirstOrDefault((HaulShips.Choice s) => string.Equals(s.Label, picked, StringComparison.OrdinalIgnoreCase));
			if (choice != null)
			{
				((Control)tCustomScu).Text = choice.Cargo.ToString(CultureInfo.InvariantCulture);
			}
		});
		Label val5 = ui.MakeLabel("Cargo SCU:");
		((Control)val5).Location = new Point(412, 10);
		tCustomScu = ui.MakeTextBox();
		((Control)tCustomScu).Location = new Point(412, 30);
		((Control)tCustomScu).Width = 76;
		((Control)tCustomScu).Text = ((shipChoices.Count > 0) ? shipChoices[0].Cargo.ToString(CultureInfo.InvariantCulture) : "96");
		Label val6 = ui.MakeLabel("Max legs:");
		((Control)val6).Location = new Point(498, 10);
		cLegs = ui.MakeComboBox();
		((Control)cLegs).Location = new Point(498, 30);
		((Control)cLegs).Width = 62;
		for (int i = 1; i <= 5; i++)
		{
			cLegs.Items.Add((object)i.ToString(CultureInfo.InvariantCulture));
		}
		((ListControl)cLegs).SelectedIndex = 2;
		Label val7 = ui.MakeLabel("Start terminal (forgiving search):");
		((Control)val7).Location = new Point(570, 10);
		tStartSearch = ui.MakeTextBox();
		((Control)tStartSearch).Location = new Point(570, 30);
		((Control)tStartSearch).Width = 260;
		((Control)tStartSearch).Text = "Anywhere";
		List<string> startLabels = new List<string> { "Anywhere" };
		Dictionary<string, int> startByLabel = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Anywhere"] = 0 };
		foreach (TradeTerminal startTerm in startTerms)
		{
			string text = startTerm.Name + " (" + startTerm.System + ")" + (startTerm.AutoLoad ? " [auto-load]" : "");
			if (!startByLabel.ContainsKey(text))
			{
				startByLabel[text] = startTerm.Id;
				startLabels.Add(text);
			}
		}
		acStart = new AutocompletePopup(tStartSearch, ui, () => startLabels, delegate(string picked)
		{
			selectedStartId = (startByLabel.TryGetValue(picked, out var value3) ? value3 : 0);
		});
		((Control)tStartSearch).TextChanged += delegate
		{
			string text2 = ((Control)tStartSearch).Text.Trim();
			int value;
			if (text2 == "" || text2.Equals("Anywhere", StringComparison.OrdinalIgnoreCase))
			{
				selectedStartId = 0;
			}
			else if (startByLabel.TryGetValue(text2, out value))
			{
				selectedStartId = value;
			}
			else
			{
				string text3 = FuzzySearch.Match(text2, startLabels, 1).FirstOrDefault();
				selectedStartId = ((text3 != null && startByLabel.TryGetValue(text3, out var value2)) ? value2 : 0);
			}
		};
		chkAutoLoad = ui.MakeCheck("Auto-load stations only (both buy and sell terminals support auto-load)");
		((Control)chkAutoLoad).Location = new Point(12, 68);
		Button val8 = ui.MakeButton("Suggest", primary: true, 130);
		((Control)val8).Location = new Point(12, 98);
		((Control)val8).Click += delegate
		{
			RunPlanner();
		};
		((Control)val2).Controls.AddRange((Control[])(object)new Control[12]
		{
			(Control)val3,
			(Control)tCapital,
			(Control)val4,
			(Control)tShipSearch,
			(Control)val5,
			(Control)tCustomScu,
			(Control)val6,
			(Control)cLegs,
			(Control)val7,
			(Control)tStartSearch,
			(Control)chkAutoLoad,
			(Control)val8
		});
		tOut = ui.MakeTextBox(multiline: true, readOnly: true);
		((Control)tOut).Dock = (DockStyle)5;
		((Control)tOut).Font = ui.Mono;
		((Control)val).Controls.Add((Control)(object)tOut);
		((Control)val).Controls.Add((Control)(object)BuildRunPanel());
		((Control)val).Controls.Add((Control)(object)val2);
		savedRuns = SuggestHaulRuns.Read(SettingsStore.SettingsFile(root, "suggest-haul-runs.json"));
		RefreshSavedRuns();
		RunPlanner();
		return val;
	}

	private Panel BuildRunPanel()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Expected O, but got Unknown
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Expected O, but got Unknown
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Expected O, but got Unknown
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Expected O, but got Unknown
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Expected O, but got Unknown
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Expected O, but got Unknown
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Expected O, but got Unknown
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Expected O, but got Unknown
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Expected O, but got Unknown
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Expected O, but got Unknown
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Expected O, but got Unknown
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Expected O, but got Unknown
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Expected O, but got Unknown
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0283: Unknown result type (might be due to invalid IL or missing references)
		//IL_028a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0295: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c4: Expected O, but got Unknown
		//IL_02d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02db: Expected O, but got Unknown
		//IL_02f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0305: Unknown result type (might be due to invalid IL or missing references)
		//IL_030c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0317: Unknown result type (might be due to invalid IL or missing references)
		//IL_031c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0328: Expected O, but got Unknown
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_039a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0421: Unknown result type (might be due to invalid IL or missing references)
		//IL_0426: Unknown result type (might be due to invalid IL or missing references)
		//IL_042d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0434: Unknown result type (might be due to invalid IL or missing references)
		//IL_043b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0446: Unknown result type (might be due to invalid IL or missing references)
		//IL_044b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0457: Expected O, but got Unknown
		//IL_04fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0502: Unknown result type (might be due to invalid IL or missing references)
		//IL_0509: Unknown result type (might be due to invalid IL or missing references)
		//IL_0514: Unknown result type (might be due to invalid IL or missing references)
		//IL_051f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0526: Unknown result type (might be due to invalid IL or missing references)
		//IL_0537: Unknown result type (might be due to invalid IL or missing references)
		//IL_0543: Expected O, but got Unknown
		Panel val = new Panel
		{
			Dock = (DockStyle)4,
			Width = 440,
			BackColor = UiTheme.Panel,
			Padding = new Padding(10)
		};
		TableLayoutPanel val2 = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			ColumnCount = 1,
			RowCount = 8,
			BackColor = UiTheme.Panel
		};
		val2.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		val2.RowStyles.Add(new RowStyle((SizeType)0));
		val2.RowStyles.Add(new RowStyle((SizeType)2, 38f));
		val2.RowStyles.Add(new RowStyle((SizeType)0));
		val2.RowStyles.Add(new RowStyle((SizeType)0));
		val2.RowStyles.Add(new RowStyle((SizeType)2, 34f));
		val2.RowStyles.Add(new RowStyle((SizeType)0));
		val2.RowStyles.Add(new RowStyle((SizeType)0));
		val2.RowStyles.Add(new RowStyle((SizeType)2, 28f));
		Label val3 = ui.MakeLabel("Suggested trips (pick one):", muted: false, ui.Bold);
		((Control)val3).Margin = new Padding(0, 0, 0, 3);
		planList = new ListBox
		{
			Dock = (DockStyle)5,
			BackColor = UiTheme.Bg,
			ForeColor = UiTheme.Text,
			BorderStyle = (BorderStyle)1,
			Font = ui.Small,
			IntegralHeight = false
		};
		planList.SelectedIndexChanged += delegate
		{
			SelectPlan();
		};
		FlowLayoutPanel val4 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoSize = true,
			WrapContents = true,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 4, 0, 4)
		};
		Button val5 = ui.MakeButton("Save / pause trip", primary: true, 140, 30);
		((Control)val5).Click += delegate
		{
			SaveSelectedPlan();
		};
		Button val6 = ui.MakeButton("Import legs to Hauling manager", primary: false, 220, 30);
		((Control)val6).Click += delegate
		{
			ImportSelectedPlan();
		};
		((Control)val4).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)val5,
			(Control)val6
		});
		lblRunInfo = ui.MakeLabel("Legs (tick a leg when it is done):", muted: true, ui.Small);
		((Control)lblRunInfo).Margin = new Padding(0, 2, 0, 3);
		legList = new CheckedListBox
		{
			Dock = (DockStyle)5,
			CheckOnClick = true,
			BackColor = UiTheme.Bg,
			ForeColor = UiTheme.Text,
			BorderStyle = (BorderStyle)1,
			Font = ui.Small,
			IntegralHeight = false
		};
		legList.ItemCheck += (ItemCheckEventHandler)delegate(object? s, ItemCheckEventArgs e)
		{
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_004f: Invalid comparison between Unknown and I4
			if (!suppressLegCheck && activeRun != null && e.Index >= 0 && e.Index < activeRun.Legs.Count)
			{
				activeRun.Legs[e.Index].Done = (int)e.NewValue == 1;
				if (IsHandleCreated)
				{
					BeginInvoke((Action)delegate
					{
						SaveSavedRuns();
						RefreshSavedRuns(activeRun);
						UpdateRunInfo();
					});
				}
			}
		};
		((ListBox)legList).SelectedIndexChanged += delegate
		{
			FillLegFees();
		};
		FlowLayoutPanel val7 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoSize = true,
			WrapContents = true,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 4, 0, 2)
		};
		Label val8 = ui.MakeLabel("Selected leg auto-load paid:", muted: true, ui.Small);
		((Control)val8).Margin = new Padding(0, 6, 4, 0);
		tLegLoad = ui.MakeTextBox();
		((Control)tLegLoad).Width = 70;
		Label val9 = ui.MakeLabel("auto-unload paid:", muted: true, ui.Small);
		((Control)val9).Margin = new Padding(8, 6, 4, 0);
		tLegUnload = ui.MakeTextBox();
		((Control)tLegUnload).Width = 70;
		Button val10 = ui.MakeButton("Set", primary: false, 52, 28);
		((Control)val10).Click += delegate
		{
			SetLegFees();
		};
		((Control)val7).Controls.AddRange((Control[])(object)new Control[5]
		{
			(Control)val8,
			(Control)tLegLoad,
			(Control)val9,
			(Control)tLegUnload,
			(Control)val10
		});
		FlowLayoutPanel val11 = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoSize = true,
			WrapContents = true,
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 2, 0, 4)
		};
		Button val12 = ui.MakeButton("Resume saved run", primary: true, 140, 30);
		((Control)val12).Click += delegate
		{
			ResumeSavedRun();
		};
		Button val13 = ui.MakeButton("Import remaining legs", primary: false, 160, 30);
		((Control)val13).Click += delegate
		{
			ImportActiveRun();
		};
		Button val14 = ui.MakeButton("Delete saved", primary: false, 104, 30);
		((Control)val14).Click += delegate
		{
			DeleteSavedRun();
		};
		((Control)val11).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)val12,
			(Control)val13,
			(Control)val14
		});
		savedList = new ListBox
		{
			Dock = (DockStyle)5,
			BackColor = UiTheme.Bg,
			ForeColor = UiTheme.Text,
			BorderStyle = (BorderStyle)1,
			Font = ui.Small,
			IntegralHeight = false
		};
		((Control)savedList).DoubleClick += delegate
		{
			ResumeSavedRun();
		};
		val2.Controls.Add((Control)(object)val3, 0, 0);
		val2.Controls.Add((Control)(object)planList, 0, 1);
		val2.Controls.Add((Control)(object)val4, 0, 2);
		val2.Controls.Add((Control)(object)lblRunInfo, 0, 3);
		val2.Controls.Add((Control)(object)legList, 0, 4);
		val2.Controls.Add((Control)(object)val7, 0, 5);
		val2.Controls.Add((Control)(object)val11, 0, 6);
		val2.Controls.Add((Control)(object)savedList, 0, 7);
		((Control)val).Controls.Add((Control)(object)val2);
		return val;
	}

	private Trade.HaulPlan SelectedPlan()
	{
		ListBox obj = planList;
		int num = ((obj != null) ? ((ListControl)obj).SelectedIndex : (-1));
		if (num < 0 || num >= lastPlans.Count)
		{
			return null;
		}
		return lastPlans[num];
	}

	private void FillPlanList()
	{
		if (planList == null)
		{
			return;
		}
		planList.BeginUpdate();
		planList.Items.Clear();
		int num = 0;
		foreach (Trade.HaulPlan lastPlan in lastPlans)
		{
			num++;
			string text = ((lastPlan.Legs.Count > 0) ? (lastPlan.Legs[0].Pair.BuyT.Name + " → " + lastPlan.Legs[lastPlan.Legs.Count - 1].Pair.SellT.Name) : "");
			planList.Items.Add((object)("Plan " + num + ": " + Fmt.Auec(lastPlan.Profit, sign: true) + " aUEC, " + lastPlan.Legs.Count + " leg(s)  " + text));
		}
		planList.EndUpdate();
		if (planList.Items.Count > 0)
		{
			((ListControl)planList).SelectedIndex = 0;
		}
	}

	private void SelectPlan()
	{
		Trade.HaulPlan haulPlan = SelectedPlan();
		if (haulPlan != null)
		{
			activeRun = SuggestHaulRuns.FromPlan(haulPlan, lastPlanCapital, lastPlanScu);
			activeRun.Id = "";
			FillLegList();
		}
	}

	private void FillLegList()
	{
		suppressLegCheck = true;
		((ListBox)legList).BeginUpdate();
		legList.Items.Clear();
		if (activeRun != null)
		{
			int num = 0;
			foreach (SavedHaulLeg leg in activeRun.Legs)
			{
				num++;
				string text = "";
				if (leg.AutoLoadCost.HasValue || leg.AutoUnloadCost.HasValue)
				{
					text = "  [load " + Fmt.Auec(leg.AutoLoadCost.GetValueOrDefault()) + ", unload " + Fmt.Auec(leg.AutoUnloadCost.GetValueOrDefault()) + "]";
				}
				legList.Items.Add((object)("Leg " + num + ": " + leg.Scu + " SCU " + leg.Commodity + "  " + leg.BuyAt + " → " + leg.SellAt + text), leg.Done);
			}
		}
		((ListBox)legList).EndUpdate();
		suppressLegCheck = false;
		UpdateRunInfo();
	}

	private void UpdateRunInfo()
	{
		if (lblRunInfo != null)
		{
			if (activeRun == null)
			{
				((Control)lblRunInfo).Text = "Legs (tick a leg when it is done):";
				return;
			}
			string text = ((activeRun.Id == "") ? "Preview (not saved yet)" : "Saved run");
			((Control)lblRunInfo).Text = text + ": " + activeRun.DoneCount + "/" + activeRun.Legs.Count + " legs done" + ((activeRun.AutoFees > 0.0) ? ("  |  auto-load/unload paid " + Fmt.Auec(activeRun.AutoFees)) : "") + "  |  profit so far " + Fmt.Auec(activeRun.ProfitSoFar, sign: true) + " aUEC";
		}
	}

	private void SaveSavedRuns()
	{
		SettingsStore.WriteTextSafe(SettingsStore.SettingsFile(root, "suggest-haul-runs.json"), SuggestHaulRuns.ToJson(savedRuns));
	}

	private void RefreshSavedRuns(SavedHaulRun keep = null)
	{
		if (savedList == null)
		{
			return;
		}
		savedList.BeginUpdate();
		savedList.Items.Clear();
		foreach (SavedHaulRun savedRun in savedRuns)
		{
			savedList.Items.Add((object)savedRun.Summary());
		}
		savedList.EndUpdate();
		if (keep != null)
		{
			int num = savedRuns.IndexOf(keep);
			if (num >= 0)
			{
				((ListControl)savedList).SelectedIndex = num;
			}
		}
	}

	private void SaveSelectedPlan()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		Trade.HaulPlan haulPlan = SelectedPlan();
		if (haulPlan == null)
		{
			MessageBox.Show((IWin32Window)(object)this, "Pick a suggested trip first.", "Suggest a haul", (MessageBoxButtons)0, (MessageBoxIcon)64);
			return;
		}
		SavedHaulRun savedHaulRun = SuggestHaulRuns.FromPlan(haulPlan, lastPlanCapital, lastPlanScu);
		if (activeRun != null && activeRun.Id == "" && activeRun.Legs.Count == savedHaulRun.Legs.Count)
		{
			for (int i = 0; i < savedHaulRun.Legs.Count; i++)
			{
				savedHaulRun.Legs[i].Done = activeRun.Legs[i].Done;
				savedHaulRun.Legs[i].AutoLoadCost = activeRun.Legs[i].AutoLoadCost;
				savedHaulRun.Legs[i].AutoUnloadCost = activeRun.Legs[i].AutoUnloadCost;
			}
		}
		savedRuns.Add(savedHaulRun);
		activeRun = savedHaulRun;
		SaveSavedRuns();
		RefreshSavedRuns(savedHaulRun);
		FillLegList();
	}

	private SavedHaulRun SelectedSavedRun()
	{
		ListBox obj = savedList;
		int num = ((obj != null) ? ((ListControl)obj).SelectedIndex : (-1));
		if (num < 0 || num >= savedRuns.Count)
		{
			return null;
		}
		return savedRuns[num];
	}

	private void ResumeSavedRun()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		SavedHaulRun savedHaulRun = SelectedSavedRun();
		if (savedHaulRun == null)
		{
			MessageBox.Show((IWin32Window)(object)this, "Pick a saved run in the list at the bottom first.", "Suggest a haul", (MessageBoxButtons)0, (MessageBoxIcon)64);
			return;
		}
		activeRun = savedHaulRun;
		FillLegList();
		int nextLegIndex = savedHaulRun.NextLegIndex;
		if (nextLegIndex >= 0 && nextLegIndex < legList.Items.Count)
		{
			((ListControl)legList).SelectedIndex = nextLegIndex;
		}
	}

	private void DeleteSavedRun()
	{
		SavedHaulRun savedHaulRun = SelectedSavedRun();
		if (savedHaulRun != null)
		{
			savedRuns.Remove(savedHaulRun);
			if (activeRun == savedHaulRun)
			{
				activeRun = null;
			}
			SaveSavedRuns();
			RefreshSavedRuns();
			FillLegList();
		}
	}

	private void FillLegFees()
	{
		int selectedIndex = ((ListControl)legList).SelectedIndex;
		if (activeRun != null && selectedIndex >= 0 && selectedIndex < activeRun.Legs.Count)
		{
			SavedHaulLeg savedHaulLeg = activeRun.Legs[selectedIndex];
			((Control)tLegLoad).Text = (savedHaulLeg.AutoLoadCost.HasValue ? savedHaulLeg.AutoLoadCost.Value.ToString(CultureInfo.InvariantCulture) : "");
			((Control)tLegUnload).Text = (savedHaulLeg.AutoUnloadCost.HasValue ? savedHaulLeg.AutoUnloadCost.Value.ToString(CultureInfo.InvariantCulture) : "");
		}
	}

	private void SetLegFees()
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		int selectedIndex = ((ListControl)legList).SelectedIndex;
		if (activeRun == null || selectedIndex < 0 || selectedIndex >= activeRun.Legs.Count)
		{
			MessageBox.Show((IWin32Window)(object)this, "Select a leg first.", "Suggest a haul", (MessageBoxButtons)0, (MessageBoxIcon)64);
			return;
		}
		if (!Hauling.TryMoney(((Control)tLegLoad).Text, out var result) || !Hauling.TryMoney(((Control)tLegUnload).Text, out var result2))
		{
			MessageBox.Show((IWin32Window)(object)this, "Auto-load and auto-unload costs must be numbers (aUEC), not negative.", "Suggest a haul", (MessageBoxButtons)0, (MessageBoxIcon)48);
			return;
		}
		activeRun.Legs[selectedIndex].AutoLoadCost = result;
		activeRun.Legs[selectedIndex].AutoUnloadCost = result2;
		if (activeRun.Id != "")
		{
			SaveSavedRuns();
			RefreshSavedRuns(activeRun);
		}
		int num = selectedIndex;
		FillLegList();
		if (num < legList.Items.Count)
		{
			((ListControl)legList).SelectedIndex = num;
		}
	}

	private void AddLoadsToManager(List<HaulLoad> add)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		if (add == null || add.Count == 0)
		{
			MessageBox.Show((IWin32Window)(object)this, "There are no legs to import.", "Suggest a haul", (MessageBoxButtons)0, (MessageBoxIcon)64);
			return;
		}
		loads.AddRange(add);
		SaveLoads();
		RefreshLoads();
		MessageBox.Show((IWin32Window)(object)this, "Imported " + add.Count + " leg(s) into the Hauling manager.", "Suggest a haul", (MessageBoxButtons)0, (MessageBoxIcon)64);
	}

	private void ImportSelectedPlan()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		Trade.HaulPlan haulPlan = SelectedPlan();
		if (haulPlan == null)
		{
			MessageBox.Show((IWin32Window)(object)this, "Pick a suggested trip first.", "Suggest a haul", (MessageBoxButtons)0, (MessageBoxIcon)64);
		}
		else if (activeRun != null && activeRun.Id == "")
		{
			AddLoadsToManager(SuggestHaulRuns.ToHaulLoads(activeRun.Legs));
		}
		else
		{
			AddLoadsToManager(SuggestHaulRuns.ToHaulLoads(SuggestHaulRuns.PlanLegs(haulPlan)));
		}
	}

	private void ImportActiveRun()
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		SavedHaulRun savedHaulRun = ((activeRun != null && activeRun.Id != "") ? activeRun : SelectedSavedRun());
		if (savedHaulRun == null)
		{
			MessageBox.Show((IWin32Window)(object)this, "Resume or pick a saved run first.", "Suggest a haul", (MessageBoxButtons)0, (MessageBoxIcon)64);
		}
		else
		{
			AddLoadsToManager(SuggestHaulRuns.ToHaulLoads(savedHaulRun.Legs, onlyRemaining: true));
		}
	}

	private void RunPlanner()
	{
		if (!Hauling.TryMoney(((Control)tCapital).Text, out var result) || !result.HasValue || result.Value <= 0.0)
		{
			((Control)tOut).Text = "Type a positive starting capital in aUEC (for example 500000).";
			return;
		}
		if (!int.TryParse(((Control)tCustomScu).Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) || result2 < 1)
		{
			((Control)tOut).Text = "Type a whole cargo capacity (1 SCU or more).";
			return;
		}
		int maxLegs = ((ListControl)cLegs).SelectedIndex + 1;
		bool @checked = chkAutoLoad.Checked;
		List<Trade.HaulPlan> list = Trade.Plans(game.Trade, result.Value, result2, new Trade.HaulOptions
		{
			MaxLegs = maxLegs,
			StartTerminalId = selectedStartId,
			Top = 5,
			AutoLoadOnly = @checked
		});
		List<string> values = Trade.PlanLines(game.Trade, list, result.Value, result2, maxLegs, @checked);
		((Control)tOut).Text = string.Join(Environment.NewLine, values);
		lastPlans = list ?? new List<Trade.HaulPlan>();
		lastPlanCapital = result.Value;
		lastPlanScu = result2;
		FillPlanList();
	}
}
