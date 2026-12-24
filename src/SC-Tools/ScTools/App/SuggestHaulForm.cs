using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class SuggestHaulForm : Form
{
	private readonly UiTheme ui;

	private readonly GameData game;

	private readonly List<HaulShips.Choice> shipChoices;

	private readonly List<TradeTerminal> startTerms;

	private readonly TextBox tCapital;

	private readonly TextBox tCustomScu;

	private readonly TextBox tOut;

	private readonly ComboBox cShip;

	private readonly ComboBox cLegs;

	private readonly ComboBox cStart;

	private readonly CheckBox chkAutoLoad;

	public SuggestHaulForm(UiTheme ui, GameData game, List<HangarRow> hangarRows)
	{
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Expected O, but got Unknown
		this.ui = ui;
		this.game = game;
		shipChoices = HaulShips.Choices(game.Ships, hangarRows);
		startTerms = game.Trade?.BuyTerminals ?? new List<TradeTerminal>();
		Text = "Suggest a haul (UEX trade planner)";
		StartPosition = (FormStartPosition)4;
		ClientSize = new Size(880, 600);
		MinimumSize = new Size(760, 480);
		BackColor = UiTheme.Bg;
		ForeColor = UiTheme.Text;
		Font = ui.Body;
		Panel val = new Panel
		{
			Dock = (DockStyle)1,
			Height = 136,
			BackColor = UiTheme.Panel,
			Padding = new Padding(12)
		};
		Label val2 = ui.MakeLabel("Starting capital (aUEC):");
		((Control)val2).Location = new Point(12, 10);
		tCapital = ui.MakeTextBox();
		((Control)tCapital).Location = new Point(12, 30);
		((Control)tCapital).Width = 150;
		((Control)tCapital).Text = "500000";
		Label val3 = ui.MakeLabel("Ship (or type SCU):");
		((Control)val3).Location = new Point(172, 10);
		cShip = ui.MakeComboBox();
		((Control)cShip).Location = new Point(172, 30);
		((Control)cShip).Width = 260;
		cShip.Items.Add((object)"(Custom SCU)");
		foreach (HaulShips.Choice shipChoice in shipChoices)
		{
			cShip.Items.Add((object)shipChoice.Label);
		}
		((ListControl)cShip).SelectedIndex = ((shipChoices.Count > 0) ? 1 : 0);
		cShip.SelectedIndexChanged += delegate
		{
			if (((ListControl)cShip).SelectedIndex > 0)
			{
				((Control)tCustomScu).Text = shipChoices[((ListControl)cShip).SelectedIndex - 1].Cargo.ToString(CultureInfo.InvariantCulture);
			}
		};
		Label val4 = ui.MakeLabel("Cargo SCU:");
		((Control)val4).Location = new Point(442, 10);
		tCustomScu = ui.MakeTextBox();
		((Control)tCustomScu).Location = new Point(442, 30);
		((Control)tCustomScu).Width = 80;
		((Control)tCustomScu).Text = ((shipChoices.Count > 0) ? shipChoices[0].Cargo.ToString(CultureInfo.InvariantCulture) : "96");
		Label val5 = ui.MakeLabel("Max legs:");
		((Control)val5).Location = new Point(532, 10);
		cLegs = ui.MakeComboBox();
		((Control)cLegs).Location = new Point(532, 30);
		((Control)cLegs).Width = 65;
		for (int i = 1; i <= 5; i++)
		{
			cLegs.Items.Add((object)i.ToString(CultureInfo.InvariantCulture));
		}
		((ListControl)cLegs).SelectedIndex = 2;
		Label val6 = ui.MakeLabel("Start terminal:");
		((Control)val6).Location = new Point(608, 10);
		cStart = ui.MakeComboBox();
		((Control)cStart).Location = new Point(608, 30);
		((Control)cStart).Width = 250;
		cStart.Items.Add((object)"Anywhere");
		foreach (TradeTerminal startTerm in startTerms)
		{
			cStart.Items.Add((object)(startTerm.Name + " (" + startTerm.System + ")" + (startTerm.AutoLoad ? " [auto-load]" : "")));
		}
		((ListControl)cStart).SelectedIndex = 0;
		chkAutoLoad = ui.MakeCheck("Auto-load stations only (both buy and sell terminals support auto-load)");
		((Control)chkAutoLoad).Location = new Point(12, 68);
		Button val7 = ui.MakeButton("Suggest", primary: true, 130);
		((Control)val7).Location = new Point(12, 96);
		((Control)val7).Click += delegate
		{
			RunPlanner();
		};
		Button val8 = ui.MakeButton("Close", primary: false, 96);
		((Control)val8).Location = new Point(762, 96);
		((Control)val8).Click += delegate
		{
			Close();
		};
		((Control)val).Controls.AddRange((Control[])(object)new Control[13]
		{
			(Control)val2,
			(Control)tCapital,
			(Control)val3,
			(Control)cShip,
			(Control)val4,
			(Control)tCustomScu,
			(Control)val5,
			(Control)cLegs,
			(Control)val6,
			(Control)cStart,
			(Control)chkAutoLoad,
			(Control)val7,
			(Control)val8
		});
		tOut = ui.MakeTextBox(multiline: true, readOnly: true);
		((Control)tOut).Dock = (DockStyle)5;
		((Control)tOut).Font = ui.Mono;
		Controls.Add((Control)(object)tOut);
		Controls.Add((Control)(object)val);
		AcceptButton = (IButtonControl)(object)val7;
		RunPlanner();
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
		int startTerminalId = ((((ListControl)cStart).SelectedIndex > 0) ? startTerms[((ListControl)cStart).SelectedIndex - 1].Id : 0);
		bool @checked = chkAutoLoad.Checked;
		List<Trade.HaulPlan> plans = Trade.Plans(game.Trade, result.Value, result2, new Trade.HaulOptions
		{
			MaxLegs = maxLegs,
			StartTerminalId = startTerminalId,
			Top = 5,
			AutoLoadOnly = @checked
		});
		List<string> values = Trade.PlanLines(game.Trade, plans, result.Value, result2, maxLegs, @checked);
		((Control)tOut).Text = string.Join(Environment.NewLine, values);
	}
}
