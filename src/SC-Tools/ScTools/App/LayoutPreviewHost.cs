using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class LayoutPreviewHost : IDisposable
{
	private readonly string root;

	private readonly LauncherSettings settings;

	private readonly Action<string, string, string> log;

	private Form form;

	private readonly Timer timer = new Timer
	{
		Interval = 300
	};

	private PreviewLayout layout;

	private DrawerRect target;

	private string sig = "";

	private readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();

	private readonly PrivateFontCollection pfc = new PrivateFontCollection();

	private readonly HashSet<string> loaded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Color Key = Color.FromArgb(255, 7, 8, 9);

	public bool IsOpen => form != null;

	public event EventHandler Closed;

	public LayoutPreviewHost(string root, LauncherSettings settings, Action<string, string, string> log)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected O, but got Unknown
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Expected O, but got Unknown
		this.root = root;
		this.settings = settings;
		this.log = log;
		timer.Tick += delegate
		{
			try
			{
				Tick();
			}
			catch
			{
			}
		};
		try
		{
			string[] files = Directory.GetFiles(Path.Combine(root, "fonts"));
			foreach (string text in files)
			{
				if (text.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || text.EndsWith(".otf", StringComparison.OrdinalIgnoreCase))
				{
					pfc.AddFontFile(text);
				}
			}
		}
		catch
		{
		}
	}

	public void Toggle()
	{
		if (form != null)
		{
			Close();
		}
		else
		{
			Open();
		}
	}

	private static DrawerRect R(Rectangle r)
	{
		return new DrawerRect(r.X, r.Y, r.Width, r.Height);
	}

	private Rectangle? GameScreen()
	{
		try
		{
			string text = (string.IsNullOrWhiteSpace(settings.GameProcessName) ? "StarCitizen" : settings.GameProcessName.Trim());
			if (text.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
			{
				text = text.Substring(0, text.Length - 4);
			}
			Process[] processesByName = Process.GetProcessesByName(text);
			foreach (Process process in processesByName)
			{
				if (process.MainWindowHandle != IntPtr.Zero)
				{
					return Screen.FromHandle((IntPtr)process.MainWindowHandle).Bounds;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private void Open()
	{
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Expected O, but got Unknown
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Expected O, but got Unknown
		DrawerRect drawerRect = R(Screen.PrimaryScreen.Bounds);
		Rectangle? rectangle = GameScreen();
		target = (rectangle.HasValue ? R(rectangle.Value) : drawerRect);
		string text = (rectangle.HasValue ? "the monitor Star Citizen is on" : "the main monitor (Star Citizen is not running)");
		form = new Form
		{
			FormBorderStyle = (FormBorderStyle)0,
			ShowInTaskbar = false,
			StartPosition = (FormStartPosition)0,
			TopMost = true,
			BackColor = Key,
			TransparencyKey = Key,
			Opacity = 0.92
		};
		((Control)form).Bounds = new Rectangle(target.X, target.Y, target.Width, target.Height);
		NativeUtil.MakeClickThrough(((Control)form).Handle);
		((Control)form).Paint += (PaintEventHandler)delegate(object? s, PaintEventArgs e)
		{
			try
			{
				Paint(e.Graphics);
			}
			catch
			{
			}
		};
		sig = "";
		layout = null;
		Rebuild();
		((Control)form).Show();
		((Control)form).Bounds = new Rectangle(target.X, target.Y, target.Width, target.Height);
		timer.Start();
		log?.Invoke("Launcher", "info", "Layout preview opened on " + text + ". Press Esc or \"Close preview\" to close it.");
	}

	public void Close()
	{
		timer.Stop();
		Form val = form;
		form = null;
		if (val != null)
		{
			try
			{
				val.Close();
				((Component)(object)val).Dispose();
			}
			catch
			{
			}
			log?.Invoke("Launcher", "info", "Layout preview closed.");
		}
		this.Closed?.Invoke(this, EventArgs.Empty);
	}

	private List<string> Installed()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		List<string> list = new List<string>();
		FontFamily[] families;
		try
		{
			families = ((FontCollection)new InstalledFontCollection()).Families;
			foreach (FontFamily val in families)
			{
				list.Add(val.Name);
			}
		}
		catch
		{
		}
		families = ((FontCollection)pfc).Families;
		foreach (FontFamily val2 in families)
		{
			list.Add(val2.Name);
		}
		return list;
	}

	private void Tick()
	{
		if (form != null)
		{
			if (NativeUtil.IsKeyDown(27))
			{
				Close();
			}
			else
			{
				Rebuild();
			}
		}
	}

	private string DrawerSig()
	{
		try
		{
			DrawerSettings drawerSettings = Drawer.ReadSettings(root);
			return drawerSettings.Enabled + drawerSettings.Edge + drawerSettings.Monitor + drawerSettings.OffsetY + "," + drawerSettings.FontSize + "," + File.GetLastWriteTimeUtc(SettingsStore.SettingsFile(root, "drawer.config.json")).Ticks;
		}
		catch
		{
			return "";
		}
	}

	private void Rebuild()
	{
		List<string> installedFonts = Installed();
		List<PreviewToolSettings> list = new List<PreviewToolSettings>
		{
			LayoutPreview.ToolSettings(root, "mining-overlay", installedFonts, settings),
			LayoutPreview.ToolSettings(root, "refinery-timer", installedFonts, settings)
		};
		List<DrawerRect> screens = Screen.AllScreens.Select((Screen s) => R(s.Bounds)).ToList();
		DrawerRect drawerRect = R(Screen.PrimaryScreen.Bounds);
		Rectangle? rectangle = GameScreen();
		DrawerRect drawerRect2 = (rectangle.HasValue ? R(rectangle.Value) : null);
		DrawerRect drawerRect3 = LayoutPreview.ScanRegion(root, drawerRect2 ?? drawerRect);
		string text = string.Join("|", list.Select((PreviewToolSettings t) => t.ToolId + t.Anchor + t.OffsetX + "," + t.OffsetY + "," + t.FontSize + "," + t.Padding + "," + t.Lines + t.Monitor + t.FontName)) + "|" + settings?.UiFont + "|" + DrawerSig() + ((drawerRect3 == null) ? "" : (drawerRect3.X + "," + drawerRect3.Y + "," + drawerRect3.Width + "," + drawerRect3.Height));
		if (!(text == sig))
		{
			sig = text;
			DrawerRect drawerStrip = LayoutPreview.DrawerStripRect(root, screens, drawerRect2, drawerRect);
			layout = LayoutPreview.Build(list, screens, drawerRect2, drawerRect, target, Measure, drawerRect3, drawerStrip);
			Form obj = form;
			if (obj != null)
			{
				((Control)obj).Invalidate();
			}
		}
	}

	private Font F(string name, double px, bool bold)
	{
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Expected O, but got Unknown
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Expected O, but got Unknown
		string key = name + "|" + Math.Round(px, 1) + "|" + bold;
		if (fonts.TryGetValue(key, out var value))
		{
			return value;
		}
		FontFamily val = ((IEnumerable<FontFamily>)((FontCollection)pfc).Families).FirstOrDefault((Func<FontFamily, bool>)((FontFamily x) => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)));
		try
		{
			if (val == null)
			{
				val = new FontFamily(name);
			}
		}
		catch
		{
			val = FontFamily.GenericSansSerif;
		}
		FontStyle val2 = (FontStyle)((bold && val.IsStyleAvailable((FontStyle)1)) ? 1 : 0);
		value = new Font(val, (float)Math.Max(6.0, px), val2, (GraphicsUnit)2);
		fonts[key] = value;
		return value;
	}

	private void Measure(string text, double px, bool bold, string fontName, out double w, out double h)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Expected O, but got Unknown
		Bitmap val = new Bitmap(1, 1);
		try
		{
			Graphics val2 = Graphics.FromImage((Image)(object)val);
			try
			{
				val2.TextRenderingHint = (TextRenderingHint)4;
				SizeF sizeF = val2.MeasureString(string.IsNullOrEmpty(text) ? " " : text, F(fontName, px, bold), 100000, StringFormat.GenericTypographic);
				w = sizeF.Width;
				h = sizeF.Height;
			}
			finally
			{
				((IDisposable)val2)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	private static Color C(string hex)
	{
		try
		{
			return ColorTranslator.FromHtml(hex);
		}
		catch
		{
			return Color.White;
		}
	}

	private void Paint(Graphics g)
	{
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Expected O, but got Unknown
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Expected O, but got Unknown
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Expected O, but got Unknown
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Expected O, but got Unknown
		//IL_045d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0464: Expected O, but got Unknown
		//IL_0334: Unknown result type (might be due to invalid IL or missing references)
		//IL_033b: Expected O, but got Unknown
		//IL_04e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f0: Expected O, but got Unknown
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Expected O, but got Unknown
		//IL_035b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0362: Expected O, but got Unknown
		//IL_0294: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Expected O, but got Unknown
		//IL_05b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bd: Expected O, but got Unknown
		g.Clear(Key);
		if (layout == null)
		{
			return;
		}
		g.TextRenderingHint = (TextRenderingHint)4;
		int x = layout.PreviewScreen.X;
		int y = layout.PreviewScreen.Y;
		int width = layout.PreviewScreen.Width;
		Font val = new Font("Segoe UI", 10f, (FontStyle)1);
		try
		{
			Color color = C("#101418");
			StringFormat genericTypographic = StringFormat.GenericTypographic;
			StringFormat val2 = (StringFormat)StringFormat.GenericTypographic.Clone();
			val2.FormatFlags = (StringFormatFlags)((int)val2.FormatFlags | 0x4800);
			List<DrawerRect> list = new List<DrawerRect>();
			foreach (PreviewBox box in layout.Boxes)
			{
				if (!box.OnPreview)
				{
					continue;
				}
				list.Add(box.Rect);
				int num = box.Rect.X - x;
				int num2 = box.Rect.Y - y;
				int width2 = box.Rect.Width;
				int height = box.Rect.Height;
				Color color2 = C(box.Overlap ? LayoutPreview.Colors["overlap"] : box.ColorHex);
				if (box.Kind == "region" || box.Kind == "drawer")
				{
					Pen val3 = new Pen(color2, 3f)
					{
						DashStyle = (DashStyle)1
					};
					try
					{
						g.DrawRectangle(val3, num, num2, width2, height);
					}
					finally
					{
						((IDisposable)val3)?.Dispose();
					}
				}
				else
				{
					SolidBrush val4 = new SolidBrush(color);
					try
					{
						g.FillRectangle((Brush)(object)val4, num, num2, width2, height);
					}
					finally
					{
						((IDisposable)val4)?.Dispose();
					}
					float num3 = (float)box.Pad;
					foreach (PreviewLine line in box.Lines)
					{
						Font val5 = F(box.FontName, Math.Max(6.0, box.FontSize * line.Scale), line.Bold);
						SolidBrush val6 = new SolidBrush(C(line.Color));
						try
						{
							g.DrawString(line.Text, val5, (Brush)(object)val6, (float)((double)num + box.Pad), (float)num2 + num3, val2);
							num3 += val5.GetHeight(g) + 2f;
						}
						finally
						{
							((IDisposable)val6)?.Dispose();
						}
					}
					Pen val7 = new Pen(color2, 4f);
					try
					{
						g.DrawRectangle(val7, num + 2, num2 + 2, width2 - 4, height - 4);
					}
					finally
					{
						((IDisposable)val7)?.Dispose();
					}
				}
				string label = box.Label;
				SizeF sizeF = g.MeasureString(label, val, 4000, genericTypographic);
				int num4 = (int)Math.Ceiling(sizeF.Width) + 12;
				int num5 = (int)Math.Ceiling(sizeF.Height) + 6;
				int num6 = num2 - num5 - 3;
				if (num6 < 0)
				{
					num6 = num2 + height + 3;
				}
				int num7 = num;
				if (num7 + num4 > width)
				{
					num7 = width - num4;
				}
				if (num7 < 0)
				{
					num7 = 0;
				}
				SolidBrush val8 = new SolidBrush(color2);
				try
				{
					g.FillRectangle((Brush)(object)val8, num7, num6, num4, num5);
				}
				finally
				{
					((IDisposable)val8)?.Dispose();
				}
				SolidBrush val9 = new SolidBrush(color);
				try
				{
					g.DrawString(label, val, (Brush)(object)val9, (float)(num7 + 6), (float)(num6 + 3), genericTypographic);
				}
				finally
				{
					((IDisposable)val9)?.Dispose();
				}
			}
			List<Tuple<string, string>> list2 = LayoutPreview.BannerText(layout);
			int num8 = 0;
			int num9 = 8;
			foreach (Tuple<string, string> item in list2)
			{
				SizeF sizeF2 = g.MeasureString(item.Item1, val, 4000, genericTypographic);
				if (sizeF2.Width > (float)num8)
				{
					num8 = (int)Math.Ceiling(sizeF2.Width);
				}
				num9 += (int)Math.Ceiling(sizeF2.Height) + 4;
			}
			num8 += 24;
			DrawerRect drawerRect = LayoutPreview.BannerRect(layout.PreviewScreen, num8, num9, list);
			int num10 = drawerRect.X - x;
			int num11 = drawerRect.Y - y;
			SolidBrush val10 = new SolidBrush(color);
			try
			{
				g.FillRectangle((Brush)(object)val10, num10, num11, num8, num9);
			}
			finally
			{
				((IDisposable)val10)?.Dispose();
			}
			Color color3 = C("#7CFC9A");
			if (layout.Overlaps.Count > 0)
			{
				color3 = C(LayoutPreview.Colors["overlap"]);
			}
			else if (layout.Warnings.Count > 0)
			{
				color3 = C(LayoutPreview.Colors["warn"]);
			}
			Pen val11 = new Pen(color3, 3f);
			try
			{
				g.DrawRectangle(val11, num10 + 1, num11 + 1, num8 - 3, num9 - 3);
			}
			finally
			{
				((IDisposable)val11)?.Dispose();
			}
			int num12 = num11 + 6;
			foreach (Tuple<string, string> item2 in list2)
			{
				Color color4 = C("#D0D0D0");
				if (item2.Item2 == "overlap")
				{
					color4 = C(LayoutPreview.Colors["overlap"]);
				}
				else if (item2.Item2 == "warn")
				{
					color4 = C(LayoutPreview.Colors["warn"]);
				}
				else if (item2.Item2 == "ok")
				{
					color4 = C("#7CFC9A");
				}
				SolidBrush val12 = new SolidBrush(color4);
				try
				{
					g.DrawString(item2.Item1, val, (Brush)(object)val12, (float)(num10 + 12), (float)num12, genericTypographic);
					num12 += (int)Math.Ceiling(g.MeasureString(item2.Item1, val, 4000, genericTypographic).Height) + 4;
				}
				finally
				{
					((IDisposable)val12)?.Dispose();
				}
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public void Dispose()
	{
		Close();
		((Component)(object)timer).Dispose();
		foreach (Font value in fonts.Values)
		{
			value.Dispose();
		}
	}
}
