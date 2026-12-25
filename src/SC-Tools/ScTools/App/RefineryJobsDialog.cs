using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class RefineryJobsDialog : Form
{
	private readonly string jobsPath;

	private readonly UiTheme ui;

	private List<RefineryJob> jobs;

	private readonly ListBox list;

	private readonly ComboBox cStation;

	private readonly TextBox tName;

	private readonly NumericUpDown nHours;

	private readonly NumericUpDown nMins;

	private readonly Timer refreshTimer;

	private readonly Func<TelemetryLiveState> getLive;

	private string lastAutoStation = "";

	private bool stationTouched;

	public RefineryJobsDialog(string root, UiTheme ui, Func<TelemetryLiveState> getLive = null)
	{
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Expected O, but got Unknown
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Expected O, but got Unknown
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Expected O, but got Unknown
		//IL_024b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_026a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0275: Unknown result type (might be due to invalid IL or missing references)
		//IL_0285: Unknown result type (might be due to invalid IL or missing references)
		//IL_0290: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b7: Expected O, but got Unknown
		//IL_02da: Unknown result type (might be due to invalid IL or missing references)
		//IL_02df: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0304: Unknown result type (might be due to invalid IL or missing references)
		//IL_0311: Unknown result type (might be due to invalid IL or missing references)
		//IL_031c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0327: Unknown result type (might be due to invalid IL or missing references)
		//IL_0332: Unknown result type (might be due to invalid IL or missing references)
		//IL_0343: Expected O, but got Unknown
		//IL_04ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0502: Unknown result type (might be due to invalid IL or missing references)
		//IL_050d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0514: Unknown result type (might be due to invalid IL or missing references)
		//IL_0520: Expected O, but got Unknown
		//IL_05c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_05de: Expected O, but got Unknown
		//IL_060e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0618: Expected O, but got Unknown
		this.ui = ui;
		this.getLive = getLive;
		jobsPath = SettingsStore.SettingsFile(root, "refinery-jobs.json");
		jobs = Drawer.ReadRefineryJobs(jobsPath).Jobs;
		Text = "Refinery Timer - Manage Jobs";
		StartPosition = (FormStartPosition)4;
		FormBorderStyle = (FormBorderStyle)3;
		MaximizeBox = false;
		MinimizeBox = false;
		ClientSize = new Size(700, 480);
		BackColor = UiTheme.Bg;
		ForeColor = UiTheme.Text;
		Font = ui.Body;
		Panel val = new Panel
		{
			Dock = (DockStyle)1,
			Height = 128,
			BackColor = UiTheme.Panel,
			Padding = new Padding(12)
		};
		Label val2 = ui.MakeLabel("Station:");
		((Control)val2).Location = new Point(12, 10);
		cStation = new ComboBox
		{
			Location = new Point(12, 32),
			Width = 250,
			BackColor = UiTheme.PanelHi,
			ForeColor = UiTheme.Text,
			FlatStyle = (FlatStyle)0,
			Font = ui.Body
		};
		string[] knownRefineryStations = Drawer.KnownRefineryStations;
		foreach (string text in knownRefineryStations)
		{
			cStation.Items.Add((object)text);
		}
		((ListControl)cStation).SelectedIndex = 0;
		cStation.DropDownStyle = (ComboBoxStyle)1;
		cStation.AutoCompleteMode = (AutoCompleteMode)3;
		cStation.AutoCompleteSource = (AutoCompleteSource)256;
		cStation.SelectionChangeCommitted += delegate
		{
			stationTouched = true;
		};
		((Control)cStation).KeyDown += (KeyEventHandler)delegate
		{
			stationTouched = true;
		};
		Label val3 = ui.MakeLabel("Job label (optional):");
		((Control)val3).Location = new Point(272, 10);
		tName = ui.MakeTextBox();
		((Control)tName).Location = new Point(272, 32);
		((Control)tName).Width = 170;
		Label val4 = ui.MakeLabel("Hours:");
		((Control)val4).Location = new Point(452, 10);
		nHours = new NumericUpDown
		{
			Location = new Point(452, 32),
			Width = 70,
			Minimum = 0m,
			Maximum = 999m,
			Value = 1m,
			BackColor = UiTheme.PanelHi,
			ForeColor = UiTheme.Text,
			Font = ui.Body
		};
		Label val5 = ui.MakeLabel("Minutes:");
		((Control)val5).Location = new Point(532, 10);
		nMins = new NumericUpDown
		{
			Location = new Point(532, 32),
			Width = 70,
			Minimum = 0m,
			Maximum = 59m,
			Value = 0m,
			BackColor = UiTheme.PanelHi,
			ForeColor = UiTheme.Text,
			Font = ui.Body
		};
		Button val6 = ui.MakeButton("Add job", primary: true, 96, 30);
		((Control)val6).Location = new Point(12, 76);
		((Control)val6).Click += delegate
		{
			AddOrUpdate(update: false);
		};
		Button val7 = ui.MakeButton("Update selected", primary: false, 134, 30);
		((Control)val7).Location = new Point(116, 76);
		((Control)val7).Click += delegate
		{
			AddOrUpdate(update: true);
		};
		Button val8 = ui.MakeButton("Remove selected", primary: false, 134, 30);
		((Control)val8).Location = new Point(258, 76);
		((Control)val8).Click += delegate
		{
			RemoveSelected();
		};
		Button val9 = ui.MakeButton("Clear ready", primary: false, 106, 30);
		((Control)val9).Location = new Point(400, 76);
		((Control)val9).Click += delegate
		{
			ClearReady();
		};
		Button val10 = ui.MakeButton("Clear all", primary: false, 88, 30);
		((Control)val10).Location = new Point(514, 76);
		((Control)val10).Click += delegate
		{
			ClearAll();
		};
		((Control)val).Controls.AddRange((Control[])(object)new Control[13]
		{
			(Control)val2,
			(Control)cStation,
			(Control)val3,
			(Control)tName,
			(Control)val4,
			(Control)nHours,
			(Control)val5,
			(Control)nMins,
			(Control)val6,
			(Control)val7,
			(Control)val8,
			(Control)val9,
			(Control)val10
		});
		list = ui.MakeListBox();
		((Control)list).Dock = (DockStyle)5;
		list.SelectedIndexChanged += delegate
		{
			FillFromSelected();
		};
		Panel val11 = new Panel
		{
			Dock = (DockStyle)2,
			Height = 46,
			BackColor = UiTheme.Panel,
			Padding = new Padding(12, 8, 12, 8)
		};
		Label val12 = ui.MakeLabel("Saved directly to my-settings\\refinery-jobs.json (live in Refinery Timer & Side Drawer).", muted: true, ui.Small);
		((Control)val12).Location = new Point(12, 14);
		Button val13 = ui.MakeButton("Close", primary: false, 88, 30);
		((Control)val13).Location = new Point(596, 8);
		((Control)val13).Click += delegate
		{
			Close();
		};
		((Control)val11).Controls.AddRange((Control[])(object)new Control[2]
		{
			(Control)val12,
			(Control)val13
		});
		Controls.Add((Control)(object)list);
		Controls.Add((Control)(object)val);
		Controls.Add((Control)(object)val11);
		RefreshList();
		refreshTimer = new Timer
		{
			Interval = 1000
		};
		AutoFillStation();
		refreshTimer.Tick += delegate
		{
			RefreshList(preserveSelection: true);
			AutoFillStation();
		};
		refreshTimer.Start();
		FormClosed += (FormClosedEventHandler)delegate
		{
			refreshTimer.Stop();
			((Component)(object)refreshTimer).Dispose();
		};
	}

	private void Save(List<RefineryJob> removed = null)
	{
		Drawer.SaveRefineryJobs(jobsPath, jobs, removed);
	}

	private void AddOrUpdate(bool update)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		string text = ((Control)cStation).Text.Trim();
		if (text == "")
		{
			MessageBox.Show((IWin32Window)(object)this, "Pick or type a refinery station.", "Refinery jobs", (MessageBoxButtons)0, (MessageBoxIcon)48);
			return;
		}
		long num = (long)nHours.Value * 3600 + (long)nMins.Value * 60;
		if (num <= 0)
		{
			MessageBox.Show((IWin32Window)(object)this, "Set a duration of at least 1 minute.", "Refinery jobs", (MessageBoxButtons)0, (MessageBoxIcon)48);
			return;
		}
		long finishUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + num;
		string @short = Drawer.ShortStationName(text);
		int selectedIndex = ((ListControl)list).SelectedIndex;
		if (update && selectedIndex >= 0 && selectedIndex < jobs.Count)
		{
			jobs[selectedIndex].Station = text;
			jobs[selectedIndex].Short = @short;
			jobs[selectedIndex].Name = ((Control)tName).Text.Trim();
			jobs[selectedIndex].FinishUnix = finishUnix;
		}
		else
		{
			jobs.Add(new RefineryJob
			{
				Id = Guid.NewGuid().ToString("N"),
				Station = text,
				Short = @short,
				Name = ((Control)tName).Text.Trim(),
				FinishUnix = finishUnix
			});
		}
		jobs = jobs.OrderBy((RefineryJob j) => j.FinishUnix).ToList();
		Save();
		RefreshList();
		if (!update)
		{
			((TextBoxBase)tName).Clear();
		}
	}

	private void RemoveSelected()
	{
		int selectedIndex = ((ListControl)list).SelectedIndex;
		if (selectedIndex >= 0 && selectedIndex < jobs.Count)
		{
			List<RefineryJob> removed = new List<RefineryJob> { jobs[selectedIndex] };
			jobs.RemoveAt(selectedIndex);
			Save(removed);
			RefreshList();
		}
	}

	private void ClearReady()
	{
		long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		List<RefineryJob> list = jobs.Where((RefineryJob j) => j.FinishUnix <= now).ToList();
		if (list.Count != 0)
		{
			jobs = jobs.Where((RefineryJob j) => j.FinishUnix > now).ToList();
			Save(list);
			RefreshList();
		}
	}

	private void ClearAll()
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Invalid comparison between Unknown and I4
		if (jobs.Count != 0 && (int)MessageBox.Show((IWin32Window)(object)this, "Clear all " + jobs.Count + " refinery job(s)?", "Refinery jobs", (MessageBoxButtons)4, (MessageBoxIcon)32) == 6)
		{
			List<RefineryJob> removed = new List<RefineryJob>(jobs);
			jobs.Clear();
			Save(removed);
			RefreshList();
		}
	}

	private void AutoFillStation()
	{
		try
		{
			TelemetryLiveState telemetryLiveState = getLive?.Invoke();
			if (telemetryLiveState == null || !telemetryLiveState.Connected)
			{
				return;
			}
			string text = RefineryStationMatcher.Match(telemetryLiveState.LocationHierarchy, Drawer.KnownRefineryStations);
			if (!(text == "") && !(text == lastAutoStation))
			{
				bool num = !stationTouched || ((Control)cStation).Text.Trim() == "" || ((Control)cStation).Text == lastAutoStation || (((ListControl)list).SelectedIndex < 0 && ((ListControl)cStation).SelectedIndex == 0);
				lastAutoStation = text;
				if (num && ((ListControl)list).SelectedIndex < 0)
				{
					((Control)cStation).Text = text;
				}
			}
		}
		catch
		{
		}
	}

	private void FillFromSelected()
	{
		int selectedIndex = ((ListControl)list).SelectedIndex;
		if (selectedIndex >= 0 && selectedIndex < jobs.Count)
		{
			RefineryJob refineryJob = jobs[selectedIndex];
			((Control)cStation).Text = refineryJob.Station;
			((Control)tName).Text = refineryJob.Name;
			long num = Math.Max(0L, refineryJob.FinishUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds());
			nHours.Value = Math.Min(999L, num / 3600);
			nMins.Value = Math.Min(59L, num % 3600 / 60);
		}
	}

	private void RefreshList(bool preserveSelection = false)
	{
		int num = (preserveSelection ? ((ListControl)list).SelectedIndex : (-1));
		long num2 = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		list.BeginUpdate();
		list.Items.Clear();
		foreach (RefineryJob job in jobs)
		{
			long seconds = job.FinishUnix - num2;
			string text = ((job.Name != "") ? (job.Name + " - " + job.Station) : job.Station);
			string text2 = DateTimeOffset.FromUnixTimeSeconds(job.FinishUnix).ToLocalTime().ToString("MMM d h:mm tt");
			list.Items.Add((object)(Drawer.Countdown(seconds).PadRight(10) + " | " + text + "  (done " + text2 + ")"));
		}
		list.EndUpdate();
		if (num >= 0 && num < list.Items.Count)
		{
			((ListControl)list).SelectedIndex = num;
		}
	}
}
