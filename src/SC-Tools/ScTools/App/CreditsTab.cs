using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class CreditsTab : Panel
{
	public CreditsTab(string root, UiTheme ui, GameData game)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Expected O, but got Unknown
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Expected O, but got Unknown
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Expected O, but got Unknown
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Expected O, but got Unknown
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Expected O, but got Unknown
		Dock = (DockStyle)5;
		BackColor = UiTheme.Bg;
		Padding = new Padding(14);
		FlowLayoutPanel val = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoScroll = true,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.Bg
		};
		foreach (CreditEntry credit in ToolsConfig.GetCredits(root, game))
		{
			Panel val2 = new Panel
			{
				Width = 840,
				AutoSize = true,
				MinimumSize = new Size(840, 64),
				BackColor = UiTheme.Panel,
				Padding = new Padding(14),
				Margin = new Padding(0, 0, 0, 10)
			};
			FlowLayoutPanel val3 = new FlowLayoutPanel
			{
				Dock = (DockStyle)5,
				AutoSize = true,
				FlowDirection = (FlowDirection)1,
				WrapContents = false,
				BackColor = UiTheme.Panel
			};
			((Control)val3).Controls.Add((Control)(object)ui.MakeLabel(credit.Title, muted: false, ui.Name12));
			if (!string.IsNullOrEmpty(credit.Url))
			{
				LinkLabel val4 = new LinkLabel
				{
					Text = credit.Url,
					AutoSize = true,
					UseMnemonic = false,
					LinkColor = UiTheme.Accent,
					ActiveLinkColor = UiTheme.Amber,
					Font = ui.Small
				};
				string url = credit.Url;
				val4.LinkClicked += (LinkLabelLinkClickedEventHandler)delegate
				{
					try
					{
						Process.Start(new ProcessStartInfo(url)
						{
							UseShellExecute = true
						});
					}
					catch
					{
					}
				};
				((Control)val3).Controls.Add((Control)(object)val4);
			}
			foreach (string line in credit.Lines)
			{
				Label val5 = ui.MakeLabel(line, muted: true, ui.Body);
				((Control)val5).MaximumSize = new Size(800, 0);
				((Control)val3).Controls.Add((Control)(object)val5);
			}
			((Control)val2).Controls.Add((Control)(object)val3);
			((Control)val).Controls.Add((Control)(object)val2);
		}
		Controls.Add((Control)(object)val);
	}
}
