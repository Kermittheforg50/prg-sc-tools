using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class HangarTab : Panel
{
	private sealed class OwnedDisplayItem
	{
		public bool IsHeader;

		public string GroupKey = "";

		public string HeaderTitle = "";

		public int GroupCount;

		public HangarRow Row;
	}

	private readonly string root;

	private readonly UiTheme ui;

	private readonly GameData game;

	private readonly LauncherSettings settings;

	private readonly Action<string, string, string> log;

	private readonly Action saveSettings;

	private HangarData data;

	private readonly Dictionary<string, Button> subBtns = new Dictionary<string, Button>();

	private readonly Dictionary<string, Panel> subPanels = new Dictionary<string, Panel>();

	private ComboBox ownedFilter;

	private CheckBox chkShowCost;

	private ListBox ownedList;

	private TextBox ownedDetail;

	private Label ownedSummary;

	private List<OwnedDisplayItem> ownedDisplay = new List<OwnedDisplayItem>();

	private TextBox buySearch;

	private TextBox buyDetail;

	private AutocompletePopup acBuy;

	private ListBox buyList;

	private Label buyCount;

	private List<JsonElement> buyView = new List<JsonElement>();

	public Action OpenLoadoutPlanner;

	public Action<bool> ToggleLoadoutStrip;

	private List<string> BuySuggestionNames()
	{
		SortedSet<string> sortedSet = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			foreach (JsonElement item in ShipPrices.FilterList(game.ShipPrices, "", onlyBuyableOrRentable: false))
			{
				string text = J.Str(item, "name").Trim();
				string text2 = J.Str(item, "full").Trim();
				if (text != "")
				{
					sortedSet.Add(text);
				}
				if (text2 != "")
				{
					sortedSet.Add(text2);
				}
			}
		}
		catch
		{
		}
		return sortedSet.ToList();
	}

	public HangarTab(string root, UiTheme ui, GameData game, Action<string, string, string> log, LauncherSettings settings = null, Action saveSettings = null)
	{
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Expected O, but got Unknown
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Expected O, but got Unknown
		this.root = root;
		this.ui = ui;
		this.game = game;
		this.log = log;
		this.settings = settings;
		this.saveSettings = saveSettings;
		data = Hangar.ReadHangar(SettingsStore.SettingsFile(root, "hangar.json"), out var _);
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
		(string, string)[] array = new(string, string)[3]
		{
			("owned", "Owned"),
			("buy", "Where to Buy"),
			("loadout", "Loadout")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string) tuple = array[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			Button val3 = ui.MakeButton(item2, primary: false, 125);
			string key = item;
			((Control)val3).Click += delegate
			{
				ShowSub(key);
			};
			subBtns[item] = val3;
			((Control)val).Controls.Add((Control)(object)val3);
		}
		subPanels["owned"] = BuildOwned();
		subPanels["buy"] = BuildWhereToBuy();
		subPanels["loadout"] = BuildLoadoutSub();
		foreach (Panel value in subPanels.Values)
		{
			((Control)value).Dock = (DockStyle)5;
			((Control)value).Visible = false;
			((Control)val2).Controls.Add((Control)(object)value);
		}
		Controls.Add((Control)(object)val2);
		Controls.Add((Control)(object)val);
		ShowSub("owned");
	}

	public List<HangarRow> CurrentOwnedRows()
	{
		return Hangar.Rows(game.Ships, game.LoanerMatrix?.RootElement, game.ComesWith?.RootElement, data);
	}

	private void SaveHangar()
	{
		SettingsStore.WriteTextSafe(SettingsStore.SettingsFile(root, "hangar.json"), Hangar.ToJson(data));
	}

	public void ShowSub(string id)
	{
		foreach (KeyValuePair<string, Panel> subPanel in subPanels)
		{
			((Control)subPanel.Value).Visible = subPanel.Key == id;
		}
		foreach (KeyValuePair<string, Button> subBtn in subBtns)
		{
			ui.SetTabActive(subBtn.Value, subBtn.Key == id);
		}
		if (id == "owned")
		{
			RefreshOwned();
		}
		else if (id == "buy")
		{
			RefreshWhereToBuy();
		}
	}

	private Panel BuildOwned()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected O, but got Unknown
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Expected O, but got Unknown
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0328: Unknown result type (might be due to invalid IL or missing references)
		//IL_032d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0334: Unknown result type (might be due to invalid IL or missing references)
		//IL_033b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0348: Expected O, but got Unknown
		//IL_03cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d7: Expected O, but got Unknown
		Panel val = new Panel
		{
			BackColor = UiTheme.Bg
		};
		FlowLayoutPanel val2 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			Height = 38,
			BackColor = UiTheme.Bg
		};
		Button val3 = ui.MakeButton("Import hangar file...", primary: true, 165, 30);
		((Control)val3).Click += delegate
		{
			ImportFile();
		};
		Button val4 = ui.MakeButton("Add a ship...", primary: false, 118, 30);
		((Control)val4).Click += delegate
		{
			AddManualShip();
		};
		Button val5 = ui.MakeButton("Remove selected", primary: false, 136, 30);
		((Control)val5).Click += delegate
		{
			RemoveSelected();
		};
		Button val6 = ui.MakeButton("Remove import", primary: false, 128, 30);
		((Control)val6).Click += delegate
		{
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Invalid comparison between Unknown and I4
			if (data.Import != null && (int)MessageBox.Show((IWin32Window)(object)this, "Remove imported hangar ships?", "SC Tools", (MessageBoxButtons)4) == 6)
			{
				data.Import = null;
				SaveHangar();
				RefreshOwned();
			}
		};
		Button val7 = ui.MakeButton("Where to buy", primary: false, 118, 30);
		((Control)val7).Click += delegate
		{
			HangarRow hangarRow = SelectedOwned();
			if (hangarRow != null)
			{
				((Control)buySearch).Text = hangarRow.Name;
				ShowSub("buy");
			}
		};
		((Control)val2).Controls.AddRange((Control[])(object)new Control[5]
		{
			(Control)val3,
			(Control)val4,
			(Control)val5,
			(Control)val6,
			(Control)val7
		});
		FlowLayoutPanel val8 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			Height = 38,
			BackColor = UiTheme.Bg
		};
		ownedFilter = ui.MakeComboBox();
		((Control)ownedFilter).Width = 200;
		ownedFilter.Items.AddRange(new object[8] { "All ships", "Flight ready", "Concept", "Loaners & included craft", "Bought in game (aUEC)", "Wikelo", "Exec", "Status not listed" });
		((ListControl)ownedFilter).SelectedIndex = 0;
		ownedFilter.SelectedIndexChanged += delegate
		{
			RefreshOwned();
		};
		chkShowCost = ui.MakeCheck("Show pledge cost", data.ShowCost);
		((Control)chkShowCost).Margin = new Padding(8, 6, 10, 0);
		chkShowCost.CheckedChanged += delegate
		{
			data.ShowCost = chkShowCost.Checked;
			SaveHangar();
			UpdateOwnedDetail();
		};
		Button val9 = ui.MakeButton("Wipe in-game", primary: false, 112, 28);
		((Control)val9).Click += delegate
		{
			WipeGroup("ingame", "Bought in game");
		};
		Button val10 = ui.MakeButton("Wipe Wikelo", primary: false, 104, 28);
		((Control)val10).Click += delegate
		{
			WipeGroup("wikelo", "Wikelo");
		};
		Button val11 = ui.MakeButton("Wipe Exec", primary: false, 96, 28);
		((Control)val11).Click += delegate
		{
			WipeGroup("exec", "Exec");
		};
		ownedSummary = ui.MakeLabel("", muted: true, ui.Small);
		((Control)ownedSummary).Margin = new Padding(8, 7, 0, 0);
		((Control)val8).Controls.AddRange((Control[])(object)new Control[6]
		{
			(Control)ownedFilter,
			(Control)chkShowCost,
			(Control)val9,
			(Control)val10,
			(Control)val11,
			(Control)ownedSummary
		});
		SplitContainer val12 = new SplitContainer
		{
			Dock = (DockStyle)5,
			Orientation = (Orientation)1,
			BackColor = UiTheme.Bg
		};
		UiTheme.BindSplitter(val12, settings, "hangar-owned", saveSettings);
		ownedList = ui.MakeListBox();
		((Control)ownedList).Dock = (DockStyle)5;
		ownedList.DrawMode = (DrawMode)1;
		ownedList.ItemHeight = Math.Max(24, ui.Body.Height + 6);
		ownedList.DrawItem += new DrawItemEventHandler(DrawOwnedListItem);
		ownedList.SelectedIndexChanged += delegate
		{
			UpdateOwnedDetail();
		};
		ownedDetail = ui.MakeTextBox(multiline: true, readOnly: true);
		((Control)ownedDetail).Dock = (DockStyle)5;
		((Control)val12.Panel1).Controls.Add((Control)(object)ownedList);
		((Control)val12.Panel2).Controls.Add((Control)(object)ownedDetail);
		((Control)val).Controls.Add((Control)(object)val12);
		((Control)val).Controls.Add((Control)(object)val8);
		((Control)val).Controls.Add((Control)(object)val2);
		return val;
	}

	private static Color GroupColor(string groupKey)
	{
		return (groupKey ?? "").ToLowerInvariant() switch
		{
			"flight" => UiTheme.Green, 
			"concept" => UiTheme.Amber, 
			"extras" => UiTheme.Accent, 
			"ingame" => ColorTranslator.FromHtml("#90D5FF"), 
			"wikelo" => ColorTranslator.FromHtml("#D8A6FF"), 
			"exec" => ColorTranslator.FromHtml("#FF9E80"), 
			"pledged" => UiTheme.Green, 
			_ => UiTheme.Muted, 
		};
	}

	private static string NiceGroupTitle(string groupKey, string fallback)
	{
		switch ((groupKey ?? "").ToLowerInvariant())
		{
		case "flight":
			return "Flight ready";
		case "concept":
			return "Concept";
		case "extras":
			return "Loaners & included craft";
		case "ingame":
			return "Bought in game";
		case "wikelo":
			return "Wikelo";
		case "exec":
			return "Exec";
		case "pledged":
			return "Pledged";
		default:
			if (!string.IsNullOrWhiteSpace(fallback))
			{
				return fallback;
			}
			return "Other";
		}
	}

	private void DrawOwnedListItem(object sender, DrawItemEventArgs e)
	{
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Invalid comparison between Unknown and I4
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected O, but got Unknown
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Expected O, but got Unknown
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Expected O, but got Unknown
		if (e.Index < 0 || e.Index >= ownedDisplay.Count)
		{
			return;
		}
		OwnedDisplayItem ownedDisplayItem = ownedDisplay[e.Index];
		if (ownedDisplayItem.IsHeader)
		{
			Color color = GroupColor(ownedDisplayItem.GroupKey);
			SolidBrush val = new SolidBrush(Color.FromArgb(14, 28, 34));
			try
			{
				e.Graphics.FillRectangle((Brush)(object)val, e.Bounds);
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
			Pen val2 = new Pen(color, 2f);
			try
			{
				e.Graphics.DrawLine(val2, e.Bounds.Left + 4, e.Bounds.Bottom - 2, e.Bounds.Right - 6, e.Bounds.Bottom - 2);
			}
			finally
			{
				((IDisposable)val2)?.Dispose();
			}
			string text = ownedDisplayItem.HeaderTitle.ToUpperInvariant() + "  (" + ownedDisplayItem.GroupCount + ")";
			TextRenderer.DrawText((IDeviceContext)(object)e.Graphics, text, ui.Bold, new Rectangle(e.Bounds.X + 6, e.Bounds.Y + 2, e.Bounds.Width - 12, e.Bounds.Height - 4), color, (TextFormatFlags)34820);
		}
		else
		{
			bool num = ((int)e.State & 1) > 0;
			Color color2 = (num ? UiTheme.Accent : UiTheme.Panel);
			Color color3 = (num ? UiTheme.AccentDark : UiTheme.Text);
			SolidBrush val3 = new SolidBrush(color2);
			try
			{
				e.Graphics.FillRectangle((Brush)(object)val3, e.Bounds);
			}
			finally
			{
				((IDisposable)val3)?.Dispose();
			}
			TextRenderer.DrawText((IDeviceContext)(object)e.Graphics, "   " + ownedDisplayItem.Row.Title, ui.Body, new Rectangle(e.Bounds.X + 4, e.Bounds.Y + 2, e.Bounds.Width - 8, e.Bounds.Height - 2), color3, (TextFormatFlags)34820);
		}
	}

	private string CurrentFilterKey()
	{
		string[] array = new string[8] { "all", "flight", "concept", "extras", "ingame", "wikelo", "exec", "unknown" };
		int selectedIndex = ((ListControl)ownedFilter).SelectedIndex;
		if (selectedIndex < 0 || selectedIndex >= array.Length)
		{
			return "all";
		}
		return array[selectedIndex];
	}

	private HangarRow SelectedOwned()
	{
		int selectedIndex = ((ListControl)ownedList).SelectedIndex;
		if (selectedIndex < 0 || selectedIndex >= ownedDisplay.Count)
		{
			return null;
		}
		if (!ownedDisplay[selectedIndex].IsHeader)
		{
			return ownedDisplay[selectedIndex].Row;
		}
		return null;
	}

	private void RefreshOwned()
	{
		List<HangarRow> list = Hangar.Rows(game.Ships, game.LoanerMatrix?.RootElement, game.ComesWith?.RootElement, data, CurrentFilterKey());
		ownedDisplay.Clear();
		ownedList.BeginUpdate();
		ownedList.Items.Clear();
		string b = null;
		Dictionary<string, int> dictionary = list.GroupBy<HangarRow, string>((HangarRow r) => r.Group ?? "", StringComparer.OrdinalIgnoreCase).ToDictionary<IGrouping<string, HangarRow>, string, int>((IGrouping<string, HangarRow> g) => g.Key, (IGrouping<string, HangarRow> g) => g.Count(), StringComparer.OrdinalIgnoreCase);
		foreach (HangarRow item in list)
		{
			string text = item.Group ?? "";
			if (!string.Equals(text, b, StringComparison.OrdinalIgnoreCase))
			{
				b = text;
				string text2 = NiceGroupTitle(text, item.GroupLabel);
				int value;
				int groupCount = (dictionary.TryGetValue(text, out value) ? value : 0);
				ownedDisplay.Add(new OwnedDisplayItem
				{
					IsHeader = true,
					GroupKey = text,
					HeaderTitle = text2,
					GroupCount = groupCount
				});
				ownedList.Items.Add((object)text2);
			}
			ownedDisplay.Add(new OwnedDisplayItem
			{
				IsHeader = false,
				GroupKey = text,
				Row = item
			});
			ownedList.Items.Add((object)item.Title);
		}
		ownedList.EndUpdate();
		((Control)ownedSummary).Text = list.Count + " ship(s)";
		UpdateOwnedDetail();
	}

	private void UpdateOwnedDetail()
	{
		int selectedIndex = ((ListControl)ownedList).SelectedIndex;
		if (selectedIndex >= 0 && selectedIndex < ownedDisplay.Count && ownedDisplay[selectedIndex].IsHeader)
		{
			OwnedDisplayItem ownedDisplayItem = ownedDisplay[selectedIndex];
			((Control)ownedDetail).Text = ownedDisplayItem.HeaderTitle + Environment.NewLine + ownedDisplayItem.GroupCount + " ship(s) in this group. Pick a ship below the divider to view its details.";
			return;
		}
		HangarRow hangarRow = SelectedOwned();
		if (hangarRow == null)
		{
			((Control)ownedDetail).Text = "Import a HangarXPLOR / FleetYards JSON export or click Add a ship.";
			return;
		}
		List<string> list = new List<string>
		{
			hangarRow.Title,
			"Group: " + NiceGroupTitle(hangarRow.Group, hangarRow.GroupLabel)
		};
		if (HiddenHangarShip.IsShipName(hangarRow.Name))
		{
			if (hangarRow.CustomNames.Count > 0)
			{
				list.Add("Custom name: " + string.Join(", ", hangarRow.CustomNames));
			}
			list.AddRange(HiddenHangarShip.DetailLines());
			if (hangarRow.PledgeDates.Count > 0)
			{
				list.Add("Pledge date: " + string.Join(", ", hangarRow.PledgeDates));
			}
			if (hangarRow.LtiKnown > 0)
			{
				list.Add("LTI: " + (hangarRow.LtiYes > 0 ? "yes" : "no"));
			}
			foreach (string note in hangarRow.Notes)
			{
				list.Add("Notes: " + note);
			}
			((Control)ownedDetail).Text = string.Join(Environment.NewLine, list);
			return;
		}
		if (hangarRow.Ship.HasValue)
		{
			JsonElement value = hangarRow.Ship.Value;
			list.Add("Maker: " + ((J.Str(value, "mfr") != "") ? J.Str(value, "mfr") : "Unknown"));
			list.Add("Cargo: " + (J.Has(value, "cargo") ? (Fmt.Auec(J.Num(value, "cargo")) + " SCU") : "Unknown"));
			list.Add("Size: " + ((J.Str(value, "size") != "") ? J.Str(value, "size") : "Unknown"));
			if (J.Has(value, "scm") || J.Has(value, "nav"))
			{
				list.Add("Speed: SCM " + J.Str(value, "scm") + " m/s, nav " + J.Str(value, "nav") + " m/s");
			}
			if (hangarRow.LoanerFrom.Count > 0)
			{
				list.Add("Loaner, from " + string.Join(", ", hangarRow.LoanerFrom));
			}
			if (hangarRow.IncludedFrom.Count > 0)
			{
				list.Add("Included, from " + string.Join(", ", hangarRow.IncludedFrom));
			}
			List<string> list2 = StockLoadouts.Lines(value, game.StockLoadouts);
			if (list2.Count > 0)
			{
				list.Add("");
				list.AddRange(list2);
			}
		}
		if (data.ShowCost && hangarRow.Pledges.Count > 0)
		{
			list.Add("");
			foreach (HangarItem value2 in hangarRow.Pledges.Values)
			{
				list.Add("Pledge: " + value2.PledgeName + ((value2.PledgeCost != "") ? (" (" + value2.PledgeCost + ")") : ""));
			}
		}
		((Control)ownedDetail).Text = string.Join(Environment.NewLine, list);
	}

	private void ImportFile()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Expected O, but got Unknown
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Invalid comparison between Unknown and I4
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		OpenFileDialog val = new OpenFileDialog
		{
			Filter = "Hangar export JSON (*.json)|*.json|All files (*.*)|*.*",
			Title = "Import HangarXPLOR or FleetYards export"
		};
		try
		{
			if ((int)((CommonDialog)val).ShowDialog((IWin32Window)(object)this) == 1)
			{
				ExportResult exportResult = Hangar.ParseExport(File.ReadAllText(((FileDialog)val).FileName), game.Ships);
				if (!exportResult.Ok)
				{
					MessageBox.Show((IWin32Window)(object)this, exportResult.Error, "SC Tools", (MessageBoxButtons)0, (MessageBoxIcon)48);
					return;
				}
				data.Import = new HangarImport
				{
					Format = exportResult.Format,
					File = Path.GetFileName(((FileDialog)val).FileName),
					ImportedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
					Items = exportResult.Items
				};
				SaveHangar();
				RefreshOwned();
				log("Hangar", "info", "Imported " + exportResult.Items.Count + " ships (" + exportResult.Format + ").");
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	private List<string> AllShipNames()
	{
		List<string> list = new List<string>();
		if (game.Ships != null)
		{
			foreach (JsonElement ship in game.Ships.Ships)
			{
				string text = J.Str(ship, "full");
				if (text == "")
				{
					text = J.Str(ship, "name");
				}
				if (text != "")
				{
					list.Add(text);
				}
			}
		}
		return list.Distinct<string>(StringComparer.OrdinalIgnoreCase).OrderBy<string, string>((string x) => x, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private void AddManualShip()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Expected O, but got Unknown
		//IL_02b7: Unknown result type (might be due to invalid IL or missing references)
		List<string> shipNames = AllShipNames();
		Form f = new Form
		{
			Text = "Add a ship",
			StartPosition = (FormStartPosition)4,
			FormBorderStyle = (FormBorderStyle)3,
			ClientSize = new Size(460, 260),
			BackColor = UiTheme.Bg,
			ForeColor = UiTheme.Text,
			Font = ui.Body,
			MaximizeBox = false,
			MinimizeBox = false
		};
		try
		{
			Label val = ui.MakeLabel("Group:");
			((Control)val).Location = new Point(14, 14);
			ComboBox cGrp = ui.MakeComboBox();
			((Control)cGrp).Location = new Point(14, 36);
			((Control)cGrp).Width = 430;
			cGrp.Items.AddRange(new object[3] { "Bought in game (aUEC)", "Wikelo", "Exec" });
			((ListControl)cGrp).SelectedIndex = 0;
			Label val2 = ui.MakeLabel("Ship name (type e.g. M2 for live suggestions):");
			((Control)val2).Location = new Point(14, 72);
			TextBox tName = ui.MakeTextBox();
			((Control)tName).Location = new Point(14, 94);
			((Control)tName).Width = 430;
			using (new AutocompletePopup(tName, ui, () => shipNames, null, 10))
			{
				Label val3 = ui.MakeLabel("Custom name (optional):");
				((Control)val3).Location = new Point(14, 134);
				TextBox tCustom = ui.MakeTextBox();
				((Control)tCustom).Location = new Point(14, 156);
				((Control)tCustom).Width = 430;
				Button val4 = ui.MakeButton("Add", primary: true, 90);
				((Control)val4).Location = new Point(256, 210);
				Button val5 = ui.MakeButton("Cancel", primary: false, 90);
				((Control)val5).Location = new Point(354, 210);
				val5.DialogResult = (DialogResult)2;
				((Control)val4).Click += delegate
				{
					//IL_0072: Unknown result type (might be due to invalid IL or missing references)
					string[] array = new string[3] { "ingame", "wikelo", "exec" };
					int selectedIndex = ((ListControl)cGrp).SelectedIndex;
					if (!Hangar.AddManual(data, array[(selectedIndex >= 0 && selectedIndex < array.Length) ? selectedIndex : 0], ((Control)tName).Text, out var error, ((Control)tCustom).Text))
					{
						MessageBox.Show((IWin32Window)(object)f, error, "SC Tools");
					}
					else
					{
						SaveHangar();
						RefreshOwned();
						f.DialogResult = (DialogResult)1;
						f.Close();
					}
				};
				((Control)f).Controls.AddRange((Control[])(object)new Control[8]
				{
					(Control)val,
					(Control)cGrp,
					(Control)val2,
					(Control)tName,
					(Control)val3,
					(Control)tCustom,
					(Control)val4,
					(Control)val5
				});
				f.ShowDialog((IWin32Window)(object)this);
			}
		}
		finally
		{
			if (f != null)
			{
				((IDisposable)f).Dispose();
			}
		}
	}

	private void RemoveSelected()
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		HangarRow hangarRow = SelectedOwned();
		if (hangarRow == null || hangarRow.ManualIds.Count == 0)
		{
			MessageBox.Show((IWin32Window)(object)this, "Only manually added ships can be removed one by one.", "SC Tools");
			return;
		}
		Hangar.RemoveManual(data, hangarRow.ManualIds[0]);
		SaveHangar();
		RefreshOwned();
	}

	private void WipeGroup(string key, string label)
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Invalid comparison between Unknown and I4
		int count = data.Manual[key].Count;
		if (count != 0 && (int)MessageBox.Show((IWin32Window)(object)this, "Remove all " + count + " ship(s) in " + label + "?", "SC Tools", (MessageBoxButtons)4) == 6)
		{
			data.Manual[key].Clear();
			SaveHangar();
			RefreshOwned();
		}
	}

	private Panel BuildWhereToBuy()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected O, but got Unknown
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Expected O, but got Unknown
		Panel val = new Panel
		{
			BackColor = UiTheme.Bg
		};
		FlowLayoutPanel val2 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			Height = 38,
			BackColor = UiTheme.Bg
		};
		((Control)val2).Controls.Add((Control)(object)ui.MakeLabel("Search ships:", muted: true));
		buySearch = ui.MakeTextBox();
		((Control)buySearch).Width = 300;
		acBuy = new AutocompletePopup(buySearch, ui, BuySuggestionNames);
		((Control)buySearch).TextChanged += delegate
		{
			RefreshWhereToBuy();
		};
		buyCount = ui.MakeLabel("", muted: true, ui.Small);
		((Control)buyCount).Margin = new Padding(12, 8, 0, 0);
		((Control)val2).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)buySearch,
			(Control)buyCount
		});
		SplitContainer val3 = new SplitContainer
		{
			Dock = (DockStyle)5,
			Orientation = (Orientation)1,
			BackColor = UiTheme.Bg
		};
		UiTheme.BindSplitter(val3, settings, "hangar-buy", saveSettings);
		buyList = ui.MakeListBox();
		((Control)buyList).Dock = (DockStyle)5;
		buyList.SelectedIndexChanged += delegate
		{
			UpdateBuyDetail();
		};
		buyDetail = ui.MakeTextBox(multiline: true, readOnly: true);
		((Control)buyDetail).Dock = (DockStyle)5;
		((Control)val3.Panel1).Controls.Add((Control)(object)buyList);
		((Control)val3.Panel2).Controls.Add((Control)(object)buyDetail);
		((Control)val).Controls.Add((Control)(object)val3);
		((Control)val).Controls.Add((Control)(object)val2);
		return val;
	}

	public void ReloadData()
	{
		RefreshOwned();
		RefreshWhereToBuy();
	}

	private void RefreshWhereToBuy()
	{
		ShipPriceDb shipPrices = game.ShipPrices;
		TextBox obj = buySearch;
		buyView = ShipPrices.FilterList(shipPrices, ((obj != null) ? ((Control)obj).Text : null) ?? "");
		if (HiddenHangarShip.IsUnlockQuery(((obj != null) ? ((Control)obj).Text : null) ?? "") && !buyView.Exists((JsonElement s) => HiddenHangarShip.IsShipName(J.Str(s, "name"))))
		{
			buyView.Insert(0, HiddenHangarShip.Ship);
		}
		buyList.BeginUpdate();
		buyList.Items.Clear();
		foreach (JsonElement item in buyView)
		{
			buyList.Items.Add((object)ShipPrices.FormatListItem(game.ShipPrices, item));
		}
		buyList.EndUpdate();
		((Control)buyCount).Text = buyView.Count + " buyable or rentable in game";
		UpdateBuyDetail();
	}

	private void UpdateBuyDetail()
	{
		int selectedIndex = ((ListControl)buyList).SelectedIndex;
		if (selectedIndex < 0 || selectedIndex >= buyView.Count)
		{
			((Control)buyDetail).Text = "Pick a ship to see every shop and rental kiosk UEX lists for it.";
		}
		else
		{
			if (HiddenHangarShip.IsShipName(J.Str(buyView[selectedIndex], "name")))
			{
				List<string> hiddenLines = new List<string> { HiddenHangarShip.Name };
				hiddenLines.AddRange(HiddenHangarShip.DetailLines());
				((Control)buyDetail).Text = string.Join(Environment.NewLine, hiddenLines);
				return;
			}
			((Control)buyDetail).Text = string.Join(Environment.NewLine, ShipPrices.BuyLines(game.ShipPrices, buyView[selectedIndex]));
		}
	}

	private Panel BuildLoadoutSub()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Expected O, but got Unknown
		Panel val = new Panel
		{
			BackColor = UiTheme.Bg,
			Padding = new Padding(16)
		};
		Label val2 = ui.MakeLabel("Ship Loadout Planner", muted: false, ui.Name12);
		((Control)val2).Location = new Point(16, 16);
		Label val3 = ui.MakeLabel("Simulate power pips (with per-item minimums), ship weapons, estimated cooling, life support, per-material crafting quality,\nand MOLE mining heads + modules. Save and load presets in my-settings.", muted: true, ui.Body);
		((Control)val3).Location = new Point(16, 48);
		Button val4 = ui.MakeButton("Open Loadout planner", primary: true, 190, 36);
		((Control)val4).Location = new Point(16, 104);
		((Control)val4).Click += delegate
		{
			OpenLoadoutPlanner?.Invoke();
		};
		Loadout.StripSettings stripSettings = Loadout.ReadStripSettings(SettingsStore.SettingsFile(root, "loadout-overlay.json"));
		CheckBox chkStrip = ui.MakeCheck("Show top cooling & life-support overlay strip", stripSettings.Show);
		((Control)chkStrip).Location = new Point(16, 156);
		chkStrip.CheckedChanged += delegate
		{
			Loadout.SaveStripSettings(SettingsStore.SettingsFile(root, "loadout-overlay.json"), chkStrip.Checked, stripSettings.Monitor, stripSettings.Last.HasValue ? stripSettings.Last.Value.GetRawText() : null);
			ToggleLoadoutStrip?.Invoke(chkStrip.Checked);
		};
		((Control)val).Controls.AddRange((Control[])(object)new Control[4]
		{
			(Control)val2,
			(Control)val3,
			(Control)val4,
			(Control)chkStrip
		});
		return val;
	}
}
