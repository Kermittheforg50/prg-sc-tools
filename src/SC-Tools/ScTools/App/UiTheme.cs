using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class UiTheme : IDisposable
{
	public static readonly Color Bg = Color.FromArgb(14, 16, 19);

	public static readonly Color Panel = Color.FromArgb(22, 26, 32);

	public static readonly Color PanelHi = Color.FromArgb(30, 35, 43);

	public static readonly Color Border = Color.FromArgb(43, 49, 59);

	public static readonly Color Text = Color.FromArgb(232, 232, 234);

	public static readonly Color Muted = Color.FromArgb(142, 150, 163);

	public static readonly Color Accent = Color.FromArgb(255, 154, 31);

	public static readonly Color AccentDark = Color.FromArgb(26, 18, 6);

	public static readonly Color Green = Color.FromArgb(61, 220, 132);

	public static readonly Color Gray = Color.FromArgb(107, 115, 128);

	public static readonly Color Red = Color.FromArgb(255, 77, 77);

	public static readonly Color Amber = Color.FromArgb(255, 200, 87);

	public static readonly Color LogBg = Color.FromArgb(10, 12, 15);

	private readonly PrivateFontCollection pfc;

	private readonly FontFamily family;

	private readonly string fallbackName;

	public readonly int TextScale;

	public readonly Font Body;

	public readonly Font Small;

	public readonly Font Bold;

	public readonly Font Name12;

	public readonly Font Title;

	public readonly Font Tab;

	public readonly Font Mono;

	public UiTheme(string root, string fontId, int textScale)
	{
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Expected O, but got Unknown
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Expected O, but got Unknown
		TextScale = Math.Max(85, Math.Min(150, (textScale <= 0) ? 100 : textScale));
		fallbackName = "Segoe UI";
		UiFontDef fontDef = ToolsConfig.GetFontDef(fontId);
		if (fontDef.Files.Length != 0)
		{
			try
			{
				pfc = new PrivateFontCollection();
				string[] files = fontDef.Files;
				foreach (string path in files)
				{
					string text = Path.Combine(root, "fonts", path);
					if (File.Exists(text))
					{
						pfc.AddFontFile(text);
					}
				}
				if (((FontCollection)pfc).Families.Length != 0)
				{
					family = ((FontCollection)pfc).Families[0];
				}
			}
			catch
			{
				family = null;
			}
		}
		Body = MakeFont(9.5, (FontStyle)0);
		Small = MakeFont(8.5, (FontStyle)0);
		Bold = MakeFont(9.5, (FontStyle)1);
		Name12 = MakeFont(12.0, (FontStyle)1);
		Title = MakeFont(18.0, (FontStyle)1);
		Tab = MakeFont(10.0, (FontStyle)1);
		Mono = new Font("Consolas", ToolsConfig.ScaledFontSize(9.0, TextScale), (FontStyle)0);
	}

	public Font MakeFont(double basePt, FontStyle style = 0)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Expected O, but got Unknown
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected O, but got Unknown
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Expected O, but got Unknown
		float num = ToolsConfig.ScaledFontSize(basePt, TextScale);
		if (family != null)
		{
			try
			{
				return new Font(family, num, style);
			}
			catch
			{
			}
		}
		try
		{
			return new Font(fallbackName, num, style);
		}
		catch
		{
			return new Font("Verdana", num, style);
		}
	}

	public int S(int px)
	{
		return (int)Math.Round((double)px * ((double)TextScale / 100.0));
	}

	public Button MakeButton(string text, bool primary = false, int width = 120, int height = 32)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Expected O, but got Unknown
		Size size = TextRenderer.MeasureText(text ?? "", Bold, new Size(int.MaxValue, int.MaxValue), (TextFormatFlags)268435456);
		int width2 = Math.Max(S(width), size.Width + S(24));
		int height2 = Math.Max(S(height), size.Height + S(12));
		Button val = new Button
		{
			Text = text,
			Width = width2,
			Height = height2,
			FlatStyle = (FlatStyle)0,
			UseMnemonic = false,
			Font = Bold,
			Cursor = Cursors.Hand,
			BackColor = (primary ? Accent : PanelHi),
			ForeColor = (primary ? AccentDark : Text),
			Margin = new Padding(0, 0, 6, 4)
		};
		((ButtonBase)val).FlatAppearance.BorderColor = (primary ? Accent : Border);
		((ButtonBase)val).FlatAppearance.BorderSize = 1;
		((ButtonBase)val).FlatAppearance.MouseOverBackColor = (primary ? Color.FromArgb(255, 176, 69) : Border);
		return val;
	}

	public void SetTabActive(Button b, bool active)
	{
		((Control)b).BackColor = (active ? Accent : Panel);
		((Control)b).ForeColor = (active ? AccentDark : Text);
		((ButtonBase)b).FlatAppearance.BorderColor = (active ? Accent : Border);
	}

	public TextBox MakeTextBox(bool multiline = false, bool readOnly = false)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Expected O, but got Unknown
		return new TextBox
		{
			Multiline = multiline,
			ReadOnly = readOnly,
			BackColor = (readOnly ? LogBg : PanelHi),
			ForeColor = Text,
			BorderStyle = (BorderStyle)1,
			Font = Body,
			ScrollBars = (ScrollBars)(multiline ? 2 : 0)
		};
	}

	public ListBox MakeListBox()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Expected O, but got Unknown
		return new ListBox
		{
			BackColor = Panel,
			ForeColor = Text,
			BorderStyle = (BorderStyle)1,
			Font = Body,
			IntegralHeight = false
		};
	}

	public ComboBox MakeComboBox()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Expected O, but got Unknown
		return new ComboBox
		{
			DropDownStyle = (ComboBoxStyle)2,
			BackColor = PanelHi,
			ForeColor = Text,
			FlatStyle = (FlatStyle)0,
			Font = Body
		};
	}

	public Label MakeLabel(string text, bool muted = false, Font font = null)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected O, but got Unknown
		return new Label
		{
			Text = text,
			AutoSize = true,
			UseMnemonic = false,
			ForeColor = (muted ? Muted : Text),
			Font = (font ?? Body)
		};
	}

	public CheckBox MakeCheck(string text, bool isChecked = false)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Expected O, but got Unknown
		return new CheckBox
		{
			Text = text,
			Checked = isChecked,
			AutoSize = true,
			UseMnemonic = false,
			ForeColor = Text,
			Font = Body
		};
	}

	public string Prompt(IWin32Window owner, string title, string prompt, string initial = "")
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Expected O, but got Unknown
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Invalid comparison between Unknown and I4
		Form val = new Form
		{
			Text = title,
			StartPosition = (FormStartPosition)4,
			FormBorderStyle = (FormBorderStyle)3,
			MaximizeBox = false,
			MinimizeBox = false,
			ClientSize = new Size(420, 130),
			BackColor = Bg,
			ForeColor = Text,
			Font = Body
		};
		try
		{
			Label val2 = MakeLabel(prompt);
			((Control)val2).Location = new Point(14, 14);
			TextBox val3 = MakeTextBox();
			((Control)val3).Location = new Point(14, 40);
			((Control)val3).Width = 390;
			((Control)val3).Text = initial ?? "";
			Button val4 = MakeButton("OK", primary: true, 90, 30);
			((Control)val4).Location = new Point(218, 84);
			val4.DialogResult = (DialogResult)1;
			Button val5 = MakeButton("Cancel", primary: false, 90, 30);
			((Control)val5).Location = new Point(314, 84);
			val5.DialogResult = (DialogResult)2;
			((Control)val).Controls.AddRange((Control[])(object)new Control[4]
			{
				(Control)val2,
				(Control)val3,
				(Control)val4,
				(Control)val5
			});
			val.AcceptButton = (IButtonControl)(object)val4;
			val.CancelButton = (IButtonControl)(object)val5;
			return ((int)val.ShowDialog(owner) == 1) ? ((Control)val3).Text : null;
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public static void BindSplitter(SplitContainer split, LauncherSettings settings, string key, Action saveSettings, double defaultRatio = 0.55, int panel1Min = 180, int panel2Min = 180)
	{
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Expected O, but got Unknown
		if (split == null)
		{
			return;
		}
		bool initializing = true;
		panel1Min = Math.Max(0, panel1Min);
		panel2Min = Math.Max(0, panel2Min);
		Action apply = delegate
		{
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Invalid comparison between Unknown and I4
			if (((Control)split).IsDisposed)
			{
				return;
			}
			try
			{
				int num = (((int)split.Orientation == 1) ? ((Control)split).Width : ((Control)split).Height);
				if (num > panel1Min + panel2Min + split.SplitterWidth + 16)
				{
					initializing = true;
					if (split.Panel1MinSize != panel1Min)
					{
						split.Panel1MinSize = panel1Min;
					}
					if (split.Panel2MinSize != panel2Min)
					{
						split.Panel2MinSize = panel2Min;
					}
					int panel1MinSize = split.Panel1MinSize;
					int num2 = num - split.Panel2MinSize - split.SplitterWidth;
					if (num2 >= panel1MinSize)
					{
						int val = ((settings != null) ? settings.GetSplitter(key, (int)Math.Round((double)num * defaultRatio)) : ((int)Math.Round((double)num * defaultRatio)));
						int num3 = Math.Max(panel1MinSize, Math.Min(num2, val));
						if (split.SplitterDistance != num3)
						{
							split.SplitterDistance = num3;
						}
					}
				}
			}
			catch
			{
			}
			finally
			{
				initializing = false;
			}
		};
		Action later = delegate
		{
			if (!((Control)split).IsHandleCreated || ((Control)split).IsDisposed)
			{
				return;
			}
			try
			{
				((Control)split).BeginInvoke(apply);
			}
			catch
			{
			}
		};
		((Control)split).HandleCreated += delegate
		{
			later();
		};
		((Control)split).VisibleChanged += delegate
		{
			if (((Control)split).Visible)
			{
				later();
			}
		};
		((Control)split).SizeChanged += delegate
		{
			if (((Control)split).Visible)
			{
				later();
			}
		};
		split.SplitterMoved += (SplitterEventHandler)delegate
		{
			if (initializing || settings == null || !((Control)split).Visible)
			{
				return;
			}
			try
			{
				settings.SetSplitter(key, split.SplitterDistance);
				saveSettings?.Invoke();
			}
			catch
			{
			}
		};
	}

	public void Dispose()
	{
		Font body = Body;
		if (body != null)
		{
			body.Dispose();
		}
		Font small = Small;
		if (small != null)
		{
			small.Dispose();
		}
		Font bold = Bold;
		if (bold != null)
		{
			bold.Dispose();
		}
		Font name = Name12;
		if (name != null)
		{
			name.Dispose();
		}
		Font title = Title;
		if (title != null)
		{
			title.Dispose();
		}
		Font tab = Tab;
		if (tab != null)
		{
			tab.Dispose();
		}
		Font mono = Mono;
		if (mono != null)
		{
			mono.Dispose();
		}
		PrivateFontCollection obj = pfc;
		if (obj != null)
		{
			((FontCollection)obj).Dispose();
		}
	}
}
