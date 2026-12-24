using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public static class AlertPreview
{
	private static Form activeBanner;

	private static Timer dismissTimer;

	private static Timer flashTimer;

	public static void ShowSample(string root, UiTheme ui, MiningAlerts alerts, string mode = "all", string sampleText = "TAGGED: 3x Quantainium (5,100 RS)")
	{
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_0286: Expected O, but got Unknown
		//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0305: Unknown result type (might be due to invalid IL or missing references)
		//IL_030f: Expected O, but got Unknown
		//IL_0311: Expected O, but got Unknown
		//IL_0311: Unknown result type (might be due to invalid IL or missing references)
		//IL_0316: Unknown result type (might be due to invalid IL or missing references)
		//IL_032c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0333: Unknown result type (might be due to invalid IL or missing references)
		//IL_033a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0341: Unknown result type (might be due to invalid IL or missing references)
		//IL_0349: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Unknown result type (might be due to invalid IL or missing references)
		//IL_035c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0367: Unknown result type (might be due to invalid IL or missing references)
		//IL_037f: Expected O, but got Unknown
		//IL_03b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ba: Expected O, but got Unknown
		//IL_0420: Unknown result type (might be due to invalid IL or missing references)
		//IL_0425: Unknown result type (might be due to invalid IL or missing references)
		//IL_0435: Expected O, but got Unknown
		//IL_03ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ff: Expected O, but got Unknown
		alerts = alerts ?? Drawer.ReadAlerts(root);
		string text = (mode ?? "all").Trim().ToLowerInvariant();
		bool doGlow = text == "glow" || (text == "all" && alerts.Glow);
		bool flag = text == "flash" || (text == "all" && alerts.Flash);
		bool flag2 = text == "color" || (text == "all" && alerts.Color);
		bool flag3 = text == "bigger" || (text == "all" && alerts.Bigger);
		if (text == "sound" || (text == "all" && alerts.Sound))
		{
			PlayAlertSound(root, alerts.SoundFile);
		}
		try
		{
			Timer obj = dismissTimer;
			if (obj != null)
			{
				obj.Stop();
			}
			((Component)(object)dismissTimer)?.Dispose();
			dismissTimer = null;
			Timer obj2 = flashTimer;
			if (obj2 != null)
			{
				obj2.Stop();
			}
			((Component)(object)flashTimer)?.Dispose();
			flashTimer = null;
			if (activeBanner != null && !((Control)activeBanner).IsDisposed)
			{
				activeBanner.Close();
			}
		}
		catch
		{
		}
		Color color = UiTheme.Text;
		if (flag2)
		{
			try
			{
				color = ColorTranslator.FromHtml(alerts.TextColor);
			}
			catch
			{
				color = UiTheme.Green;
			}
		}
		Color borderColor = (doGlow ? color : UiTheme.Accent);
		float num = ((ui != null) ? ui.Name12.Size : 12f);
		float num2 = (flag3 ? ((float)Math.Min(28.0, (double)num * Math.Max(1.1, alerts.BiggerScale))) : num);
		string text2 = ((ui != null) ? ui.Body.FontFamily.Name : "Segoe UI");
		Form f = new Form
		{
			FormBorderStyle = (FormBorderStyle)0,
			ShowInTaskbar = false,
			TopMost = true,
			StartPosition = (FormStartPosition)0,
			BackColor = (doGlow ? Color.FromArgb(18, 40, 34) : UiTheme.Panel),
			Size = new Size(flag3 ? 540 : 440, flag3 ? 92 : 72),
			Opacity = 0.96
		};
		Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
		f.Location = new Point(workingArea.Right - ((Control)f).Width - 28, workingArea.Top + 44);
		Label val = new Label
		{
			Text = sampleText,
			AutoSize = false,
			UseMnemonic = false,
			Dock = (DockStyle)5,
			TextAlign = (ContentAlignment)32,
			ForeColor = color,
			BackColor = Color.Transparent,
			Font = new Font(text2, num2, (FontStyle)1)
		};
		Label val2 = new Label
		{
			Text = "Alert preview (" + text + ")",
			AutoSize = false,
			UseMnemonic = false,
			Dock = (DockStyle)2,
			Height = 20,
			TextAlign = (ContentAlignment)32,
			ForeColor = UiTheme.Muted,
			BackColor = Color.Transparent,
			Font = ((ui != null) ? ui.Small : SystemFonts.DefaultFont)
		};
		((Control)f).Controls.Add((Control)(object)val);
		((Control)f).Controls.Add((Control)(object)val2);
		((Control)f).Paint += (PaintEventHandler)delegate(object? s, PaintEventArgs e)
		{
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Expected O, but got Unknown
			int num3 = ((!doGlow) ? 1 : 3);
			Pen val3 = new Pen(borderColor, (float)num3);
			try
			{
				e.Graphics.DrawRectangle(val3, num3 / 2, num3 / 2, ((Control)f).Width - num3, ((Control)f).Height - num3);
			}
			finally
			{
				((IDisposable)val3)?.Dispose();
			}
		};
		activeBanner = f;
		((Control)f).Show();
		if (flag)
		{
			int ticks = 0;
			flashTimer = new Timer
			{
				Interval = 180
			};
			flashTimer.Tick += delegate
			{
				if (((Control)f).IsDisposed)
				{
					flashTimer.Stop();
				}
				else
				{
					ticks++;
					((Control)f).BackColor = ((ticks % 2 == 1) ? Color.FromArgb(44, 72, 62) : (doGlow ? Color.FromArgb(18, 40, 34) : UiTheme.Panel));
					if (ticks >= 8)
					{
						flashTimer.Stop();
					}
				}
			};
			flashTimer.Start();
		}
		dismissTimer = new Timer
		{
			Interval = 2600
		};
		dismissTimer.Tick += delegate
		{
			dismissTimer.Stop();
			try
			{
				Timer obj5 = flashTimer;
				if (obj5 != null)
				{
					obj5.Stop();
				}
			}
			catch
			{
			}
			if (!((Control)f).IsDisposed)
			{
				f.Close();
			}
		};
		dismissTimer.Start();
	}

	public static void PlayAlertSound(string root, string soundFile)
	{
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Expected O, but got Unknown
		try
		{
			string text = (soundFile ?? "").Trim();
			if (text == "" || text.Equals("none", StringComparison.OrdinalIgnoreCase))
			{
				SystemSounds.Asterisk.Play();
				return;
			}
			string path = SettingsStore.SettingsDir(root);
			string[] array = new string[4]
			{
				text,
				Path.Combine(path, text.Replace('\\', Path.DirectorySeparatorChar)),
				Path.Combine(root, "tools", "refinery-timer", text.Replace('\\', Path.DirectorySeparatorChar)),
				Path.Combine(root, "tools", "mining-overlay", text.Replace('\\', Path.DirectorySeparatorChar))
			};
			foreach (string text2 in array)
			{
				if (File.Exists(text2))
				{
					SoundPlayer val = new SoundPlayer(text2);
					try
					{
						val.Play();
						return;
					}
					finally
					{
						((IDisposable)val)?.Dispose();
					}
				}
			}
			SystemSounds.Asterisk.Play();
		}
		catch
		{
			try
			{
				SystemSounds.Asterisk.Play();
			}
			catch
			{
			}
		}
	}
}
