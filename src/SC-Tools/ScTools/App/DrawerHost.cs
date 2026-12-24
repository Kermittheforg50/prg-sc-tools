using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class DrawerHost : IDisposable
{
	private sealed class DrawerSettingsCopy
	{
		public DrawerSettings S;

		public int FontSize
		{
			set
			{
				S.FontSize = value;
			}
		}

		public DrawerSettingsCopy(DrawerSettings src)
		{
			S = new DrawerSettings
			{
				Enabled = src.Enabled,
				Edge = src.Edge,
				Monitor = src.Monitor,
				ShowWhen = src.ShowWhen,
				FontChoice = src.FontChoice,
				HideFromCapture = src.HideFromCapture,
				OffsetY = src.OffsetY,
				PanelWidth = src.PanelWidth,
				PanelHeight = src.PanelHeight,
				FontSize = src.FontSize,
				Opacity = src.Opacity
			};
		}
	}

	private readonly string root;

	private readonly UiTheme ui;

	private readonly GameData game;

	private readonly LauncherSettings settings;

	private readonly DrawerForm form;

	private readonly TextBox search;

	private readonly Timer pollTimer;

	private readonly Timer tickTimer;

	private bool searchBusy;

	private DrawerSettings ds;

	private DrawerGeometry geo;

	private DrawerAreas areas;

	private DrawerLayout layout;

	private string page = "pinned";

	private bool open;

	private bool shown;

	private bool gameRunning;

	private bool clickManual;

	private bool clickable = true;

	private int scroll;

	private string status = "";

	private DateTime statusUntil = DateTime.MinValue;

	private readonly Dictionary<string, string> filter = new Dictionary<string, string>();

	private readonly HashSet<string> qualityOpen = new HashSet<string>();

	private readonly HashSet<string> wkOpen = new HashSet<string>();

	private readonly Dictionary<string, bool> keyWas = new Dictionary<string, bool>();

	private readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();

	private string fontKey = "";

	private PrivateFontCollection pfc;

	private FontFamily family;

	private Graphics measureG;

	private readonly StringFormat sf = new StringFormat
	{
		Trimming = (StringTrimming)4
	};

	private List<Scannable> scannables;

	private JsonDocument qualityDoc;

	public Action<string> StartToolById;

	public Func<string, bool> IsToolRunning;

	public Action OpenHaulingManager;

	public Func<TelemetryLiveState> GetTelemetryLive;

	public Action<string, string, string> Log;

	public Action<bool> EnabledChanged;

	private int fontPx = 16;

	private PinItem lastPin;

	public bool IsOpen => open;

	public bool IsEnabled => ds.Enabled;

	public string CurrentPage => page;

	private string BpPath => SettingsStore.SettingsFile(root, "blueprints.json");

	private string SettingsDir => SettingsStore.SettingsDir(root);

	public DrawerHost(string root, UiTheme ui, GameData game, LauncherSettings settings)
	{
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Expected O, but got Unknown
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Expected O, but got Unknown
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Expected O, but got Unknown
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Expected O, but got Unknown
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Expected O, but got Unknown
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Expected O, but got Unknown
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Expected O, but got Unknown
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Expected O, but got Unknown
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0254: Unknown result type (might be due to invalid IL or missing references)
		//IL_0264: Expected O, but got Unknown
		DrawerHost drawerHost = this;
		this.root = root;
		this.ui = ui;
		this.game = game;
		this.settings = settings;
		DrawerForm drawerForm = new DrawerForm();
		((Control)drawerForm).BackColor = ColorTranslator.FromHtml("#0A1317");
		((Form)drawerForm).Opacity = 0.92;
		((Control)drawerForm).Bounds = new Rectangle(0, 0, 60, 300);
		form = drawerForm;
		((Control)form).Paint += (PaintEventHandler)delegate(object? s, PaintEventArgs e)
		{
			try
			{
				drawerHost.Paint(e.Graphics);
			}
			catch (Exception ex2)
			{
				drawerHost.Log?.Invoke("Launcher", "err", "Drawer: " + ex2.Message);
			}
		};
		((Control)form).MouseDown += (MouseEventHandler)delegate(object? s, MouseEventArgs e)
		{
			try
			{
				drawerHost.Click(e.X, e.Y);
			}
			catch (Exception ex)
			{
				drawerHost.Log?.Invoke("Launcher", "err", "Drawer: " + ex.Message);
			}
		};
		((Control)form).MouseWheel += (MouseEventHandler)delegate(object? s, MouseEventArgs e)
		{
			drawerHost.Wheel(e.Delta);
		};
		search = new TextBox
		{
			BorderStyle = (BorderStyle)1,
			BackColor = ColorTranslator.FromHtml("#0F1E23"),
			ForeColor = ColorTranslator.FromHtml("#E4F3F5"),
			MaxLength = 80,
			Visible = false
		};
		((Control)form).Controls.Add((Control)(object)search);
		((Control)search).MouseDown += (MouseEventHandler)delegate
		{
			try
			{
				drawerHost.form.BeginTyping();
				((Control)drawerHost.search).Focus();
			}
			catch
			{
			}
		};
		((Control)search).TextChanged += delegate
		{
			if (!drawerHost.searchBusy)
			{
				drawerHost.filter[drawerHost.page] = ((Control)drawerHost.search).Text.Trim();
				drawerHost.scroll = 0;
				if (drawerHost.open)
				{
					drawerHost.RebuildRows();
					((Control)drawerHost.form).Invalidate();
				}
			}
		};
		((Control)search).KeyDown += (KeyEventHandler)delegate(object? s, KeyEventArgs e)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Invalid comparison between Unknown and I4
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Invalid comparison between Unknown and I4
			if ((int)e.KeyCode == 27 || (int)e.KeyCode == 13)
			{
				e.SuppressKeyPress = true;
				try
				{
					drawerHost.form.EndTyping(giveBack: true);
				}
				catch
				{
				}
			}
		};
		_ = ((Control)form).Handle;
		measureG = ((Control)form).CreateGraphics();
		measureG.TextRenderingHint = (TextRenderingHint)4;
		ds = Drawer.ReadSettings(root);
		pollTimer = new Timer
		{
			Interval = 40
		};
		pollTimer.Tick += delegate
		{
			try
			{
				drawerHost.PollKeys();
			}
			catch
			{
			}
		};
		pollTimer.Start();
		tickTimer = new Timer
		{
			Interval = 1000
		};
		tickTimer.Tick += delegate
		{
			try
			{
				if (drawerHost.shown)
				{
					drawerHost.ds = Drawer.ReadSettings(root);
					if (drawerHost.open)
					{
						drawerHost.RebuildRows();
					}
					drawerHost.Update();
				}
			}
			catch
			{
			}
		};
		tickTimer.Start();
		Update();
	}

	public void ReloadSettings()
	{
		ds = Drawer.ReadSettings(root);
		if (open)
		{
			RebuildRows();
		}
		Update();
	}

	public void SetEnabled(bool enabled)
	{
		ds = Drawer.ReadSettings(root);
		ds.Enabled = enabled;
		Drawer.SaveChangedKey(SettingsStore.SettingsFile(root, "drawer.config.json"), Path.Combine(root, "tools", "drawer", "config.default.json"), "enabled", enabled);
		if (!enabled)
		{
			open = false;
		}
		Update();
		EnabledChanged?.Invoke(enabled);
	}

	public void SetGameRunning(bool running)
	{
		if (gameRunning != running)
		{
			gameRunning = running;
			Update();
		}
	}

	public void Toggle()
	{
		ds = Drawer.ReadSettings(root);
		if (!ds.Enabled)
		{
			ds.Enabled = true;
			Drawer.SaveChangedKey(SettingsStore.SettingsFile(root, "drawer.config.json"), Path.Combine(root, "tools", "drawer", "config.default.json"), "enabled", true);
			EnabledChanged?.Invoke(obj: true);
		}
		if (open)
		{
			ClosePanel();
		}
		else
		{
			OpenPage(page);
		}
	}

	public void OpenPage(string id)
	{
		DrawerPage drawerPage = Drawer.Page(id);
		if (drawerPage.Id != page)
		{
			scroll = 0;
		}
		page = drawerPage.Id;
		open = true;
		Update();
	}

	public void ClosePanel()
	{
		try
		{
			form.EndTyping(giveBack: true);
		}
		catch
		{
		}
		open = false;
		Update();
	}

	public void HideDrawer()
	{
		open = false;
		HideWindow();
	}

	private void HideWindow()
	{
		if (shown)
		{
			try
			{
				form.EndTyping(giveBack: true);
			}
			catch
			{
			}
			if (((Control)form).IsHandleCreated)
			{
				NativeUtil.HideWindow(((Control)form).Handle);
			}
		}
		shown = false;
	}

	private DrawerRect ScreenRect()
	{
		int result;
		Rectangle rectangle = (string.Equals(ds.Monitor, "primary", StringComparison.OrdinalIgnoreCase) ? Screen.PrimaryScreen.Bounds : ((!int.TryParse(ds.Monitor, out result) || result < 0 || result >= Screen.AllScreens.Length) ? (GameScreen() ?? Screen.PrimaryScreen.Bounds) : Screen.AllScreens[result].Bounds));
		return new DrawerRect(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height);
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

	private void EnsureFont()
	{
		//IL_0257: Unknown result type (might be due to invalid IL or missing references)
		//IL_0261: Expected O, but got Unknown
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		string choice = (ds.FontChoice ?? "app").Trim().ToLowerInvariant();
		string id = choice;
		int val = ds.FontSize;
		if (choice == "" || choice == "app" || !ToolsConfig.UiFonts.Any((UiFontDef f) => f.Id == choice))
		{
			id = (settings.UiFont ?? "").Trim().ToLowerInvariant();
			if (!ToolsConfig.UiFonts.Any((UiFontDef f) => f.Id == id))
			{
				id = "standard";
			}
			int num = ((settings.UiTextScale <= 0) ? 100 : settings.UiTextScale);
			val = (int)Math.Round((double)(ds.FontSize * num) / 100.0);
		}
		val = Math.Max(8, val);
		string text = id + "|" + val;
		if (text == fontKey && family != null)
		{
			return;
		}
		foreach (Font value in fonts.Values)
		{
			value.Dispose();
		}
		fonts.Clear();
		fontKey = text;
		fontPx = val;
		UiFontDef def = ToolsConfig.GetFontDef(id);
		family = null;
		if (def.Files.Length != 0)
		{
			try
			{
				pfc = (PrivateFontCollection)(((object)pfc) ?? ((object)new PrivateFontCollection()));
				string text2 = Path.Combine(root, "fonts", def.Files[0]);
				if (File.Exists(text2))
				{
					pfc.AddFontFile(text2);
					family = ((IEnumerable<FontFamily>)((FontCollection)pfc).Families).FirstOrDefault((Func<FontFamily, bool>)((FontFamily f) => f.Name == def.Family)) ?? ((FontCollection)pfc).Families.LastOrDefault();
				}
			}
			catch
			{
				family = null;
			}
		}
		if (family == null)
		{
			try
			{
				family = new FontFamily(def.Family);
			}
			catch
			{
				family = FontFamily.GenericSansSerif;
			}
		}
	}

	private Font F(double px, bool bold)
	{
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Expected O, but got Unknown
		string key = Math.Round(px, 1) + "|" + bold;
		if (fonts.TryGetValue(key, out var value))
		{
			return value;
		}
		FontStyle val = (FontStyle)((bold && family.IsStyleAvailable((FontStyle)1)) ? 1 : 0);
		value = new Font(family, (float)Math.Max(6.0, px), val, (GraphicsUnit)2);
		fonts[key] = value;
		return value;
	}

	private void MeasureWrap(string text, double px, bool bold, double maxW, out double w, out double h)
	{
		SizeF sizeF = measureG.MeasureString(string.IsNullOrEmpty(text) ? " " : text, F(px, bold), (int)Math.Max(1.0, maxW), sf);
		w = sizeF.Width;
		h = sizeF.Height;
	}

	public void Update()
	{
		ds = ds ?? Drawer.ReadSettings(root);
		if (!Drawer.Shown(ds, gameRunning, open))
		{
			HideWindow();
			return;
		}
		EnsureFont();
		DrawerSettingsCopy drawerSettingsCopy = new DrawerSettingsCopy(ds)
		{
			FontSize = fontPx
		};
		geo = Drawer.Geometry(ScreenRect(), drawerSettingsCopy.S, Drawer.Pages.Length, open);
		areas = (open ? Drawer.Areas(geo, Drawer.Page(page).Search) : null);
		Color backColor = SafeColor(ds.BackgroundColor, "#0A1317");
		((Control)form).BackColor = backColor;
		double num = Math.Min(0.99, ds.Opacity);
		if (Math.Abs(((Form)form).Opacity - num) > 0.001)
		{
			((Form)form).Opacity = num;
		}
		try
		{
			form.SetCaptureExcluded(ds.HideFromCapture);
		}
		catch
		{
		}
		if (open && areas?.Search != null)
		{
			DrawerRect drawerRect = areas.Search;
			((Control)search).Font = F((double)fontPx * 0.9, bold: false);
			((Control)search).SetBounds(drawerRect.X, drawerRect.Y, drawerRect.Width, drawerRect.Height);
			string value;
			string text = (filter.TryGetValue(page, out value) ? value : "");
			if (((Control)search).Text != text)
			{
				searchBusy = true;
				try
				{
					((Control)search).Text = text;
				}
				finally
				{
					searchBusy = false;
				}
			}
			if (!((Control)search).Visible)
			{
				((Control)search).Visible = true;
			}
		}
		else if (((Control)search).Visible)
		{
			if (form.Typing)
			{
				form.EndTyping(giveBack: true);
			}
			((Control)search).Visible = false;
		}
		if (open)
		{
			RebuildRows();
		}
		DrawerRect window = geo.Window;
		NativeUtil.ShowNoActivate(((Control)form).Handle, window.X, window.Y, window.Width, window.Height);
		NativeUtil.KeepOnTop(((Control)form).Handle);
		shown = true;
		((Control)form).Invalidate();
	}

	private static Color SafeColor(string hex, string fallback)
	{
		try
		{
			return ColorTranslator.FromHtml(hex);
		}
		catch
		{
			return ColorTranslator.FromHtml(fallback);
		}
	}

	private Color Col(string c)
	{
		if (!(c == "accent"))
		{
			return SafeColor(c, "#E4F3F5");
		}
		return SafeColor(ds.AccentColor, "#38D0DE");
	}

	private List<Tuple<string, string>> QualityLines(Recipe rec)
	{
		List<Tuple<string, string>> list = new List<Tuple<string, string>> { Tuple.Create("No quality data", "muted") };
		if (rec == null || rec.IsWikelo)
		{
			return list;
		}
		try
		{
			if (qualityDoc == null)
			{
				string path = SettingsStore.DataFile(root, "quality-snapshot.json");
				if (File.Exists(path))
				{
					qualityDoc = J.ParseFile(path);
				}
			}
			if (qualityDoc == null || string.IsNullOrEmpty(rec.Id))
			{
				return list;
			}
			JsonElement e = J.Get(qualityDoc.RootElement, "recipes");
			if (!J.IsObj(e) || !J.Has(e, rec.Id))
			{
				return list;
			}
			JsonElement e2 = J.Get(e, rec.Id);
			List<Tuple<string, string>> list2 = new List<Tuple<string, string>> { Tuple.Create("How material quality changes the stats (modifiers as the Star Citizen Wiki API lists them):", "head") };
			foreach (JsonElement item in J.Arr(e2, "slots"))
			{
				string text = J.Str(item, "slot");
				string text2 = J.Str(item, "input");
				if (text2 != "")
				{
					text = text + " (" + text2 + ")";
				}
				list2.Add(Tuple.Create(text, "slot"));
				foreach (JsonElement item2 in J.Arr(item, "mods"))
				{
					list2.Add(Tuple.Create(QualityModText(item2), "mod"));
				}
			}
			return (list2.Count == 1) ? list : list2;
		}
		catch
		{
			return list;
		}
	}

	private static string QV(JsonElement e)
	{
		if (e.ValueKind != JsonValueKind.Number)
		{
			return J.Text(e);
		}
		return e.GetDouble().ToString("0.####", CultureInfo.InvariantCulture);
	}

	private static string QualityModText(JsonElement m)
	{
		string text = J.Str(m, "label");
		string text2 = J.Str(m, "better");
		string text3 = J.Str(m, "type");
		List<string> list = new List<string>();
		if (text2 == "higher")
		{
			list.Add("higher is better");
		}
		else if (text2 == "lower")
		{
			list.Add("lower is better");
		}
		List<JsonElement> list2 = J.List(m, "seg");
		string text5;
		if (list2.Count > 0)
		{
			List<string> list3 = new List<string>();
			List<string> list4 = new List<string>();
			foreach (JsonElement item in list2)
			{
				List<JsonElement> list5 = item.EnumerateArray().ToList();
				if (list5.Count >= 4)
				{
					string text4 = QV(list5[2]);
					if (QV(list5[3]) != text4)
					{
						text4 = text4 + " to " + QV(list5[3]);
					}
					list4.Add(text4);
					list3.Add("quality " + QV(list5[0]) + "-" + QV(list5[1]) + ": " + text4);
				}
			}
			if (text3 == "linear_integer_additive")
			{
				list.Insert(0, "whole steps, added");
			}
			if (list4.Distinct().Count() == 1 && list2.Count > 1)
			{
				IEnumerable<string> values = list2.Select(delegate(JsonElement s)
				{
					List<JsonElement> list8 = s.EnumerateArray().ToList();
					return (list8.Count < 2) ? "" : (QV(list8[0]) + "-" + QV(list8[1]));
				});
				text5 = text + ": " + list4[0] + " in each quality band (" + string.Join(", ", values) + ")";
			}
			else
			{
				text5 = text + ": " + string.Join("; ", list3);
			}
		}
		else
		{
			List<JsonElement> list6 = J.List(m, "q");
			List<JsonElement> list7 = J.List(m, "m");
			string text6 = ((list6.Count > 0) ? QV(list6[0]) : "?");
			string text7 = ((list6.Count > 1) ? QV(list6[1]) : "?");
			string text8 = ((list7.Count > 0) ? QV(list7[0]) : "?");
			string text9 = ((list7.Count > 1) ? QV(list7[1]) : "?");
			text5 = text + ": " + text8 + " at quality " + text6 + " to " + text9 + " at quality " + text7;
			if (text3 != "")
			{
				list.Insert(0, text3.Replace('_', ' '));
			}
		}
		if (list.Count > 0)
		{
			text5 = text5 + " (" + string.Join(", ", list) + ")";
		}
		return text5;
	}

	private bool Running(string id)
	{
		if (IsToolRunning != null)
		{
			return IsToolRunning(id);
		}
		return false;
	}

	private string ToolHotkey(string tool, string key, string def)
	{
		try
		{
			string[] array = new string[2]
			{
				SettingsStore.SettingsFile(root, tool + ".config.json"),
				Path.Combine(root, "tools", tool, "config.default.json")
			};
			for (int i = 0; i < array.Length; i++)
			{
				JsonObject jsonObject = Drawer.ReadObject(array[i]);
				if (jsonObject == null || !(jsonObject["hotkeys"] is JsonObject jsonObject2))
				{
					continue;
				}
				JsonNode jsonNode = jsonObject2[key];
				if (jsonNode != null)
				{
					string text = jsonNode.ToString().Trim();
					if (text != "")
					{
						return text;
					}
				}
			}
		}
		catch
		{
		}
		return def;
	}

	private void RebuildRows()
	{
		if (areas == null)
		{
			return;
		}
		string value;
		string text = (filter.TryGetValue(page, out value) ? value : "");
		List<DrawerRow> rows;
		try
		{
			if (page == "pinned" || page == "wish" || page == "wikelo")
			{
				BlueprintData data = Blueprints.ReadData(BpPath);
				rows = ((page == "pinned") ? Drawer.PinRows(data, game.Recipes, qualityOpen, ds.PinHideDone, QualityLines) : ((!(page == "wish")) ? Drawer.WikeloRows(data, game.Recipes, game.WikeloSources, text, wkOpen, ds.WikeloHideDone) : Drawer.WishRows(data, game.Recipes, text, ds.WishMissions, ds.WishNotes)));
			}
			else if (page == "refinery")
			{
				rows = Drawer.RefineryRows(Drawer.ReadRefineryJobs(SettingsStore.SettingsFile(root, "refinery-jobs.json")), DateTimeOffset.UtcNow.ToUnixTimeSeconds(), Running("refinery-timer"), ToolHotkey("refinery-timer", "capture", "Ctrl+Shift+R"), ToolHotkey("refinery-timer", "manager", "Ctrl+Shift+E"));
			}
			else if (page == "minerals")
			{
				scannables = scannables ?? Drawer.ReadScannables(root);
				List<string> tags = Drawer.ReadTags(SettingsStore.SettingsFile(root, "mining-tags.json"));
				rows = Drawer.MineralRows(scannables, tags, Drawer.ReadAlerts(root), text, Running("mining-overlay"), Drawer.SoundChoices(SettingsDir), Drawer.MiningLabelStyle(root));
			}
			else if (page == "hauling")
			{
				string path = SettingsStore.SettingsFile(root, "hauling.json");
				bool ok = true;
				string error = "";
				List<HaulLoad> loads;
				try
				{
					loads = Hauling.ReadHauling(path, out var _);
				}
				catch (Exception ex)
				{
					loads = new List<HaulLoad>();
					ok = !File.Exists(path);
					error = ex.Message;
				}
				rows = Drawer.HaulingRows(loads, ok, error, ds.HaulKey, game.UexPrices);
			}
			else
			{
				rows = Drawer.SettingsRows(ds);
			}
		}
		catch (Exception ex2)
		{
			rows = new List<DrawerRow> { Drawer.Row("Could not build this page: " + ex2.Message, "note", "#FFC857") };
		}
		layout = Drawer.Layout(rows, areas.List.Width, fontPx, MeasureWrap);
		scroll = Drawer.LimitScroll(scroll, layout.Height, areas.List.Height);
	}

	private static PointF Pt(double x, double y)
	{
		return new PointF((float)x, (float)y);
	}

	private void Icon(Graphics g, string kind, DrawerRect r, Color color, Color back)
	{
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Expected O, but got Unknown
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Expected O, but got Unknown
		//IL_07c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_07cf: Expected O, but got Unknown
		//IL_08ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b4: Expected O, but got Unknown
		double num = (double)r.X + (double)r.Width / 2.0;
		double num2 = (double)r.Y + (double)r.Height / 2.0;
		double num3 = (double)r.Width * 0.3;
		Pen val = new Pen(color, (float)Math.Max(1.5, (double)r.Width / 16.0));
		try
		{
			SolidBrush val2 = new SolidBrush(color);
			try
			{
				switch (kind)
				{
				case "pin":
					g.FillEllipse((Brush)(object)val2, (float)(num - num3 * 0.55), (float)(num2 - num3 * 1.05), (float)(num3 * 1.1), (float)(num3 * 0.8));
					g.FillPolygon((Brush)(object)val2, new PointF[4]
					{
						Pt(num - num3 * 0.32, num2 - num3 * 0.45),
						Pt(num + num3 * 0.32, num2 - num3 * 0.45),
						Pt(num + num3 * 0.62, num2 + num3 * 0.18),
						Pt(num - num3 * 0.62, num2 + num3 * 0.18)
					});
					g.DrawLine(val, (float)num, (float)(num2 + num3 * 0.18), (float)num, (float)(num2 + num3 * 1.1));
					return;
				case "star":
				{
					PointF[] array = new PointF[10];
					for (int i = 0; i < 10; i++)
					{
						double num6 = ((i % 2 == 1) ? (num3 * 0.45) : (num3 * 1.05));
						double num7 = (double)(-90 + i * 36) * Math.PI / 180.0;
						array[i] = Pt(num + num6 * Math.Cos(num7), num2 + num6 * Math.Sin(num7));
					}
					g.DrawPolygon(val, array);
					return;
				}
				case "trade":
				{
					double num4 = num2 - num3 * 0.45;
					double num5 = num2 + num3 * 0.45;
					g.DrawLine(val, (float)(num - num3), (float)num4, (float)(num + num3), (float)num4);
					g.DrawLine(val, (float)(num + num3), (float)num4, (float)(num + num3 * 0.55), (float)(num4 - num3 * 0.4));
					g.DrawLine(val, (float)(num + num3), (float)num4, (float)(num + num3 * 0.55), (float)(num4 + num3 * 0.4));
					g.DrawLine(val, (float)(num + num3), (float)num5, (float)(num - num3), (float)num5);
					g.DrawLine(val, (float)(num - num3), (float)num5, (float)(num - num3 * 0.55), (float)(num5 - num3 * 0.4));
					g.DrawLine(val, (float)(num - num3), (float)num5, (float)(num - num3 * 0.55), (float)(num5 + num3 * 0.4));
					return;
				}
				case "flask":
					g.FillPolygon((Brush)(object)val2, new PointF[4]
					{
						Pt(num - num3 * 0.62, num2 + num3 * 0.35),
						Pt(num + num3 * 0.62, num2 + num3 * 0.35),
						Pt(num + num3 * 0.95, num2 + num3 * 0.95),
						Pt(num - num3 * 0.95, num2 + num3 * 0.95)
					});
					g.DrawPolygon(val, new PointF[6]
					{
						Pt(num - num3 * 0.3, num2 - num3),
						Pt(num + num3 * 0.3, num2 - num3),
						Pt(num + num3 * 0.3, num2 - num3 * 0.3),
						Pt(num + num3 * 0.95, num2 + num3 * 0.95),
						Pt(num - num3 * 0.95, num2 + num3 * 0.95),
						Pt(num - num3 * 0.3, num2 - num3 * 0.3)
					});
					return;
				case "rock":
					g.DrawPolygon(val, new PointF[5]
					{
						Pt(num - num3 * 0.55, num2 - num3 * 0.85),
						Pt(num + num3 * 0.55, num2 - num3 * 0.85),
						Pt(num + num3 * 1.05, num2 - num3 * 0.2),
						Pt(num, num2 + num3 * 1.0),
						Pt(num - num3 * 1.05, num2 - num3 * 0.2)
					});
					g.DrawLine(val, (float)(num - num3 * 1.05), (float)(num2 - num3 * 0.2), (float)(num + num3 * 1.05), (float)(num2 - num3 * 0.2));
					g.DrawLine(val, (float)(num - num3 * 0.3), (float)(num2 - num3 * 0.2), (float)num, (float)(num2 + num3 * 1.0));
					g.DrawLine(val, (float)(num + num3 * 0.3), (float)(num2 - num3 * 0.2), (float)num, (float)(num2 + num3 * 1.0));
					g.DrawLine(val, (float)(num - num3 * 0.55), (float)(num2 - num3 * 0.85), (float)(num - num3 * 0.3), (float)(num2 - num3 * 0.2));
					g.DrawLine(val, (float)(num + num3 * 0.55), (float)(num2 - num3 * 0.85), (float)(num + num3 * 0.3), (float)(num2 - num3 * 0.2));
					return;
				case "crate":
					g.DrawRectangle(val, (float)(num - num3), (float)(num2 - num3 * 0.75), (float)(num3 * 2.0), (float)(num3 * 1.5));
					g.DrawLine(val, (float)(num - num3), (float)(num2 - num3 * 0.25), (float)(num + num3), (float)(num2 - num3 * 0.25));
					g.DrawLine(val, (float)(num - num3 * 0.35), (float)(num2 - num3 * 0.25), (float)(num - num3 * 0.35), (float)(num2 + num3 * 0.75));
					g.DrawLine(val, (float)(num + num3 * 0.35), (float)(num2 - num3 * 0.25), (float)(num + num3 * 0.35), (float)(num2 + num3 * 0.75));
					return;
				}
				Pen val3 = new Pen(color, (float)(num3 * 0.36));
				try
				{
					for (int j = 0; j < 8; j++)
					{
						double num8 = (double)(j * 45) * Math.PI / 180.0;
						g.DrawLine(val3, (float)(num + num3 * 0.6 * Math.Cos(num8)), (float)(num2 + num3 * 0.6 * Math.Sin(num8)), (float)(num + num3 * 1.05 * Math.Cos(num8)), (float)(num2 + num3 * 1.05 * Math.Sin(num8)));
					}
				}
				finally
				{
					((IDisposable)val3)?.Dispose();
				}
				g.FillEllipse((Brush)(object)val2, (float)(num - num3 * 0.78), (float)(num2 - num3 * 0.78), (float)(num3 * 1.56), (float)(num3 * 1.56));
				SolidBrush val4 = new SolidBrush(back);
				try
				{
					g.FillEllipse((Brush)(object)val4, (float)(num - num3 * 0.32), (float)(num2 - num3 * 0.32), (float)(num3 * 0.64), (float)(num3 * 0.64));
				}
				finally
				{
					((IDisposable)val4)?.Dispose();
				}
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

	private void PaintRow(Graphics g, DrawerLayoutItem it, int x0, int y0)
	{
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Expected O, but got Unknown
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Expected O, but got Unknown
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Expected O, but got Unknown
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Expected O, but got Unknown
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Expected O, but got Unknown
		//IL_0247: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Expected O, but got Unknown
		//IL_0291: Unknown result type (might be due to invalid IL or missing references)
		//IL_0298: Expected O, but got Unknown
		//IL_02cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e0: Expected O, but got Unknown
		//IL_02ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f6: Expected O, but got Unknown
		DrawerRow row = it.Row;
		if (row.Kind == "space")
		{
			return;
		}
		Color color = SafeColor(ds.AccentColor, "#38D0DE");
		if (row.Kind == "section")
		{
			Pen val = new Pen(SafeColor("#1E6C77", "#1E6C77"), 1f);
			try
			{
				g.DrawLine(val, x0, y0 + it.H - 1, x0 + layout.Width, y0 + it.H - 1);
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		if (it.Check != null)
		{
			DrawerCheck check = it.Check;
			int num = y0 + (check.Y - it.Y);
			Pen val2 = new Pen(color, 1.5f);
			try
			{
				g.DrawRectangle(val2, x0 + check.X, num, check.Size, check.Size);
			}
			finally
			{
				((IDisposable)val2)?.Dispose();
			}
			if (row.Checked)
			{
				SolidBrush val3 = new SolidBrush(color);
				try
				{
					g.FillRectangle((Brush)(object)val3, x0 + check.X + 3, num + 3, check.Size - 5, check.Size - 5);
				}
				finally
				{
					((IDisposable)val3)?.Dispose();
				}
			}
		}
		SolidBrush val4 = new SolidBrush(Col(row.Color));
		try
		{
			g.DrawString(row.Text, F((double)fontPx * row.Scale, row.Bold), (Brush)(object)val4, new RectangleF(x0 + it.TextX, y0 + 2, it.TextW, it.TextH + 2), sf);
		}
		finally
		{
			((IDisposable)val4)?.Dispose();
		}
		if (row.Right != "")
		{
			SolidBrush val5 = new SolidBrush(Col(row.Color));
			try
			{
				g.DrawString(row.Right, F((double)fontPx * row.Scale, bold: true), (Brush)(object)val5, (float)(x0 + it.RightX), (float)(y0 + 2));
			}
			finally
			{
				((IDisposable)val5)?.Dispose();
			}
		}
		foreach (DrawerLayoutButton button in it.Buttons)
		{
			int num2 = y0 + (button.Y - it.Y);
			SolidBrush val6 = new SolidBrush(SafeColor("#13282E", "#13282E"));
			try
			{
				g.FillRectangle((Brush)(object)val6, x0 + button.X, num2, button.W, button.H);
			}
			finally
			{
				((IDisposable)val6)?.Dispose();
			}
			Pen val7 = new Pen(SafeColor("#1E6C77", "#1E6C77"), 1f);
			try
			{
				g.DrawRectangle(val7, x0 + button.X, num2, button.W - 1, button.H - 1);
			}
			finally
			{
				((IDisposable)val7)?.Dispose();
			}
			StringFormat val8 = new StringFormat
			{
				Alignment = (StringAlignment)1,
				LineAlignment = (StringAlignment)1
			};
			try
			{
				SolidBrush val9 = new SolidBrush(SafeColor("#BDEFF4", "#BDEFF4"));
				try
				{
					g.DrawString(button.Text, F((double)fontPx * 0.8, bold: true), (Brush)(object)val9, new RectangleF(x0 + button.X, num2, button.W, button.H), val8);
				}
				finally
				{
					((IDisposable)val9)?.Dispose();
				}
			}
			finally
			{
				((IDisposable)val8)?.Dispose();
			}
		}
	}

	private void Paint(Graphics g)
	{
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Expected O, but got Unknown
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Expected O, but got Unknown
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Expected O, but got Unknown
		//IL_028b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0292: Expected O, but got Unknown
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Expected O, but got Unknown
		//IL_0305: Unknown result type (might be due to invalid IL or missing references)
		//IL_030c: Expected O, but got Unknown
		//IL_030c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0311: Unknown result type (might be due to invalid IL or missing references)
		//IL_031a: Expected O, but got Unknown
		//IL_03ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d1: Expected O, but got Unknown
		//IL_057d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0584: Expected O, but got Unknown
		//IL_05c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cc: Expected O, but got Unknown
		//IL_0672: Unknown result type (might be due to invalid IL or missing references)
		//IL_0679: Expected O, but got Unknown
		//IL_0679: Unknown result type (might be due to invalid IL or missing references)
		//IL_067e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0685: Unknown result type (might be due to invalid IL or missing references)
		//IL_068c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0699: Expected O, but got Unknown
		if (geo == null)
		{
			return;
		}
		g.SmoothingMode = (SmoothingMode)4;
		g.TextRenderingHint = (TextRenderingHint)4;
		g.Clear(SafeColor(ds.BackgroundColor, "#0A1317"));
		SolidBrush val = new SolidBrush(SafeColor("#071014", "#071014"));
		try
		{
			g.FillRectangle((Brush)(object)val, geo.Strip.X, geo.Strip.Y, geo.Strip.Width, geo.Strip.Height);
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
		Color color = SafeColor("#0F1E23", "#0F1E23");
		Color color2 = SafeColor("#14343B", "#14343B");
		Color color3 = SafeColor("#7E9FA6", "#7E9FA6");
		Color color4 = SafeColor(ds.AccentColor, "#38D0DE");
		for (int i = 0; i < geo.Tabs.Count; i++)
		{
			DrawerRect drawerRect = geo.Tabs[i];
			DrawerPage drawerPage = Drawer.Pages[i];
			bool flag = open && drawerPage.Id == page;
			Color color5 = (flag ? color2 : color);
			SolidBrush val2 = new SolidBrush(color5);
			try
			{
				g.FillRectangle((Brush)(object)val2, drawerRect.X, drawerRect.Y, drawerRect.Width, drawerRect.Height);
			}
			finally
			{
				((IDisposable)val2)?.Dispose();
			}
			Pen val3 = new Pen(flag ? color4 : SafeColor("#1E6C77", "#1E6C77"), (float)((!flag) ? 1 : 2));
			try
			{
				g.DrawRectangle(val3, drawerRect.X, drawerRect.Y, drawerRect.Width - 1, drawerRect.Height - 1);
			}
			finally
			{
				((IDisposable)val3)?.Dispose();
			}
			Icon(g, drawerPage.Icon, drawerRect, flag ? color4 : color3, color5);
		}
		if (!open || geo.Panel == null || areas == null || layout == null)
		{
			return;
		}
		DrawerRect panel = geo.Panel;
		Pen val4 = new Pen(SafeColor("#1E6C77", "#1E6C77"), 1f);
		try
		{
			g.DrawRectangle(val4, panel.X, panel.Y, panel.Width - 1, panel.Height - 1);
		}
		finally
		{
			((IDisposable)val4)?.Dispose();
		}
		Pen val5 = new Pen(color4, 2f);
		try
		{
			int num = ((geo.Edge == "right") ? (panel.X + panel.Width - 2) : (panel.X + 1));
			g.DrawLine(val5, num, panel.Y, num, panel.Y + panel.Height);
		}
		finally
		{
			((IDisposable)val5)?.Dispose();
		}
		DrawerPage drawerPage2 = Drawer.Page(page);
		SolidBrush val6 = new SolidBrush(color4);
		try
		{
			StringFormat val7 = new StringFormat
			{
				LineAlignment = (StringAlignment)1
			};
			try
			{
				g.DrawString(drawerPage2.Label, F((double)fontPx * 1.05, bold: true), (Brush)(object)val6, new RectangleF(areas.Head.X, areas.Head.Y, areas.Head.Width - areas.Close.Width, areas.Head.Height), val7);
			}
			finally
			{
				((IDisposable)val7)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)val6)?.Dispose();
		}
		DrawerRect close = areas.Close;
		Pen val8 = new Pen(color3, 2f);
		try
		{
			int num2 = (int)((double)close.Width * 0.3);
			g.DrawLine(val8, close.X + num2, close.Y + num2, close.X + close.Width - num2, close.Y + close.Height - num2);
			g.DrawLine(val8, close.X + close.Width - num2, close.Y + num2, close.X + num2, close.Y + close.Height - num2);
		}
		finally
		{
			((IDisposable)val8)?.Dispose();
		}
		DrawerRect list = areas.List;
		GraphicsState val9 = g.Save();
		g.SetClip(new Rectangle(list.X, list.Y, list.Width, list.Height));
		foreach (DrawerLayoutItem item in layout.Items)
		{
			int num3 = list.Y + item.Y - scroll;
			if (num3 + item.H >= list.Y && num3 <= list.Y + list.Height)
			{
				PaintRow(g, item, list.X, num3);
			}
		}
		g.Restore(val9);
		DrawerRect track = areas.Track;
		Tuple<int, int> tuple = Drawer.Thumb(layout.Height, list.Height, scroll, track.Height);
		if (tuple != null)
		{
			SolidBrush val10 = new SolidBrush(color);
			try
			{
				g.FillRectangle((Brush)(object)val10, track.X, track.Y, track.Width, track.Height);
			}
			finally
			{
				((IDisposable)val10)?.Dispose();
			}
			SolidBrush val11 = new SolidBrush(SafeColor("#1E6C77", "#1E6C77"));
			try
			{
				g.FillRectangle((Brush)(object)val11, track.X, track.Y + tuple.Item1, track.Width, tuple.Item2);
			}
			finally
			{
				((IDisposable)val11)?.Dispose();
			}
		}
		string text = ((DateTime.Now < statusUntil) ? status : "");
		Color color6 = SafeColor("#FFC857", "#FFC857");
		if (text == "")
		{
			text = ds.ToggleKey + " open / close   " + ds.NextKey + " next page";
			color6 = color3;
		}
		SolidBrush val12 = new SolidBrush(color6);
		try
		{
			StringFormat val13 = new StringFormat
			{
				LineAlignment = (StringAlignment)1,
				Trimming = (StringTrimming)3,
				FormatFlags = (StringFormatFlags)4096
			};
			try
			{
				g.DrawString(text, F((double)fontPx * 0.75, bold: false), (Brush)(object)val12, new RectangleF(areas.Foot.X, areas.Foot.Y, areas.Foot.Width, areas.Foot.Height), val13);
			}
			finally
			{
				((IDisposable)val13)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)val12)?.Dispose();
		}
	}

	private void SetStatus(string text)
	{
		status = text;
		statusUntil = DateTime.Now.AddSeconds(6.0);
		((Control)form).Invalidate();
	}

	private void Wheel(int delta)
	{
		if (open && layout != null && areas != null)
		{
			int num = Drawer.WheelScroll(scroll, delta, fontPx, layout.Height, areas.List.Height);
			if (num != scroll)
			{
				scroll = num;
				((Control)form).Invalidate();
			}
		}
	}

	private void Click(int x, int y)
	{
		if (geo == null)
		{
			return;
		}
		int num = Drawer.TabAt(geo, x, y);
		if (num >= 0)
		{
			string id = Drawer.Pages[num].Id;
			if (open && id == page)
			{
				ClosePanel();
			}
			else
			{
				OpenPage(id);
			}
		}
		else
		{
			if (!open || areas == null)
			{
				return;
			}
			if (areas.Close.Contains(x, y))
			{
				ClosePanel();
				return;
			}
			if (form.Typing)
			{
				try
				{
					form.EndTyping(giveBack: true);
				}
				catch
				{
				}
			}
			if (areas.Track.Contains(x, y))
			{
				Tuple<int, int> tuple = Drawer.Thumb(layout.Height, areas.List.Height, scroll, areas.Track.Height);
				if (tuple != null)
				{
					int num2 = (int)((double)areas.List.Height * 0.9);
					if (y < areas.Track.Y + tuple.Item1)
					{
						num2 = -num2;
					}
					scroll = Drawer.LimitScroll(scroll + num2, layout.Height, areas.List.Height);
					((Control)form).Invalidate();
				}
			}
			else if (areas.List.Contains(x, y) && layout != null)
			{
				DrawerHit drawerHit = Drawer.FindHit(layout, x - areas.List.X, y - areas.List.Y + scroll);
				if (drawerHit != null)
				{
					DoAction(drawerHit.Action);
				}
			}
		}
	}

	private static int Int(string s)
	{
		int.TryParse(s, out var result);
		return result;
	}

	private PinProgressItem PinItem(List<PinItem> list, string pinIdx, string itemIdx)
	{
		int num = Int(pinIdx);
		int num2 = Int(itemIdx);
		if (num < 0 || num >= list.Count)
		{
			return null;
		}
		PinItem pinItem = list[num];
		Recipe recipe = game.Recipes?.Find(pinItem.Recipe);
		if (recipe == null)
		{
			return null;
		}
		List<PinProgressItem> items = Drawer.Progress(recipe, pinItem).Items;
		if (num2 < 0 || num2 >= items.Count)
		{
			return null;
		}
		lastPin = pinItem;
		return items[num2];
	}

	private void Prompt(Action body)
	{
		nint num = IntPtr.Zero;
		try
		{
			num = DrawerForm.CurrentForeground();
		}
		catch
		{
		}
		try
		{
			body();
		}
		finally
		{
			try
			{
				if (num != IntPtr.Zero)
				{
					DrawerForm.GiveFocusTo(num);
				}
			}
			catch
			{
			}
		}
	}

	private void SaveBp(BlueprintData bp)
	{
		SettingsStore.EnsureSettingsDir(root);
		Blueprints.SaveData(BpPath, bp);
	}

	private void DoAction(string action)
	{
		string[] a = Drawer.SplitAction(action);
		string text = a[0];
		try
		{
			if (text.StartsWith("set-"))
			{
				Tuple<string, object> tuple = Drawer.SettingChange(ds, action);
				if (tuple != null)
				{
					Drawer.SaveChangedKey(SettingsStore.SettingsFile(root, "drawer.config.json"), Path.Combine(root, "tools", "drawer", "config.default.json"), tuple.Item1, tuple.Item2);
					ds = Drawer.ReadSettings(root);
					if (tuple.Item1 == "enabled")
					{
						if (!ds.Enabled)
						{
							open = false;
							Log?.Invoke("Launcher", "info", "The drawer is off. Use the Side Drawer card on the Tools tab to turn it back on.");
						}
						EnabledChanged?.Invoke(ds.Enabled);
					}
				}
				Update();
				return;
			}
			switch (text)
			{
			case "min-alert":
			case "min-color":
			case "min-bigger":
			case "min-vol":
			case "min-sound":
			{
				Tuple<string, object> tuple2 = Drawer.MineralAlertChange(Drawer.ReadAlerts(root), action, Drawer.SoundChoices(SettingsDir));
				if (tuple2 != null)
				{
					Drawer.SaveChangedKey(SettingsStore.SettingsFile(root, "mining-overlay.config.json"), Path.Combine(root, "tools", "mining-overlay", "config.default.json"), tuple2.Item1, tuple2.Item2);
				}
				RebuildRows();
				((Control)form).Invalidate();
				return;
			}
			default:
			{
				string path = SettingsStore.SettingsFile(root, "mining-tags.json");
				if (text == null)
				{
					break;
				}
				switch (text.Length)
				{
				case 7:
					switch (text[4])
					{
					case 't':
						if (text == "min-tag")
						{
							try
							{
								SettingsStore.EnsureSettingsDir(root);
								Drawer.WriteTags(path, Drawer.SwitchTag(Drawer.ReadTags(path), A(1)));
							}
							catch (Exception ex)
							{
								SetStatus("Could not save the tags: " + ex.Message);
							}
						}
						break;
					case 'q':
					{
						if (!(text == "pin-qfx"))
						{
							break;
						}
						BlueprintData blueprintData = Blueprints.ReadData(BpPath);
						int num = Int(A(1));
						if (num < 0 || num >= blueprintData.Pins.Count)
						{
							break;
						}
						Recipe recipe = game.Recipes?.Find(blueprintData.Pins[num].Recipe);
						if (recipe != null)
						{
							string item2 = NameFold.Fold(recipe.Name);
							if (!qualityOpen.Remove(item2))
							{
								qualityOpen.Add(item2);
							}
						}
						break;
					}
					case 'a':
						if (text == "wk-have")
						{
							BlueprintData blueprintData2 = Blueprints.ReadData(BpPath);
							PinProgressItem pinProgressItem = PinItem(blueprintData2.WikeloPins, A(1), A(2));
							if (pinProgressItem != null)
							{
								Blueprints.SetPinHave(lastPin, pinProgressItem.Name, Drawer.NewHave(pinProgressItem, A(3)));
								SaveBp(blueprintData2);
							}
						}
						break;
					case 'p':
						if (text == "wk-open")
						{
							string item = NameFold.Fold(A(1));
							if (!wkOpen.Remove(item))
							{
								wkOpen.Add(item);
							}
						}
						break;
					}
					break;
				case 9:
					switch (text[4])
					{
					default:
						goto end_IL_01d7;
					case 'c':
						if (text == "min-clear")
						{
							try
							{
								SettingsStore.EnsureSettingsDir(root);
								Drawer.WriteTags(path, new string[0]);
								SetStatus("Tags cleared.");
							}
							catch (Exception ex2)
							{
								SetStatus("Could not save the tags: " + ex2.Message);
							}
						}
						goto end_IL_01d7;
					case 's':
						if (!(text == "min-start"))
						{
							if (text == "ref-start")
							{
								StartToolById?.Invoke("refinery-timer");
							}
						}
						else
						{
							StartToolById?.Invoke("mining-overlay");
						}
						goto end_IL_01d7;
					case '-':
						if (text == "haul-done")
						{
							break;
						}
						goto end_IL_01d7;
					case 'u':
						if (text == "pin-unpin")
						{
							BlueprintData blueprintData10 = Blueprints.ReadData(BpPath);
							int num6 = Int(A(1));
							if (num6 >= 0 && num6 < blueprintData10.Pins.Count)
							{
								Blueprints.RemovePin(blueprintData10, blueprintData10.Pins[num6].Recipe);
								SaveBp(blueprintData10);
							}
						}
						goto end_IL_01d7;
					case 'p':
					{
						if (!(text == "pin-partq"))
						{
							goto end_IL_01d7;
						}
						BlueprintData blueprintData9 = Blueprints.ReadData(BpPath);
						PinProgressItem pinProgressItem3 = PinItem(blueprintData9.Pins, A(1), A(2));
						if (pinProgressItem3 == null)
						{
							goto end_IL_01d7;
						}
						PinItem pin = lastPin;
						string mat = pinProgressItem3.Name;
						Prompt(delegate
						{
							int value;
							string current = (pin.PartQ.TryGetValue(mat, out value) ? value.ToString() : "");
							string text4 = AskQuality(mat, current);
							if (text4 != null)
							{
								BlueprintData blueprintData11 = Blueprints.ReadData(BpPath);
								PinItem pinItem2 = blueprintData11.Pins.FirstOrDefault((PinItem p) => p.Recipe == pin.Recipe);
								if (pinItem2 != null)
								{
									if (text4.Trim() == "" || Int(text4) <= 0)
									{
										pinItem2.PartQ.Remove(mat);
									}
									else
									{
										pinItem2.PartQ[mat] = Blueprints.ClampQ(Int(text4));
									}
									SaveBp(blueprintData11);
								}
							}
						});
						goto end_IL_01d7;
					}
					}
					goto IL_05b9;
				case 8:
					switch (text[4])
					{
					case 't':
						if (text == "min-test")
						{
							string text3 = A(1);
							if (text3 == "")
							{
								text3 = "all";
							}
							AlertPreview.ShowSample(root, ui, Drawer.ReadAlerts(root), text3);
							SetStatus("Alert preview (" + text3 + ") played.");
						}
						break;
					case 'h':
						if (text == "pin-have")
						{
							BlueprintData blueprintData8 = Blueprints.ReadData(BpPath);
							PinProgressItem pinProgressItem2 = PinItem(blueprintData8.Pins, A(1), A(2));
							if (pinProgressItem2 != null)
							{
								Blueprints.SetPinHave(lastPin, pinProgressItem2.Name, Drawer.NewHave(pinProgressItem2, A(3)));
								SaveBp(blueprintData8);
							}
						}
						break;
					case '-':
					{
						if (!(text == "wish-pin"))
						{
							break;
						}
						BlueprintData blueprintData7 = Blueprints.ReadData(BpPath);
						int num5 = Int(A(1));
						if (num5 < 0 || num5 >= blueprintData7.Wishlist.Count)
						{
							break;
						}
						Recipe rec = game.Recipes?.Find(blueprintData7.Wishlist[num5].Name);
						if (rec == null)
						{
							break;
						}
						if (rec.IsWikelo)
						{
							if (Drawer.FindWikeloPin(blueprintData7, rec.Name) != null)
							{
								SetStatus("That trade is already pinned.");
								break;
							}
							if (blueprintData7.WikeloPins.Count >= 3)
							{
								SetStatus("You can pin up to " + 3 + " trades. Unpin one first.");
								break;
							}
							Blueprints.AddPin(blueprintData7, rec.Name, wikelo: true);
							SaveBp(blueprintData7);
							SetStatus("Pinned on the Wikelo page.");
						}
						else if (blueprintData7.Pins.Any((PinItem p) => NameFold.Fold(p.Recipe) == NameFold.Fold(rec.Name)))
						{
							SetStatus("That recipe is already pinned.");
						}
						else if (blueprintData7.Pins.Count >= 5)
						{
							SetStatus("You can pin up to " + 5 + " recipes. Unpin one first.");
						}
						else
						{
							Blueprints.AddPin(blueprintData7, rec.Name);
							SaveBp(blueprintData7);
							SetStatus("Pinned on the Pinned recipes page.");
						}
						break;
					}
					case 'n':
						if (text == "wk-unpin")
						{
							BlueprintData blueprintData6 = Blueprints.ReadData(BpPath);
							int num4 = Int(A(1));
							if (num4 >= 0 && num4 < blueprintData6.WikeloPins.Count)
							{
								Blueprints.RemovePin(blueprintData6, blueprintData6.WikeloPins[num4].Recipe, wikelo: true);
								SaveBp(blueprintData6);
							}
						}
						break;
					}
					break;
				case 6:
					switch (text[0])
					{
					case 'p':
						if (text == "pin-tq")
						{
							BlueprintData blueprintData5 = Blueprints.ReadData(BpPath);
							int num3 = Int(A(1));
							if (num3 >= 0 && num3 < blueprintData5.Pins.Count)
							{
								blueprintData5.Pins[num3].TargetQ = Blueprints.ClampQ(blueprintData5.Pins[num3].TargetQ + Int(A(2)));
								SaveBp(blueprintData5);
							}
						}
						break;
					case 'w':
						if (text == "wk-pin")
						{
							BlueprintData blueprintData4 = Blueprints.ReadData(BpPath);
							string text2 = A(1);
							PinItem pinItem = Drawer.FindWikeloPin(blueprintData4, text2);
							if (pinItem != null)
							{
								Blueprints.RemovePin(blueprintData4, pinItem.Recipe, wikelo: true);
								SaveBp(blueprintData4);
							}
							else if (blueprintData4.WikeloPins.Count >= 3)
							{
								SetStatus("You can pin up to " + 3 + " trades. Unpin one first.");
							}
							else
							{
								Blueprints.AddPin(blueprintData4, text2, wikelo: true);
								SaveBp(blueprintData4);
							}
						}
						break;
					}
					break;
				case 10:
					switch (text[0])
					{
					case 'w':
					{
						if (!(text == "wish-found"))
						{
							break;
						}
						BlueprintData blueprintData3 = Blueprints.ReadData(BpPath);
						int num2 = Int(A(1));
						if (num2 >= 0 && num2 < blueprintData3.Wishlist.Count)
						{
							WishItem wishItem = blueprintData3.Wishlist[num2];
							wishItem.Found = !wishItem.Found;
							wishItem.FoundOn = (wishItem.Found ? DateTime.Now.ToString("yyyy-MM-dd") : "");
							SaveBp(blueprintData3);
							if (wishItem.Found)
							{
								Log?.Invoke("Recipes", "info", "Found " + wishItem.Name + " (drawer).");
							}
						}
						break;
					}
					case 'r':
						if (!(text == "ref-manage"))
						{
							break;
						}
						Prompt(delegate
						{
							//IL_003c: Unknown result type (might be due to invalid IL or missing references)
							RefineryJobsDialog refineryJobsDialog = new RefineryJobsDialog(root, ui, () => GetTelemetryLive?.Invoke());
							try
							{
								((Form)refineryJobsDialog).ShowDialog();
							}
							finally
							{
								((IDisposable)(object)refineryJobsDialog)?.Dispose();
							}
						});
						break;
					}
					break;
				case 14:
					if (!(text == "haul-cleardone"))
					{
						break;
					}
					goto IL_05b9;
				case 13:
					if (!(text == "haul-clearall"))
					{
						break;
					}
					goto IL_05b9;
				case 11:
					if (text == "haul-manage")
					{
						Prompt(delegate
						{
							OpenHaulingManager?.Invoke();
						});
					}
					break;
				case 12:
					break;
					IL_05b9:
					HaulAction(text, A(1));
					break;
					end_IL_01d7:
					break;
				}
				break;
			}
			}
		}
		catch (Exception ex3)
		{
			SetStatus("Drawer: " + ex3.Message);
		}
		RebuildRows();
		((Control)form).Invalidate();
		string A(int i)
		{
			if (i >= a.Length)
			{
				return "";
			}
			return a[i];
		}
	}

	private void HaulAction(string verb, string id)
	{
		string path = SettingsStore.SettingsFile(root, "hauling.json");
		int skipped;
		List<HaulLoad> loads = Hauling.ReadHauling(path, out skipped);
		switch (verb)
		{
		case "haul-done":
		{
			HaulLoad haulLoad = loads.FirstOrDefault((HaulLoad x) => x.Id == id);
			if (haulLoad != null)
			{
				haulLoad.Delivered = !haulLoad.Delivered;
			}
			break;
		}
		case "haul-cleardone":
			loads = loads.Where((HaulLoad l) => !l.Delivered).ToList();
			break;
		case "haul-clearall":
		{
			if (loads.Count == 0)
			{
				return;
			}
			bool yes = false;
			Prompt(delegate
			{
				//IL_0030: Unknown result type (might be due to invalid IL or missing references)
				//IL_0036: Invalid comparison between Unknown and I4
				yes = (int)MessageBox.Show("Clear all " + loads.Count + " hauling loads?", "SC Tools", (MessageBoxButtons)4, (MessageBoxIcon)32) == 6;
			});
			if (!yes)
			{
				return;
			}
			loads.Clear();
			break;
		}
		}
		SettingsStore.EnsureSettingsDir(root);
		SettingsStore.WriteTextSafe(path, Hauling.ToJson(loads));
	}

	private string AskQuality(string material, string current)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Expected O, but got Unknown
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Expected O, but got Unknown
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Expected O, but got Unknown
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Expected O, but got Unknown
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Expected O, but got Unknown
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Invalid comparison between Unknown and I4
		Form val = new Form
		{
			Text = "Quality for " + material,
			FormBorderStyle = (FormBorderStyle)3,
			StartPosition = (FormStartPosition)1,
			MinimizeBox = false,
			MaximizeBox = false,
			ClientSize = new Size(340, 120),
			TopMost = true,
			BackColor = UiTheme.Panel,
			ForeColor = UiTheme.Text
		};
		try
		{
			Label val2 = new Label
			{
				Text = "Quality target for " + material + " (blank = use the pin's target):",
				Location = new Point(12, 10),
				Size = new Size(316, 36),
				ForeColor = UiTheme.Text,
				UseMnemonic = false
			};
			TextBox val3 = new TextBox
			{
				Text = current,
				Location = new Point(12, 50),
				Width = 120
			};
			Button val4 = new Button
			{
				Text = "OK",
				DialogResult = (DialogResult)1,
				Location = new Point(160, 82),
				Width = 80,
				UseMnemonic = false
			};
			Button val5 = new Button
			{
				Text = "Cancel",
				DialogResult = (DialogResult)2,
				Location = new Point(248, 82),
				Width = 80,
				UseMnemonic = false
			};
			((Control)val).Controls.AddRange((Control[])(object)new Control[4]
			{
				(Control)val2,
				(Control)val3,
				(Control)val4,
				(Control)val5
			});
			val.AcceptButton = (IButtonControl)(object)val4;
			val.CancelButton = (IButtonControl)(object)val5;
			return ((int)val.ShowDialog() == 1) ? ((Control)val3).Text : null;
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	private static bool ComboDown(string combo)
	{
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		string[] array = (combo ?? "").Split(new char[1] { '+' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 0)
		{
			return false;
		}
		string[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			string text = array2[i].Trim();
			Keys result;
			int num = (text.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ? 17 : (text.Equals("Shift", StringComparison.OrdinalIgnoreCase) ? 16 : (text.Equals("Alt", StringComparison.OrdinalIgnoreCase) ? 18 : (Enum.TryParse<Keys>(text, ignoreCase: true, out result) ? ((int)result) : 0))));
			if (num == 0 || !NativeUtil.IsKeyDown(num))
			{
				return false;
			}
		}
		return true;
	}

	private bool Pressed(string name, bool down)
	{
		bool value;
		bool flag = keyWas.TryGetValue(name, out value) && value;
		keyWas[name] = down;
		if (down)
		{
			return !flag;
		}
		return false;
	}

	private void PollKeys()
	{
		if (Pressed("haul", ComboDown(ds.HaulKey)))
		{
			OpenHaulingManager?.Invoke();
		}
		if (ds.Enabled)
		{
			if (Pressed("toggle", ComboDown(ds.ToggleKey)))
			{
				if (open)
				{
					ClosePanel();
				}
				else
				{
					OpenPage(page);
				}
			}
			if (Pressed("next", ComboDown(ds.NextKey)))
			{
				if (open)
				{
					OpenPage(Drawer.NextPageId(page));
				}
				else
				{
					OpenPage(page);
				}
			}
			if (Pressed("click", ComboDown(ds.ClickKey)))
			{
				clickManual = !clickManual;
				SetStatus(clickManual ? ("Drawer clickable. " + ds.ClickKey + " again: click-through in game.") : ("Drawer click-through in game. Hold " + ds.InteractKey + " to click it."));
			}
		}
		if (shown)
		{
			int num = ((ds.InteractKey.Length == 1) ? char.ToUpperInvariant(ds.InteractKey[0]) : '\0');
			bool interactDown = num > 0 && NativeUtil.IsKeyDown(num);
			string b = "StarCitizen";
			if (!string.IsNullOrWhiteSpace(settings.GameProcessName))
			{
				b = settings.GameProcessName.Trim().Replace(".exe", "");
			}
			bool gameInFront = false;
			try
			{
				gameInFront = string.Equals(DrawerForm.ForegroundProcessName(), b, StringComparison.OrdinalIgnoreCase);
			}
			catch
			{
			}
			bool cursorOverDrawer = ((Control)form).Bounds.Contains(Cursor.Position);
			bool cursorShowing = true;
			try
			{
				cursorShowing = DrawerForm.CursorShowing();
			}
			catch
			{
			}
			bool flag = Drawer.Clickable(interactDown, cursorShowing, cursorOverDrawer, gameInFront, clickManual, clickable, form.Typing);
			if (flag != clickable || form.ClickThrough == flag)
			{
				clickable = flag;
				form.SetClickThrough(!flag);
			}
		}
	}

	public void Dispose()
	{
		Timer obj = pollTimer;
		if (obj != null)
		{
			obj.Stop();
		}
		((Component)(object)pollTimer)?.Dispose();
		Timer obj2 = tickTimer;
		if (obj2 != null)
		{
			obj2.Stop();
		}
		((Component)(object)tickTimer)?.Dispose();
		foreach (Font value in fonts.Values)
		{
			value.Dispose();
		}
		Graphics obj3 = measureG;
		if (obj3 != null)
		{
			obj3.Dispose();
		}
		qualityDoc?.Dispose();
		((Component)(object)form)?.Dispose();
	}
}
