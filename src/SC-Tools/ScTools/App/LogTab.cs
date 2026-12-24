using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class LogTab : Panel
{
	private readonly ComboBox filter;

	private readonly DateTimePicker datePick;

	private readonly CheckBox chkAllDates;

	private readonly CheckBox chkDeathLog;

	private readonly TextBox box;

	private readonly List<SessionLogEntry> entries = new List<SessionLogEntry>();

	private readonly string root;

	private readonly Timer deathTimer;

	private readonly HashSet<string> seenDeaths = new HashSet<string>(StringComparer.Ordinal);

	private const int MaxLines = 4000;

	public LogTab(UiTheme ui, string root)
	{
		this.root = root;
		Dock = DockStyle.Fill;
		BackColor = UiTheme.Bg;
		Padding = new Padding(12);
		FlowLayoutPanel bar = new FlowLayoutPanel
		{
			Dock = DockStyle.Top,
			Height = 72,
			BackColor = UiTheme.Bg,
			WrapContents = true
		};
		filter = ui.MakeComboBox();
		filter.Width = 140;
		filter.Items.AddRange(new object[] { "All", "Launcher", "Mining", "Refinery", "Anti-AFK", "Blueprints", "Hangar", "Death", "Telemetry" });
		filter.SelectedIndex = 0;
		filter.SelectedIndexChanged += delegate { Redraw(); };
		datePick = new DateTimePicker
		{
			Format = DateTimePickerFormat.Short,
			Width = 120,
			Value = DateTime.Today
		};
		datePick.ValueChanged += delegate { Redraw(); };
		chkAllDates = ui.MakeCheck("All dates", isChecked: true);
		chkAllDates.CheckedChanged += delegate { Redraw(); };
		chkDeathLog = ui.MakeCheck("Death Log", isChecked: false);
		chkDeathLog.CheckedChanged += delegate
		{
			if (chkDeathLog.Checked)
			{
				ScanDeaths();
			}
			Redraw();
		};
		Button clear = ui.MakeButton("Clear", primary: false, 80, 30);
		clear.Click += delegate
		{
			entries.Clear();
			box.Clear();
		};
		Button copy = ui.MakeButton("Copy", primary: false, 80, 30);
		copy.Click += delegate
		{
			if (box.TextLength > 0)
			{
				Clipboard.SetText(box.Text);
			}
		};
		bar.Controls.Add(ui.MakeLabel("Tool:"));
		bar.Controls.Add(filter);
		bar.Controls.Add(ui.MakeLabel("Date:"));
		bar.Controls.Add(datePick);
		bar.Controls.Add(chkAllDates);
		bar.Controls.Add(chkDeathLog);
		bar.Controls.Add(clear);
		bar.Controls.Add(copy);
		box = ui.MakeTextBox(multiline: true, readOnly: true);
		box.Dock = DockStyle.Fill;
		box.Font = ui.Mono;
		Controls.Add(box);
		Controls.Add(bar);
		foreach (SessionLogEntry entry in SessionLogStore.LoadRecent(root))
		{
			entries.Add(entry);
		}
		Redraw();
		deathTimer = new Timer { Interval = 8000 };
		deathTimer.Tick += delegate
		{
			if (chkDeathLog.Checked)
			{
				ScanDeaths();
			}
		};
		deathTimer.Start();
	}

	public void Add(string tag, string kind, string text)
	{
		SessionLogEntry entry = new SessionLogEntry
		{
			When = DateTime.Now,
			Tag = tag ?? "",
			Kind = kind ?? "",
			Text = text ?? "",
			Display = DateTime.Now.ToString("HH:mm:ss") + " [" + tag + "] " + ((kind == "err") ? "ERR: " : ((kind == "warn") ? "WARN: " : "")) + text
		};
		entries.Add(entry);
		SessionLogStore.Append(root, entry);
		if (entries.Count > MaxLines)
		{
			entries.RemoveRange(0, 200);
		}
		if (Matches(entry))
		{
			box.AppendText(entry.Display + Environment.NewLine);
		}
	}

	private bool Matches(SessionLogEntry entry)
	{
		string f = filter.SelectedItem?.ToString() ?? "All";
		if (f != "All" && !string.Equals(entry.Tag, f, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (!chkAllDates.Checked && entry.When.Date != datePick.Value.Date)
		{
			return false;
		}
		if (!chkDeathLog.Checked && string.Equals(entry.Tag, "Death", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return true;
	}

	private void Redraw()
	{
		IEnumerable<string> values = entries.Where(Matches).Select(e => e.When.ToString("yyyy-MM-dd") + " " + e.Display);
		box.Text = string.Join(Environment.NewLine, values) + ((entries.Count > 0) ? Environment.NewLine : "");
		box.SelectionStart = box.TextLength;
		box.ScrollToCaret();
	}

	private void ScanDeaths()
	{
		string folder = "";
		try
		{
			LauncherSettings settings = ToolsConfig.ReadSettings(SettingsStore.SettingsFile(root, "launcher-settings.json"));
			folder = settings.GameFolder ?? "";
		}
		catch
		{
		}
		if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
		{
			return;
		}
		foreach (DeathLogEvent ev in DeathLogParser.ScanFolder(folder))
		{
			string key = ev.File + "|" + ev.Time + "|" + ev.Line;
			if (!seenDeaths.Add(key))
			{
				continue;
			}
			Add("Death", "info", (string.IsNullOrWhiteSpace(ev.Time) ? "" : ev.Time + " ") + ev.Line);
		}
	}
}
