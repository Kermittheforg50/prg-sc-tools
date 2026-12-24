using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class UpdateDialog : Form
{
	private readonly string root;

	private readonly AppUpdateInfo info;

	private readonly Button bUpdate;

	private readonly Button bLater;

	private readonly Label lblStatus;

	private readonly CancellationTokenSource cts = new CancellationTokenSource();

	public UpdateDialog(string root, UiTheme ui, AppUpdateInfo info)
	{
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Expected O, but got Unknown
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Expected O, but got Unknown
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Expected O, but got Unknown
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Expected O, but got Unknown
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Expected O, but got Unknown
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Expected O, but got Unknown
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0253: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_0270: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_027e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0289: Unknown result type (might be due to invalid IL or missing references)
		//IL_028b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0297: Expected O, but got Unknown
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ae: Expected O, but got Unknown
		//IL_02b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c1: Expected O, but got Unknown
		//IL_02f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0306: Unknown result type (might be due to invalid IL or missing references)
		//IL_030d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0314: Unknown result type (might be due to invalid IL or missing references)
		//IL_031f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0321: Unknown result type (might be due to invalid IL or missing references)
		//IL_032d: Expected O, but got Unknown
		UpdateDialog updateDialog = this;
		this.root = root;
		this.info = info;
		Text = "SC Tools Update Available";
		StartPosition = (FormStartPosition)4;
		FormBorderStyle = (FormBorderStyle)3;
		MaximizeBox = false;
		MinimizeBox = false;
		BackColor = UiTheme.Bg;
		ForeColor = UiTheme.Text;
		Font = ui.Body;
		ClientSize = new Size(Math.Max(540, ui.S(540)), Math.Max(400, ui.S(400)));
		TableLayoutPanel val = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			Padding = new Padding(16),
			ColumnCount = 1,
			RowCount = 4,
			BackColor = UiTheme.Bg
		};
		val.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		val.RowStyles.Add(new RowStyle((SizeType)2, 100f));
		val.RowStyles.Add(new RowStyle((SizeType)0));
		Label val2 = ui.MakeLabel("SC Tools " + info.LatestVersion + " is available!", muted: false, ui.Name12);
		((Control)val2).ForeColor = UiTheme.Accent;
		((Control)val2).Margin = new Padding(0, 0, 0, 4);
		Label val3 = ui.MakeLabel("You are running SC Tools " + info.CurrentVersion + ". Clicking Update & Restart downloads the release and updates SC Tools while keeping your my-settings folder untouched.", muted: true, ui.Small);
		((Control)val3).MaximumSize = new Size(ClientSize.Width - 36, 0);
		((Control)val3).Margin = new Padding(0, 0, 0, 10);
		TextBox val4 = ui.MakeTextBox(multiline: true, readOnly: true);
		((Control)val4).Dock = (DockStyle)5;
		((Control)val4).Text = (string.IsNullOrWhiteSpace(info.ReleaseNotes) ? "Release notes are available on GitHub: https://github.com/Kermittheforg50/prg-sc-tools" : info.ReleaseNotes.Replace("\r\n", "\n").Replace("\n", Environment.NewLine));
		((Control)val4).Margin = new Padding(0, 0, 0, 10);
		TableLayoutPanel val5 = new TableLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoSize = true,
			ColumnCount = 2,
			RowCount = 1,
			BackColor = UiTheme.Bg,
			Margin = new Padding(0)
		};
		val5.ColumnStyles.Add(new ColumnStyle((SizeType)2, 100f));
		val5.ColumnStyles.Add(new ColumnStyle((SizeType)0));
		lblStatus = ui.MakeLabel("", muted: true, ui.Small);
		((Control)lblStatus).Anchor = (AnchorStyles)4;
		((Control)lblStatus).Margin = new Padding(0, 6, 8, 0);
		FlowLayoutPanel val6 = new FlowLayoutPanel
		{
			AutoSize = true,
			FlowDirection = (FlowDirection)2,
			WrapContents = false,
			BackColor = UiTheme.Bg,
			Margin = new Padding(0)
		};
		bLater = ui.MakeButton("Later", primary: false, 96);
		((Control)bLater).Click += delegate
		{
			((Form)updateDialog).DialogResult = (DialogResult)2;
			((Form)updateDialog).Close();
		};
		bUpdate = ui.MakeButton("Update & Restart", primary: true, 156);
		((Control)bUpdate).Click += async delegate
		{
			((Control)updateDialog.bUpdate).Enabled = false;
			((Control)updateDialog.bLater).Enabled = false;
			Progress<string> progress = new Progress<string>(delegate(string msg)
			{
				if (!((Control)updateDialog).IsDisposed)
				{
					((Control)updateDialog.lblStatus).Text = msg;
				}
			});
			try
			{
				await Updater.DownloadAndLaunchAppUpdateAsync(root, info, progress, updateDialog.cts.Token);
				((Form)updateDialog).DialogResult = (DialogResult)1;
				((Form)updateDialog).Close();
			}
			catch (Exception ex)
			{
				if (!((Control)updateDialog).IsDisposed)
				{
					((Control)updateDialog.lblStatus).Text = "Update failed.";
					((Control)updateDialog.bUpdate).Enabled = true;
					((Control)updateDialog.bLater).Enabled = true;
					MessageBox.Show((IWin32Window)(object)updateDialog, "Could not install the update:\n\n" + ex.Message + "\n\nYou can also download it manually from:\nhttps://github.com/Kermittheforg50/prg-sc-tools", "SC Tools Update", (MessageBoxButtons)0, (MessageBoxIcon)48);
				}
			}
		};
		((Control)val6).Controls.Add((Control)(object)bLater);
		((Control)val6).Controls.Add((Control)(object)bUpdate);
		val5.Controls.Add((Control)(object)lblStatus, 0, 0);
		val5.Controls.Add((Control)(object)val6, 1, 0);
		val.Controls.Add((Control)(object)val2, 0, 0);
		val.Controls.Add((Control)(object)val3, 0, 1);
		val.Controls.Add((Control)(object)val4, 0, 2);
		val.Controls.Add((Control)(object)val5, 0, 3);
		Controls.Add((Control)(object)val);
		AcceptButton = (IButtonControl)(object)bUpdate;
		CancelButton = (IButtonControl)(object)bLater;
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			try
			{
				cts.Cancel();
				cts.Dispose();
			}
			catch
			{
			}
		}
		base.Dispose(disposing);
	}
}
