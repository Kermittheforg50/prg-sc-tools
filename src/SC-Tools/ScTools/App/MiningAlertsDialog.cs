using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class MiningAlertsDialog : Form
{
	private static readonly (string Hex, string Name)[] Palette = new(string, string)[6]
	{
		("#7CFC9A", "Green"),
		("#FFD27F", "Gold"),
		("#38D0DE", "Cyan"),
		("#FF8C69", "Coral"),
		("#E0A0FF", "Violet"),
		("#FFFFFF", "White")
	};

	private readonly string root;

	private readonly UiTheme ui;

	private readonly List<Scannable> scannables;

	private readonly List<Tuple<string, string>> sounds;

	private readonly CheckedListBox tagList;

	private readonly CheckBox chkGlow;

	private readonly CheckBox chkFlash;

	private readonly CheckBox chkColor;

	private readonly CheckBox chkBigger;

	private readonly CheckBox chkSound;

	private readonly ComboBox cColor;

	private readonly ComboBox cSound;

	private readonly NumericUpDown nBigger;

	private readonly NumericUpDown nVol;

	public MiningAlertsDialog(string root, UiTheme ui)
	{
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Expected O, but got Unknown
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		//IL_027f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Expected O, but got Unknown
		//IL_0443: Unknown result type (might be due to invalid IL or missing references)
		//IL_0448: Unknown result type (might be due to invalid IL or missing references)
		//IL_045a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0462: Unknown result type (might be due to invalid IL or missing references)
		//IL_046f: Unknown result type (might be due to invalid IL or missing references)
		//IL_047f: Unknown result type (might be due to invalid IL or missing references)
		//IL_048c: Unknown result type (might be due to invalid IL or missing references)
		//IL_04be: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ea: Expected O, but got Unknown
		//IL_0601: Unknown result type (might be due to invalid IL or missing references)
		//IL_0606: Unknown result type (might be due to invalid IL or missing references)
		//IL_061b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0623: Unknown result type (might be due to invalid IL or missing references)
		//IL_062e: Unknown result type (might be due to invalid IL or missing references)
		//IL_063b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0648: Unknown result type (might be due to invalid IL or missing references)
		//IL_0676: Unknown result type (might be due to invalid IL or missing references)
		//IL_0681: Unknown result type (might be due to invalid IL or missing references)
		//IL_068c: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a2: Expected O, but got Unknown
		MiningAlertsDialog miningAlertsDialog = this;
		this.root = root;
		this.ui = ui;
		scannables = Drawer.ReadScannables(root);
		sounds = Drawer.SoundChoices(SettingsStore.SettingsDir(root));
		List<string> tags = Drawer.ReadTags(SettingsStore.SettingsFile(root, "mining-tags.json"));
		MiningAlerts miningAlerts = Drawer.ReadAlerts(root);
		Text = "Mining Overlay - Alert & Mineral Tag Settings";
		StartPosition = (FormStartPosition)4;
		FormBorderStyle = (FormBorderStyle)3;
		MaximizeBox = false;
		MinimizeBox = false;
		ClientSize = new Size(760, 520);
		BackColor = UiTheme.Bg;
		ForeColor = UiTheme.Text;
		Font = ui.Body;
		Label val = ui.MakeLabel("Tagged minerals / scannables (alert when scanned):", muted: false, ui.Bold);
		((Control)val).Location = new Point(14, 12);
		tagList = new CheckedListBox
		{
			Location = new Point(14, 36),
			Size = new Size(340, 412),
			CheckOnClick = true,
			BackColor = UiTheme.Panel,
			ForeColor = UiTheme.Text,
			BorderStyle = (BorderStyle)1,
			Font = ui.Body,
			IntegralHeight = false
		};
		foreach (Scannable scannable in scannables)
		{
			bool flag = Drawer.Tagged(tags, scannable.Key);
			tagList.Items.Add((object)(scannable.Name + ((scannable.Note != "") ? ("  (" + scannable.Note + ")") : "")), flag);
		}
		Button val2 = ui.MakeButton("Clear all tags", primary: false, 120, 28);
		((Control)val2).Location = new Point(14, 456);
		((Control)val2).Click += delegate
		{
			for (int k = 0; k < miningAlertsDialog.tagList.Items.Count; k++)
			{
				miningAlertsDialog.tagList.SetItemChecked(k, false);
			}
		};
		Panel val3 = new Panel
		{
			Location = new Point(370, 36),
			Size = new Size(374, 412),
			BackColor = UiTheme.Panel,
			Padding = new Padding(14)
		};
		Label val4 = ui.MakeLabel("Alert effects (shared with Side Drawer):", muted: false, ui.Bold);
		((Control)val4).Location = new Point(370, 12);
		chkGlow = ui.MakeCheck("Glow border", miningAlerts.Glow);
		((Control)chkGlow).Location = new Point(14, 16);
		chkFlash = ui.MakeCheck("Flash highlight", miningAlerts.Flash);
		((Control)chkFlash).Location = new Point(14, 48);
		chkColor = ui.MakeCheck("Highlight text colour:", miningAlerts.Color);
		((Control)chkColor).Location = new Point(14, 80);
		cColor = ui.MakeComboBox();
		((Control)cColor).Location = new Point(200, 78);
		((Control)cColor).Width = 154;
		int selectedIndex = 0;
		for (int i = 0; i < Palette.Length; i++)
		{
			cColor.Items.Add((object)(Palette[i].Name + " (" + Palette[i].Hex + ")"));
			if (string.Equals(Palette[i].Hex, miningAlerts.TextColor, StringComparison.OrdinalIgnoreCase))
			{
				selectedIndex = i;
			}
		}
		((ListControl)cColor).SelectedIndex = selectedIndex;
		chkBigger = ui.MakeCheck("Bigger text (%):", miningAlerts.Bigger);
		((Control)chkBigger).Location = new Point(14, 118);
		nBigger = new NumericUpDown
		{
			Location = new Point(200, 116),
			Width = 80,
			Minimum = 110m,
			Maximum = 250m,
			Increment = 10m,
			Value = Math.Max(110, Math.Min(250, (int)Math.Round(miningAlerts.BiggerScale * 100.0))),
			BackColor = UiTheme.PanelHi,
			ForeColor = UiTheme.Text,
			Font = ui.Body
		};
		chkSound = ui.MakeCheck("Play alert sound:", miningAlerts.Sound);
		((Control)chkSound).Location = new Point(14, 158);
		cSound = ui.MakeComboBox();
		((Control)cSound).Location = new Point(14, 186);
		((Control)cSound).Width = 340;
		int selectedIndex2 = 0;
		for (int j = 0; j < sounds.Count; j++)
		{
			cSound.Items.Add((object)sounds[j].Item2);
			if (string.Equals(sounds[j].Item1, miningAlerts.SoundFile, StringComparison.OrdinalIgnoreCase))
			{
				selectedIndex2 = j;
			}
		}
		if (cSound.Items.Count > 0)
		{
			((ListControl)cSound).SelectedIndex = selectedIndex2;
		}
		Label val5 = ui.MakeLabel("Sound volume (%):");
		((Control)val5).Location = new Point(14, 228);
		nVol = new NumericUpDown
		{
			Location = new Point(200, 224),
			Width = 80,
			Minimum = 0m,
			Maximum = 100m,
			Increment = 10m,
			Value = Math.Max(0, Math.Min(100, (int)Math.Round(miningAlerts.Volume * 100.0))),
			BackColor = UiTheme.PanelHi,
			ForeColor = UiTheme.Text,
			Font = ui.Body
		};
		Button val6 = ui.MakeButton("Test alert & sound", primary: false, 165);
		((Control)val6).Location = new Point(14, 276);
		((Control)val6).Click += delegate
		{
			AlertPreview.ShowSample(root, ui, miningAlertsDialog.CurrentAlerts());
		};
		Button val7 = ui.MakeButton("Test sound only", primary: false, 145);
		((Control)val7).Location = new Point(190, 276);
		((Control)val7).Click += delegate
		{
			AlertPreview.ShowSample(root, ui, miningAlertsDialog.CurrentAlerts(), "sound");
		};
		Label val8 = ui.MakeLabel("Changes apply live to Mining Overlay and the Side Drawer.", muted: true, ui.Small);
		((Control)val8).Location = new Point(14, 330);
		((Control)val8).MaximumSize = new Size(344, 0);
		((Control)val3).Controls.AddRange((Control[])(object)new Control[13]
		{
			(Control)chkGlow,
			(Control)chkFlash,
			(Control)chkColor,
			(Control)cColor,
			(Control)chkBigger,
			(Control)nBigger,
			(Control)chkSound,
			(Control)cSound,
			(Control)val5,
			(Control)nVol,
			(Control)val6,
			(Control)val7,
			(Control)val8
		});
		Button val9 = ui.MakeButton("Save", primary: true, 96);
		((Control)val9).Location = new Point(544, 474);
		((Control)val9).Click += delegate
		{
			miningAlertsDialog.SaveAll();
			((Form)miningAlertsDialog).DialogResult = (DialogResult)1;
			((Form)miningAlertsDialog).Close();
		};
		Button val10 = ui.MakeButton("Cancel", primary: false, 96);
		((Control)val10).Location = new Point(648, 474);
		val10.DialogResult = (DialogResult)2;
		Controls.AddRange((Control[])(object)new Control[7]
		{
			(Control)val,
			(Control)tagList,
			(Control)val2,
			(Control)val4,
			(Control)val3,
			(Control)val9,
			(Control)val10
		});
		AcceptButton = (IButtonControl)(object)val9;
		CancelButton = (IButtonControl)(object)val10;
	}

	private MiningAlerts CurrentAlerts()
	{
		int num = Math.Max(0, Math.Min(Palette.Length - 1, ((ListControl)cColor).SelectedIndex));
		string soundFile = ((((ListControl)cSound).SelectedIndex >= 0 && ((ListControl)cSound).SelectedIndex < sounds.Count) ? sounds[((ListControl)cSound).SelectedIndex].Item1 : "sounds\\chime.wav");
		return new MiningAlerts
		{
			Glow = chkGlow.Checked,
			Flash = chkFlash.Checked,
			Color = chkColor.Checked,
			TextColor = Palette[num].Hex,
			Bigger = chkBigger.Checked,
			BiggerScale = Math.Round((double)nBigger.Value / 100.0, 2),
			Sound = chkSound.Checked,
			SoundFile = soundFile,
			Volume = Math.Round((double)nVol.Value / 100.0, 2)
		};
	}

	private void SaveAll()
	{
		SettingsStore.EnsureSettingsDir(root);
		List<string> list = new List<string>();
		for (int i = 0; i < scannables.Count && i < tagList.Items.Count; i++)
		{
			if (tagList.GetItemChecked(i))
			{
				list.Add(scannables[i].Key);
			}
		}
		Drawer.WriteTags(SettingsStore.SettingsFile(root, "mining-tags.json"), list);
		MiningAlerts miningAlerts = CurrentAlerts();
		string path = SettingsStore.SettingsFile(root, "mining-overlay.config.json");
		string defaultsPath = Path.Combine(root, "tools", "mining-overlay", "config.default.json");
		Drawer.SaveChangedKey(path, defaultsPath, "alerts.glow", miningAlerts.Glow);
		Drawer.SaveChangedKey(path, defaultsPath, "alerts.flash", miningAlerts.Flash);
		Drawer.SaveChangedKey(path, defaultsPath, "alerts.color", miningAlerts.Color);
		Drawer.SaveChangedKey(path, defaultsPath, "alerts.textColor", miningAlerts.TextColor);
		Drawer.SaveChangedKey(path, defaultsPath, "alerts.bigger", miningAlerts.Bigger);
		Drawer.SaveChangedKey(path, defaultsPath, "alerts.biggerScale", miningAlerts.BiggerScale);
		Drawer.SaveChangedKey(path, defaultsPath, "alerts.sound", miningAlerts.Sound);
		Drawer.SaveChangedKey(path, defaultsPath, "alerts.soundFile", miningAlerts.SoundFile);
		Drawer.SaveChangedKey(path, defaultsPath, "alerts.volume", miningAlerts.Volume);
	}
}
