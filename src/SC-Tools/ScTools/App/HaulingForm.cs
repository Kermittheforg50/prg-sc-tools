using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class HaulingForm : Form
{
	private readonly string root;

	private readonly UiTheme ui;

	private readonly GameData game;

	private readonly Action openSuggest;

	private List<HaulLoad> loads;

	private bool suppressCheck;

	private readonly CheckedListBox list;

	private readonly Label lblTotals;

	private readonly Label lblNote;

	private readonly TextBox tCom;

	private readonly TextBox tScu;

	private readonly TextBox tPaid;

	private readonly TextBox tSell;

	private readonly ComboBox cDest;

	public HaulingForm(string root, UiTheme ui, GameData game, Action openSuggest)
	{
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Expected O, but got Unknown
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Expected O, but got Unknown
		//IL_0475: Unknown result type (might be due to invalid IL or missing references)
		//IL_047a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0481: Unknown result type (might be due to invalid IL or missing references)
		//IL_0488: Unknown result type (might be due to invalid IL or missing references)
		//IL_0493: Unknown result type (might be due to invalid IL or missing references)
		//IL_049e: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bd: Expected O, but got Unknown
		//IL_04ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d4: Expected O, but got Unknown
		//IL_04eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_050a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0511: Unknown result type (might be due to invalid IL or missing references)
		//IL_051d: Expected O, but got Unknown
		HaulingForm haulingForm = this;
		this.root = root;
		this.ui = ui;
		this.game = game;
		this.openSuggest = openSuggest;
		loads = Hauling.ReadHauling(SettingsStore.SettingsFile(root, "hauling.json"), out var _);
		Text = "Hauling manager";
		StartPosition = (FormStartPosition)4;
		ClientSize = new Size(860, 560);
		MinimumSize = new Size(760, 480);
		BackColor = UiTheme.Bg;
		ForeColor = UiTheme.Text;
		Font = ui.Body;
		Panel val = new Panel
		{
			Dock = (DockStyle)1,
			Height = 112,
			BackColor = UiTheme.Panel,
			Padding = new Padding(12)
		};
		Label val2 = ui.MakeLabel("Commodity:");
		((Control)val2).Location = new Point(12, 10);
		tCom = ui.MakeTextBox();
		((Control)tCom).Location = new Point(12, 30);
		((Control)tCom).Width = 175;
		Label val3 = ui.MakeLabel("SCU:");
		((Control)val3).Location = new Point(195, 10);
		tScu = ui.MakeTextBox();
		((Control)tScu).Location = new Point(195, 30);
		((Control)tScu).Width = 70;
		Label val4 = ui.MakeLabel("Destination:");
		((Control)val4).Location = new Point(273, 10);
		cDest = new ComboBox
		{
			Location = new Point(273, 30),
			Width = 200,
			BackColor = UiTheme.PanelHi,
			ForeColor = UiTheme.Text,
			FlatStyle = (FlatStyle)0,
			Font = ui.Body
		};
		foreach (string item in Hauling.Destinations(game.UexPrices))
		{
			cDest.Items.Add((object)item);
		}
		Label val5 = ui.MakeLabel("Paid (aUEC, opt):");
		((Control)val5).Location = new Point(481, 10);
		tPaid = ui.MakeTextBox();
		((Control)tPaid).Location = new Point(481, 30);
		((Control)tPaid).Width = 115;
		Label val6 = ui.MakeLabel("Your sell/SCU (opt):");
		((Control)val6).Location = new Point(604, 10);
		tSell = ui.MakeTextBox();
		((Control)tSell).Location = new Point(604, 30);
		((Control)tSell).Width = 115;
		Button val7 = ui.MakeButton("Add load", primary: true, 105, 30);
		((Control)val7).Location = new Point(12, 68);
		((Control)val7).Click += delegate
		{
			haulingForm.AddOrUpdate(update: false);
		};
		Button val8 = ui.MakeButton("Update selected", primary: false, 136, 30);
		((Control)val8).Location = new Point(124, 68);
		((Control)val8).Click += delegate
		{
			haulingForm.AddOrUpdate(update: true);
		};
		Button val9 = ui.MakeButton("Remove", primary: false, 90, 30);
		((Control)val9).Location = new Point(268, 68);
		((Control)val9).Click += delegate
		{
			haulingForm.RemoveSelected();
		};
		Button val10 = ui.MakeButton("Clear delivered", primary: false, 132, 30);
		((Control)val10).Location = new Point(366, 68);
		((Control)val10).Click += delegate
		{
			haulingForm.loads.RemoveAll((HaulLoad l) => l.Delivered);
			haulingForm.Save();
			haulingForm.RefreshList();
		};
		Button val11 = ui.MakeButton("Suggest a haul...", primary: true, 150, 30);
		((Control)val11).Location = new Point(692, 68);
		((Control)val11).Click += delegate
		{
			openSuggest?.Invoke();
		};
		((Control)val).Controls.AddRange((Control[])(object)new Control[15]
		{
			(Control)val2,
			(Control)tCom,
			(Control)val3,
			(Control)tScu,
			(Control)val4,
			(Control)cDest,
			(Control)val5,
			(Control)tPaid,
			(Control)val6,
			(Control)tSell,
			(Control)val7,
			(Control)val8,
			(Control)val9,
			(Control)val10,
			(Control)val11
		});
		list = new CheckedListBox
		{
			Dock = (DockStyle)5,
			CheckOnClick = true,
			BackColor = UiTheme.Bg,
			ForeColor = UiTheme.Text,
			BorderStyle = (BorderStyle)1,
			Font = ui.Body,
			IntegralHeight = false
		};
		list.ItemCheck += (ItemCheckEventHandler)delegate(object? s, ItemCheckEventArgs e)
		{
			//IL_0046: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Invalid comparison between Unknown and I4
			if (!haulingForm.suppressCheck && e.Index >= 0 && e.Index < haulingForm.loads.Count)
			{
				haulingForm.loads[e.Index].Delivered = (int)e.NewValue == 1;
				haulingForm.Save();
				if (((Control)haulingForm).IsHandleCreated && !((Control)haulingForm).IsDisposed)
				{
					try
					{
						((Control)haulingForm).BeginInvoke((Action)haulingForm.UpdateTotals);
						return;
					}
					catch
					{
						return;
					}
				}
				haulingForm.UpdateTotals();
			}
		};
		((ListBox)list).SelectedIndexChanged += delegate
		{
			haulingForm.FillEditorFromSelection();
		};
		Panel val12 = new Panel
		{
			Dock = (DockStyle)2,
			Height = 64,
			BackColor = UiTheme.Panel,
			Padding = new Padding(12, 8, 12, 8)
		};
		lblTotals = ui.MakeLabel("", muted: false, ui.Bold);
		((Control)lblTotals).Location = new Point(12, 8);
		lblNote = ui.MakeLabel("Prices from UEX (" + (game.UexPrices?.Date ?? "unknown") + "). Check the terminal in game.", muted: true, ui.Small);
		((Control)lblNote).Location = new Point(12, 34);
		Button val13 = ui.MakeButton("Close", primary: false, 90, 30);
		((Control)val13).Location = new Point(752, 16);
		((Control)val13).Click += delegate
		{
			((Form)haulingForm).Close();
		};
		((Control)val12).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)lblTotals,
			(Control)lblNote,
			(Control)val13
		});
		Controls.Add((Control)(object)list);
		Controls.Add((Control)(object)val);
		Controls.Add((Control)(object)val12);
		RefreshList();
	}

	private void Save()
	{
		SettingsStore.WriteTextSafe(SettingsStore.SettingsFile(root, "hauling.json"), Hauling.ToJson(loads));
	}

	private void AddOrUpdate(bool update)
	{
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		int selectedIndex = ((ListControl)list).SelectedIndex;
		string id = ((update && selectedIndex >= 0 && selectedIndex < loads.Count) ? loads[selectedIndex].Id : "");
		bool delivered = update && selectedIndex >= 0 && selectedIndex < loads.Count && loads[selectedIndex].Delivered;
		string error;
		HaulLoad haulLoad = Hauling.NewLoad(((Control)tCom).Text, ((Control)tScu).Text, ((Control)cDest).Text, out error, id, delivered, ((Control)tPaid).Text, ((Control)tSell).Text);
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
		Save();
		RefreshList();
		if (!update)
		{
			((TextBoxBase)tCom).Clear();
			((TextBoxBase)tScu).Clear();
			((TextBoxBase)tPaid).Clear();
			((TextBoxBase)tSell).Clear();
		}
	}

	private void RemoveSelected()
	{
		int selectedIndex = ((ListControl)list).SelectedIndex;
		if (selectedIndex >= 0 && selectedIndex < loads.Count)
		{
			loads.RemoveAt(selectedIndex);
			Save();
			RefreshList();
		}
	}

	private void FillEditorFromSelection()
	{
		int selectedIndex = ((ListControl)list).SelectedIndex;
		if (selectedIndex >= 0 && selectedIndex < loads.Count)
		{
			HaulLoad haulLoad = loads[selectedIndex];
			((Control)tCom).Text = haulLoad.Commodity;
			((Control)tScu).Text = haulLoad.Scu.ToString(CultureInfo.InvariantCulture);
			((Control)cDest).Text = haulLoad.Destination;
			((Control)tPaid).Text = (haulLoad.Paid.HasValue ? haulLoad.Paid.Value.ToString(CultureInfo.InvariantCulture) : "");
			((Control)tSell).Text = (haulLoad.SellPrice.HasValue ? haulLoad.SellPrice.Value.ToString(CultureInfo.InvariantCulture) : "");
		}
	}

	private void RefreshList()
	{
		suppressCheck = true;
		((ListBox)list).BeginUpdate();
		list.Items.Clear();
		foreach (HaulLoad load in loads)
		{
			string text = Hauling.EstimateText(Hauling.Estimate(game.UexPrices, load));
			string text2 = load.Scu + " SCU " + load.Commodity + "  ->  " + load.Destination + ((text != "") ? ("   |   " + text) : "");
			list.Items.Add((object)text2, load.Delivered);
		}
		((ListBox)list).EndUpdate();
		suppressCheck = false;
		UpdateTotals();
	}

	private void UpdateTotals()
	{
		int num = loads.Count((HaulLoad l) => l.Delivered);
		int num2 = loads.Where((HaulLoad l) => !l.Delivered).Sum((HaulLoad l) => l.Scu);
		Hauling.MoneyTotals moneyTotals = Hauling.Totals(game.UexPrices, loads);
		Text = "Hauling manager - " + loads.Count + " loads, " + num + " delivered, " + num2 + " SCU left";
		((Control)lblTotals).Text = "Totals: Paid " + Fmt.Auec(moneyTotals.Paid) + " aUEC  |  Est. payout " + Fmt.Auec(moneyTotals.Payout) + " aUEC  |  Est. profit " + Fmt.Auec(moneyTotals.Profit, sign: true) + " aUEC" + ((moneyTotals.Unknown > 0) ? ("  (" + moneyTotals.Unknown + " without price)") : "");
	}
}
