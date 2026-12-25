using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;

namespace ScTools.Core;

public static class Drawer
{
	public static readonly DrawerPage[] Pages = new DrawerPage[7]
	{
		new DrawerPage
		{
			Id = "pinned",
			Label = "Pinned recipes",
			Icon = "pin",
			Search = false
		},
		new DrawerPage
		{
			Id = "wish",
			Label = "Wishlist",
			Icon = "star",
			Search = true
		},
		new DrawerPage
		{
			Id = "wikelo",
			Label = "Wikelo trades",
			Icon = "trade",
			Search = true
		},
		new DrawerPage
		{
			Id = "refinery",
			Label = "Refinery jobs",
			Icon = "flask",
			Search = false
		},
		new DrawerPage
		{
			Id = "minerals",
			Label = "Minerals",
			Icon = "rock",
			Search = true
		},
		new DrawerPage
		{
			Id = "hauling",
			Label = "Hauling",
			Icon = "crate",
			Search = false
		},
		new DrawerPage
		{
			Id = "settings",
			Label = "Drawer settings",
			Icon = "gear",
			Search = false
		}
	};

	public const int MaxPins = 5;

	public const int MaxWikeloPins = 3;

	public static readonly Tuple<string, string>[] FontChoices = new Tuple<string, string>[5]
	{
		Tuple.Create("app", "Match app (SC Tools font and text size)"),
		Tuple.Create("standard", "Standard (Segoe UI)"),
		Tuple.Create("opendyslexic", "OpenDyslexic"),
		Tuple.Create("atkinson", "Atkinson Hyperlegible"),
		Tuple.Create("lexend", "Lexend")
	};

	public static readonly Tuple<string, string>[] AlertColors = new Tuple<string, string>[7]
	{
		Tuple.Create("#7CFC9A", "Green"),
		Tuple.Create("#FFD166", "Gold"),
		Tuple.Create("#4DD8FF", "Cyan"),
		Tuple.Create("#FF9F43", "Orange"),
		Tuple.Create("#FF6EC7", "Pink"),
		Tuple.Create("#FF4D4D", "Red"),
		Tuple.Create("#FFFFFF", "White")
	};

	private static readonly Regex Hex = new Regex("^#[0-9A-Fa-f]{6}$");

	private static readonly Regex HotkeyRx = new Regex("^(Ctrl\\+|Shift\\+|Alt\\+)*[A-Za-z0-9]$|^(Ctrl\\+|Shift\\+|Alt\\+)+F([1-9]|1[0-2])$", RegexOptions.IgnoreCase);

	public static readonly string[] KnownRefineryStations = new string[13]
	{
		"ARC-L1 Wide Forest Station", "ARC-L2 Lively Pathway Station", "ARC-L4 Faint Glen Station", "CRU-L1 Ambitious Dream Station", "HUR-L1 Green Glade Station", "HUR-L2 Faithful Dream Station", "MIC-L1 Shallow Frontier Station", "MIC-L2 Long Forest Station", "MIC-L5 Modern Icarus Station", "Checkmate Station",
		"Orbituary", "Ruin Station", "Levski"
	};

	public static JsonObject ReadObject(string path)
	{
		try
		{
			if (!File.Exists(path))
			{
				return new JsonObject();
			}
			string text = File.ReadAllText(path);
			if (text.Length > 0 && text[0] == '\ufeff')
			{
				text = text.Substring(1);
			}
			if (string.IsNullOrWhiteSpace(text))
			{
				return new JsonObject();
			}
			return (JsonNode.Parse(text, null, new JsonDocumentOptions
			{
				AllowTrailingCommas = true,
				CommentHandling = JsonCommentHandling.Skip
			}) as JsonObject) ?? new JsonObject();
		}
		catch
		{
			return null;
		}
	}

	private static JsonNode GetPath(JsonObject o, string key)
	{
		if (o == null)
		{
			return null;
		}
		string[] array = key.Split('.');
		JsonNode jsonNode = o;
		string[] array2 = array;
		foreach (string propertyName in array2)
		{
			if (jsonNode is JsonObject jsonObject && jsonObject.TryGetPropertyValue(propertyName, out JsonNode jsonNode2))
			{
				jsonNode = jsonNode2;
				continue;
			}
			return null;
		}
		return jsonNode;
	}

	private static JsonNode Pick(JsonObject user, JsonObject defs, string key)
	{
		return GetPath(user, key) ?? GetPath(defs, key);
	}

	private static string S(JsonNode n)
	{
		if (n is JsonValue jsonValue)
		{
			if (jsonValue.TryGetValue<string>(out string value))
			{
				return value;
			}
			return n.ToJsonString().Trim('"');
		}
		return "";
	}

	private static bool? B(JsonNode n)
	{
		if (n is JsonValue jsonValue && jsonValue.TryGetValue<bool>(out var value))
		{
			return value;
		}
		return null;
	}

	private static double? D(JsonNode n)
	{
		if (n is JsonValue jsonValue)
		{
			if (jsonValue.TryGetValue<double>(out var value))
			{
				return value;
			}
			if (jsonValue.TryGetValue<string>(out string value2) && double.TryParse(value2, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
			{
				return value;
			}
		}
		return null;
	}

	private static double Num(JsonNode n, double def, double min, double max)
	{
		double valueOrDefault = D(n).GetValueOrDefault(def);
		return Math.Max(min, Math.Min(max, valueOrDefault));
	}

	private static string Hotkey(JsonNode n, string def)
	{
		string text = S(n).Trim();
		if (text == "")
		{
			return def;
		}
		string[] array = (from p in text.Split('+')
			select p.Trim() into p
			where p != ""
			select p).ToArray();
		if (array.Length == 0)
		{
			return def;
		}
		List<string> list = new List<string>();
		for (int i = 0; i < array.Length - 1; i++)
		{
			string item;
			switch (array[i].ToLowerInvariant())
			{
			case "ctrl":
			case "control":
				item = "Ctrl";
				break;
			case "shift":
				item = "Shift";
				break;
			case "alt":
				item = "Alt";
				break;
			default:
				return def;
			}
			if (!list.Contains(item))
			{
				list.Add(item);
			}
		}
		string text2 = array[^1];
		if (text2.Length == 1)
		{
			text2 = text2.ToUpperInvariant();
		}
		else
		{
			if (!Regex.IsMatch(text2, "^[fF]([1-9]|1[0-2])$"))
			{
				return def;
			}
			text2 = "F" + text2.Substring(1);
		}
		string[] source = new string[3] { "Ctrl", "Shift", "Alt" };
		return string.Join("+", source.Where(list.Contains).Concat(new string[1] { text2 }));
	}

	public static DrawerSettings ReadSettings(string root)
	{
		JsonObject defs = ReadObject(Path.Combine(root, "tools", "drawer", "config.default.json")) ?? new JsonObject();
		JsonObject user = ReadObject(SettingsStore.SettingsFile(root, "drawer.config.json")) ?? new JsonObject();
		DrawerSettings drawerSettings = new DrawerSettings();
		drawerSettings.Enabled = B(Pick(user, defs, "enabled")).GetValueOrDefault(true);
		string text = S(Pick(user, defs, "edge")).Trim().ToLowerInvariant();
		drawerSettings.Edge = ((text == "right") ? "right" : "left");
		string text2 = S(Pick(user, defs, "monitor")).Trim();
		if (text2 != "")
		{
			drawerSettings.Monitor = text2;
		}
		string text3 = S(Pick(user, defs, "showWhen")).Trim().ToLowerInvariant();
		drawerSettings.ShowWhen = ((text3 == "game") ? "game" : "always");
		drawerSettings.HideFromCapture = B(Pick(user, defs, "hideFromScreenshots")).GetValueOrDefault(true);
		string text4 = S(Pick(user, defs, "fontChoice")).Trim();
		if (text4 != "")
		{
			drawerSettings.FontChoice = text4;
		}
		drawerSettings.OffsetY = (int)Num(Pick(user, defs, "offsetY"), 160.0, 0.0, 4000.0);
		drawerSettings.PanelWidth = (int)Num(Pick(user, defs, "panelWidth"), 400.0, 260.0, 900.0);
		drawerSettings.PanelHeight = (int)Num(Pick(user, defs, "panelHeight"), 680.0, 260.0, 2000.0);
		drawerSettings.FontSize = (int)Num(Pick(user, defs, "fontSize"), 16.0, 10.0, 36.0);
		drawerSettings.Opacity = Math.Round(Num(Pick(user, defs, "opacity"), 0.92, 0.3, 1.0), 2);
		drawerSettings.ToggleKey = Hotkey(Pick(user, defs, "hotkeys.toggle"), "Ctrl+Shift+D");
		drawerSettings.NextKey = Hotkey(Pick(user, defs, "hotkeys.nextPage"), "Ctrl+Shift+N");
		drawerSettings.HaulKey = Hotkey(Pick(user, defs, "hotkeys.hauling"), "Ctrl+Shift+H");
		drawerSettings.ClickKey = Hotkey(Pick(user, defs, "hotkeys.clickToggle"), "Ctrl+Shift+I");
		string text5 = S(Pick(user, defs, "interactKey")).Trim();
		if (text5.Length == 1 && char.IsLetterOrDigit(text5[0]))
		{
			drawerSettings.InteractKey = text5.ToUpperInvariant();
		}
		string text6 = S(Pick(user, defs, "backgroundColor"));
		if (Hex.IsMatch(text6))
		{
			drawerSettings.BackgroundColor = text6;
		}
		string text7 = S(Pick(user, defs, "accentColor"));
		if (Hex.IsMatch(text7))
		{
			drawerSettings.AccentColor = text7;
		}
		drawerSettings.PinHideDone = B(Pick(user, defs, "pages.pinnedHideDone")).GetValueOrDefault();
		drawerSettings.WishMissions = B(Pick(user, defs, "pages.wishShowMissions")).GetValueOrDefault(true);
		drawerSettings.WishNotes = B(Pick(user, defs, "pages.wishShowNotes")).GetValueOrDefault(true);
		drawerSettings.WikeloHideDone = B(Pick(user, defs, "pages.wikeloHideDone")).GetValueOrDefault();
		return drawerSettings;
	}

	public static void SaveChangedKey(string path, string defaultsPath, string key, object value)
	{
		JsonObject jsonObject = ReadObject(path);
		if (jsonObject == null)
		{
			try
			{
				File.Copy(path, Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json"), overwrite: true);
			}
			catch
			{
			}
			jsonObject = new JsonObject();
		}
		JsonObject o = (string.IsNullOrEmpty(defaultsPath) ? new JsonObject() : (ReadObject(defaultsPath) ?? new JsonObject()));
		JsonNode jsonNode = ((value == null) ? null : JsonValue.Create(value));
		if (value is bool value2)
		{
			jsonNode = JsonValue.Create(value2);
		}
		JsonNode path2 = GetPath(o, key);
		bool flag = path2 != null && jsonNode != null && SameValue(path2, jsonNode);
		string[] array = key.Split('.');
		JsonObject jsonObject2 = jsonObject;
		for (int i = 0; i < array.Length - 1; i++)
		{
			JsonObject jsonObject3 = jsonObject2[array[i]] as JsonObject;
			if (jsonObject3 == null)
			{
				jsonObject3 = new JsonObject();
				jsonObject2[array[i]] = jsonObject3;
			}
			jsonObject2 = jsonObject3;
		}
		if (flag)
		{
			jsonObject2.Remove(array[^1]);
		}
		else
		{
			jsonObject2[array[^1]] = jsonNode;
		}
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		SettingsStore.WriteTextSafe(path, jsonObject.ToJsonString(new JsonSerializerOptions
		{
			WriteIndented = true,
			TypeInfoResolver = new DefaultJsonTypeInfoResolver()
		}) + Environment.NewLine);
	}

	private static bool SameValue(JsonNode a, JsonNode b)
	{
		double? num = D(a);
		double? num2 = D(b);
		if (num.HasValue && num2.HasValue && (!(a is JsonValue jsonValue) || !jsonValue.TryGetValue<string>(out string value)) && (!(b is JsonValue jsonValue2) || !jsonValue2.TryGetValue<string>(out value)))
		{
			return Math.Abs(num.Value - num2.Value) < 1E-09;
		}
		bool? flag = B(a);
		bool? flag2 = B(b);
		if (flag.HasValue && flag2.HasValue)
		{
			return flag == flag2;
		}
		if (a is JsonValue jsonValue3 && jsonValue3.TryGetValue<string>(out string value2) && b is JsonValue jsonValue4 && jsonValue4.TryGetValue<string>(out string value3))
		{
			return value2 == value3;
		}
		return false;
	}

	public static DrawerPage Page(string id)
	{
		DrawerPage[] pages = Pages;
		foreach (DrawerPage drawerPage in pages)
		{
			if (drawerPage.Id == id)
			{
				return drawerPage;
			}
		}
		return Pages[0];
	}

	public static string NextPageId(string id)
	{
		for (int i = 0; i < Pages.Length; i++)
		{
			if (Pages[i].Id == id)
			{
				return Pages[(i + 1) % Pages.Length].Id;
			}
		}
		return Pages[0].Id;
	}

	public static bool Shown(DrawerSettings ds, bool gameRunning, bool open)
	{
		if (!ds.Enabled)
		{
			return false;
		}
		if (ds.ShowWhen == "game")
		{
			return gameRunning || open;
		}
		return true;
	}

	public static int TabSize(int fontSize)
	{
		return (int)Math.Max(30.0, Math.Min(72.0, Math.Round((double)fontSize * 2.4, MidpointRounding.AwayFromZero)));
	}

	public static DrawerGeometry Geometry(DrawerRect screen, DrawerSettings ds, int tabCount, bool open)
	{
		int num = TabSize(ds.FontSize);
		int num2 = 6;
		int num3 = num + 2 * num2;
		int num4 = num2 + tabCount * (num + num2);
		int num5 = Math.Min(Math.Max(0, ds.OffsetY), Math.Max(0, screen.Height - num4));
		int num6 = Math.Max(200, Math.Min(ds.PanelWidth, screen.Width - num3 - 20));
		int num7 = Math.Max(num4, Math.Min(ds.PanelHeight, screen.Height - num5 - 8));
		int num8 = num3;
		int h = num4;
		if (open)
		{
			num8 = num3 + num6;
			h = num7;
		}
		int x;
		int num9;
		int x2;
		if (ds.Edge == "right")
		{
			x = screen.X + screen.Width - num8;
			num9 = num8 - num3;
			x2 = 0;
		}
		else
		{
			x = screen.X;
			num9 = 0;
			x2 = num3;
		}
		DrawerGeometry drawerGeometry = new DrawerGeometry
		{
			TabSize = num,
			Edge = ds.Edge,
			Open = open,
			FontSize = ds.FontSize
		};
		drawerGeometry.Window = new DrawerRect(x, screen.Y + num5, num8, h);
		drawerGeometry.Strip = new DrawerRect(num9, 0, num3, num4);
		for (int i = 0; i < tabCount; i++)
		{
			drawerGeometry.Tabs.Add(new DrawerRect(num9 + num2, num2 + i * (num + num2), num, num));
		}
		if (open)
		{
			drawerGeometry.Panel = new DrawerRect(x2, 0, num6, num7);
		}
		return drawerGeometry;
	}

	public static int TabAt(DrawerGeometry geo, double x, double y)
	{
		for (int i = 0; i < geo.Tabs.Count; i++)
		{
			if (geo.Tabs[i].Contains(x, y))
			{
				return i;
			}
		}
		return -1;
	}

	public static DrawerAreas Areas(DrawerGeometry geo, bool search)
	{
		DrawerRect panel = geo.Panel;
		if (panel == null)
		{
			return null;
		}
		double num = geo.FontSize;
		int num2 = 10;
		int num3 = (int)Math.Round(num * 2.2, MidpointRounding.AwayFromZero);
		int num4 = (int)Math.Round(num * 1.9, MidpointRounding.AwayFromZero);
		int num5 = (int)Math.Round(num * 1.5, MidpointRounding.AwayFromZero);
		DrawerAreas drawerAreas = new DrawerAreas();
		drawerAreas.Head = new DrawerRect(panel.X + num2, panel.Y + 6, panel.Width - 2 * num2, num3);
		drawerAreas.Close = new DrawerRect(panel.X + panel.Width - num2 - num3, panel.Y + 6, num3, num3);
		int num6 = panel.Y + 6 + num3 + 4;
		if (search)
		{
			drawerAreas.Search = new DrawerRect(panel.X + num2, num6, panel.Width - 2 * num2, num4);
			num6 += num4 + 8;
		}
		drawerAreas.Foot = new DrawerRect(panel.X + num2, panel.Y + panel.Height - num5 - 6, panel.Width - 2 * num2, num5);
		int num7 = 8;
		int h = Math.Max(20, drawerAreas.Foot.Y - 6 - num6);
		drawerAreas.List = new DrawerRect(panel.X + num2, num6, panel.Width - 2 * num2 - num7 - 6, h);
		drawerAreas.Track = new DrawerRect(drawerAreas.List.X + drawerAreas.List.Width + 6, num6, num7, h);
		return drawerAreas;
	}

	public static DrawerRow Row(string text, string kind = "item", string color = "", int indent = 0, string action = "", IEnumerable<DrawerButton> buttons = null, string right = "", bool? check = null)
	{
		bool bold = kind == "title" || kind == "section";
		double scale = 1.0;
		switch (kind)
		{
		case "section":
		case "sub":
		case "note":
			scale = 0.8;
			break;
		case "item":
		case "check":
		case "link":
			scale = 0.9;
			break;
		case "space":
			scale = 0.5;
			break;
		}
		if (string.IsNullOrEmpty(color))
		{
			switch (kind)
			{
			case "section":
			case "link":
				color = "accent";
				break;
			case "title":
				color = "#FFFFFF";
				break;
			case "sub":
			case "note":
				color = "#7E9FA6";
				break;
			default:
				color = "#E4F3F5";
				break;
			}
		}
		DrawerRow drawerRow = new DrawerRow
		{
			Text = (text ?? ""),
			Kind = kind,
			Color = color,
			Indent = indent,
			Action = (action ?? ""),
			Right = (right ?? ""),
			Checked = check.GetValueOrDefault(),
			Bold = bold,
			Scale = scale
		};
		if (buttons != null)
		{
			drawerRow.Buttons.AddRange(buttons.Where((DrawerButton b) => b != null));
		}
		return drawerRow;
	}

	private static DrawerButton Btn(string t, string a)
	{
		return new DrawerButton(t, a);
	}

	public static PinProgressInfo Progress(Recipe rec, PinItem pin)
	{
		PinProgressInfo pinProgressInfo = new PinProgressInfo();
		foreach (RecipeNeed item in Blueprints.Needs(rec))
		{
			double value = 0.0;
			if (pin != null && !pin.Have.TryGetValue(item.Name, out value))
			{
				value = 0.0;
			}
			bool flag = value >= item.Need - 1E-07;
			if (flag)
			{
				pinProgressInfo.DoneCount++;
			}
			int targetQ = pin?.TargetQ ?? 0;
			if (pin != null && pin.PartQ.TryGetValue(item.Name, out var value2))
			{
				targetQ = value2;
			}
			pinProgressInfo.Items.Add(new PinProgressItem
			{
				Name = item.Name,
				Unit = item.Unit,
				Need = item.Need,
				Have = value,
				MinQ = item.MinQ,
				TargetQ = targetQ,
				Done = flag
			});
		}
		pinProgressInfo.Total = pinProgressInfo.Items.Count;
		pinProgressInfo.Ready = pinProgressInfo.Items.Count > 0 && pinProgressInfo.DoneCount == pinProgressInfo.Items.Count;
		return pinProgressInfo;
	}

	private static string Num3(double v)
	{
		return Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture);
	}

	private static string QualityText(int minQ, int targetQ)
	{
		if (targetQ > 0 && targetQ > minQ)
		{
			if (minQ > 0)
			{
				return "aim Q" + targetQ + "+ (min " + minQ + ")";
			}
			return "aim Q" + targetQ + "+";
		}
		if (minQ > 0)
		{
			return "Q" + minQ + "+";
		}
		return "";
	}

	public static string ItemText(PinProgressItem it)
	{
		string text = Num3(it.Have) + "/" + Num3(it.Need);
		if (it.Unit == "scu")
		{
			text += " SCU";
		}
		string text2 = it.Name + "  " + text;
		string text3 = QualityText(it.MinQ, it.TargetQ);
		if (text3 != "")
		{
			text2 = text2 + "  " + text3;
		}
		return text2;
	}

	public static double HaveStep(PinProgressItem it)
	{
		if (it.Unit == "scu")
		{
			double num = Math.Round(it.Need / 10.0, 2);
			if (num < 0.01)
			{
				num = 0.01;
			}
			return num;
		}
		return 1.0;
	}

	public static double NewHave(PinProgressItem it, string dir)
	{
		if (dir == "fill")
		{
			if (!it.Done)
			{
				return it.Need;
			}
			return 0.0;
		}
		double have = it.Have;
		double num = HaveStep(it);
		have = ((!(dir == "up")) ? (have - num) : (have + num));
		if (have < 0.0)
		{
			have = 0.0;
		}
		return Math.Round(have, 3);
	}

	public static List<DrawerRow> PinRows(BlueprintData data, RecipeIndex index, HashSet<string> qualityOpen, bool hideDone, Func<Recipe, List<Tuple<string, string>>> qualityLines)
	{
		List<DrawerRow> list = new List<DrawerRow>();
		int count = data.Pins.Count;
		list.Add(Row("PINNED RECIPES (" + count + "/" + 5 + ")", "section"));
		if (count == 0)
		{
			list.Add(Row("Nothing pinned yet. Pin recipes on Blueprints > Recipes in SC Tools, or with Pin on the Wishlist page here.", "note"));
			return list;
		}
		for (int i = 0; i < count; i++)
		{
			PinItem pinItem = data.Pins[i];
			Recipe recipe = index?.Find(pinItem.Recipe);
			if (recipe == null)
			{
				list.Add(Row(pinItem.Recipe + " - recipe not found", "title", "#FF9F6B", 0, "", new DrawerButton[1] { Btn("x", "pin-unpin|" + i) }));
				continue;
			}
			PinProgressInfo pinProgressInfo = Progress(recipe, pinItem);
			string text;
			string color;
			if (pinProgressInfo.Ready)
			{
				text = recipe.Name + (recipe.IsWikelo ? "  - ready to trade" : "  - ready to craft");
				color = "#7CFC9A";
			}
			else
			{
				text = recipe.Name + "  " + pinProgressInfo.DoneCount + "/" + pinProgressInfo.Total;
				color = "#FFFFFF";
			}
			list.Add(Row(text, "title", color, 0, "", new DrawerButton[1] { Btn("x", "pin-unpin|" + i) }));
			int targetQ = pinItem.TargetQ;
			string text2 = ((targetQ > 0) ? ("Quality target: " + targetQ) : "Quality target: off");
			list.Add(Row(text2, "sub", "", 1, "", new DrawerButton[2]
			{
				Btn("-", "pin-tq|" + i + "|-50"),
				Btn("+", "pin-tq|" + i + "|50")
			}));
			for (int j = 0; j < pinProgressInfo.Items.Count; j++)
			{
				PinProgressItem pinProgressItem = pinProgressInfo.Items[j];
				if (!(pinProgressItem.Done && hideDone))
				{
					string color2 = (pinProgressItem.Done ? "#6F7F84" : "#E4F3F5");
					list.Add(Row(ItemText(pinProgressItem), "check", color2, 1, "pin-have|" + i + "|" + j + "|fill", new DrawerButton[3]
					{
						Btn("-", "pin-have|" + i + "|" + j + "|down"),
						Btn("+", "pin-have|" + i + "|" + j + "|up"),
						Btn("Q", "pin-partq|" + i + "|" + j)
					}, "", pinProgressItem.Done));
				}
			}
			string item = NameFold.Fold(recipe.Name);
			bool flag = qualityOpen?.Contains(item) ?? false;
			list.Add(Row(flag ? "- Quality effects" : "+ Quality effects", "link", "", 1, "pin-qfx|" + i));
			if (flag && qualityLines != null)
			{
				foreach (Tuple<string, string> item2 in qualityLines(recipe))
				{
					string kind = "sub";
					int indent = 2;
					if (item2.Item2 == "slot")
					{
						kind = "item";
					}
					else if (item2.Item2 == "mod")
					{
						indent = 3;
					}
					list.Add(Row(item2.Item1, kind, "", indent));
				}
			}
			list.Add(Row("", "space"));
		}
		return list;
	}

	public static bool Filter(string text, string filter)
	{
		string text2 = NameFold.Fold(filter);
		if (text2 == "")
		{
			return true;
		}
		string text3 = NameFold.Fold(text);
		string[] array = text2.Split(' ');
		foreach (string text4 in array)
		{
			if (text4 != "" && text3.IndexOf(text4, StringComparison.Ordinal) < 0)
			{
				return false;
			}
		}
		return true;
	}

	private static List<string> WishMissions(Recipe r, int max)
	{
		List<string> list = new List<string>();
		if (r == null)
		{
			return list;
		}
		List<string> list2 = r.Missions.Where((string m) => !string.IsNullOrWhiteSpace(m)).ToList();
		int num = Math.Min(max, list2.Count);
		for (int i = 0; i < num; i++)
		{
			list.Add(list2[i]);
		}
		int num2 = list2.Count - num + r.MoreMissions;
		if (num2 > 0)
		{
			if (list.Count > 0)
			{
				list[list.Count - 1] = list[list.Count - 1] + " +" + num2 + " more";
			}
			else
			{
				list.Add("+" + num2 + " more");
			}
		}
		return list;
	}

	public static List<DrawerRow> WishRows(BlueprintData data, RecipeIndex index, string filter, bool showMissions, bool showNotes, int maxFound = 30)
	{
		List<DrawerRow> list = new List<DrawerRow>();
		List<WishItem> wishlist = data.Wishlist;
		if (wishlist.Count == 0)
		{
			list.Add(Row("WISHLIST", "section"));
			list.Add(Row("Your wishlist is empty. Add blueprints on Blueprints > Wishlist in SC Tools.", "note"));
			return list;
		}
		List<Tuple<int, WishItem>> list2 = new List<Tuple<int, WishItem>>();
		List<Tuple<int, WishItem>> list3 = new List<Tuple<int, WishItem>>();
		for (int i = 0; i < wishlist.Count; i++)
		{
			WishItem wishItem = wishlist[i];
			if (Filter(wishItem.Name + " " + wishItem.Note, filter))
			{
				if (wishItem.Found)
				{
					list3.Add(Tuple.Create(i, wishItem));
				}
				else
				{
					list2.Add(Tuple.Create(i, wishItem));
				}
			}
		}
		list.Add(Row("WANTED (" + list2.Count + ")", "section"));
		if (list2.Count == 0 && list3.Count == 0)
		{
			list.Add(Row("Nothing matches \"" + filter + "\".", "note"));
			return list;
		}
		if (list2.Count == 0)
		{
			list.Add(Row("Nothing still wanted.", "note"));
		}
		foreach (Tuple<int, WishItem> item in list2)
		{
			Recipe recipe = index?.Find(item.Item2.Name);
			List<DrawerButton> list4 = new List<DrawerButton> { Btn("Found", "wish-found|" + item.Item1) };
			if (recipe != null)
			{
				list4.Add(Btn("Pin", "wish-pin|" + item.Item1));
			}
			list.Add(Row(item.Item2.Name, "title", "", 0, "", list4));
			if (showNotes && !string.IsNullOrEmpty(item.Item2.Note))
			{
				list.Add(Row(item.Item2.Note, "sub", "", 1));
			}
			if (!showMissions || recipe == null)
			{
				continue;
			}
			foreach (string item2 in WishMissions(recipe, 2))
			{
				list.Add(Row("> " + item2, "sub", "", 1));
			}
		}
		if (list3.Count > 0)
		{
			list.Add(Row("FOUND (" + list3.Count + ")", "section"));
			int num = 0;
			foreach (Tuple<int, WishItem> item3 in list3)
			{
				if (num >= maxFound)
				{
					break;
				}
				list.Add(Row(item3.Item2.Name, "item", "#6F7F84", 0, "", new DrawerButton[1] { Btn("Undo", "wish-found|" + item3.Item1) }));
				num++;
			}
			if (list3.Count > num)
			{
				list.Add(Row("+" + (list3.Count - num) + " more (search to find them)", "note"));
			}
		}
		return list;
	}

	public static string WikeloTitle(string name)
	{
		return Regex.Replace(name ?? "", "\\s*\\(Wikelo\\)\\s*$", "");
	}

	public static PinItem FindWikeloPin(BlueprintData d, string name)
	{
		string i = NameFold.Fold(name);
		return d.WikeloPins.FirstOrDefault((PinItem p) => NameFold.Fold(p.Recipe) == i);
	}

	public static List<string> SourceLines(WikeloSourceDb src, string itemName)
	{
		if (src == null)
		{
			return new List<string>();
		}
		return (from s in src.LinesFor(itemName)
			select s.Trim() into s
			where s != ""
			select s).ToList();
	}

	public static List<DrawerRow> WikeloRows(BlueprintData data, RecipeIndex index, WikeloSourceDb src, string filter, HashSet<string> expanded, bool hideDone, int max = 80)
	{
		List<DrawerRow> list = new List<DrawerRow>();
		List<PinItem> wikeloPins = data.WikeloPins;
		list.Add(Row("PINNED TRADES (" + wikeloPins.Count + "/" + 3 + ")", "section"));
		if (wikeloPins.Count == 0)
		{
			list.Add(Row("No trades pinned. Pin up to 3 from the list below.", "note"));
		}
		for (int i = 0; i < wikeloPins.Count; i++)
		{
			PinItem pinItem = wikeloPins[i];
			string text = WikeloTitle(pinItem.Recipe);
			Recipe recipe = index?.Find(pinItem.Recipe);
			if (recipe == null)
			{
				list.Add(Row(text + " - trade not found", "title", "#FF9F6B", 0, "", new DrawerButton[1] { Btn("x", "wk-unpin|" + i) }));
				continue;
			}
			PinProgressInfo pinProgressInfo = Progress(recipe, pinItem);
			if (pinProgressInfo.Ready)
			{
				list.Add(Row(text + "  - ready to trade", "title", "#7CFC9A", 0, "", new DrawerButton[1] { Btn("x", "wk-unpin|" + i) }));
			}
			else
			{
				list.Add(Row(text + "  " + pinProgressInfo.DoneCount + "/" + pinProgressInfo.Total, "title", "", 0, "", new DrawerButton[1] { Btn("x", "wk-unpin|" + i) }));
			}
			for (int j = 0; j < pinProgressInfo.Items.Count; j++)
			{
				PinProgressItem pinProgressItem = pinProgressInfo.Items[j];
				if (pinProgressItem.Done && hideDone)
				{
					continue;
				}
				string color = (pinProgressItem.Done ? "#6F7F84" : "#E4F3F5");
				list.Add(Row(ItemText(pinProgressItem), "check", color, 1, "wk-have|" + i + "|" + j + "|fill", new DrawerButton[2]
				{
					Btn("-", "wk-have|" + i + "|" + j + "|down"),
					Btn("+", "wk-have|" + i + "|" + j + "|up")
				}, "", pinProgressItem.Done));
				if (!pinProgressItem.Done)
				{
					List<string> list2 = SourceLines(src, pinProgressItem.Name);
					if (list2.Count > 0)
					{
						list.Add(Row(list2[0], "sub", "", 3));
					}
				}
			}
			list.Add(Row("", "space"));
		}
		string text2 = "ALL TRADES";
		if (!string.IsNullOrEmpty(filter))
		{
			text2 = text2 + " matching \"" + filter + "\"";
		}
		list.Add(Row(text2, "section"));
		List<Recipe> obj = ((index != null) ? index.Search(filter ?? "", wikeloOnly: true).Take(max).ToList() : new List<Recipe>());
		if (obj.Count == 0)
		{
			list.Add(Row("No trade matches.", "note"));
		}
		foreach (Recipe item in obj)
		{
			string name = item.Name;
			bool flag = expanded?.Contains(NameFold.Fold(name)) ?? false;
			bool flag2 = FindWikeloPin(data, name) != null;
			list.Add(Row((flag ? "- " : "+ ") + WikeloTitle(name), "item", flag2 ? "accent" : "", 0, "wk-open|" + name, new DrawerButton[1] { Btn(flag2 ? "Unpin" : "Pin", "wk-pin|" + name) }));
			if (!flag)
			{
				continue;
			}
			foreach (RecipeNeed item2 in Blueprints.Needs(item))
			{
				list.Add(Row(Blueprints.FormatAmount(item2.Need, item2.Unit) + "  " + item2.Name, "item", "", 1));
				List<string> list3 = SourceLines(src, item2.Name);
				if (list3.Count > 0)
				{
					list.Add(Row(list3[0], "sub", "", 2));
				}
			}
		}
		return list;
	}

	public static RefineryJobsRead ReadRefineryJobs(string path)
	{
		RefineryJobsRead refineryJobsRead = new RefineryJobsRead();
		refineryJobsRead.Exists = File.Exists(path);
		if (!refineryJobsRead.Exists)
		{
			return refineryJobsRead;
		}
		try
		{
			using JsonDocument jsonDocument = J.ParseFile(path);
			foreach (JsonElement item in J.Arr(jsonDocument.RootElement, "jobs"))
			{
				if (!J.IsObj(item) || !J.Has(item, "finishUnix"))
				{
					continue;
				}
				JsonElement jsonElement = J.Get(item, "finishUnix");
				if (jsonElement.ValueKind == JsonValueKind.Number)
				{
					string text = J.Str(item, "station");
					string text2 = J.Str(item, "short");
					if (text2 == "")
					{
						text2 = text;
					}
					refineryJobsRead.Jobs.Add(new RefineryJob
					{
						Id = J.Str(item, "id"),
						Name = J.Str(item, "name").Trim(),
						Station = text,
						Short = text2,
						FinishUnix = (long)jsonElement.GetDouble()
					});
				}
			}
			refineryJobsRead.Jobs = refineryJobsRead.Jobs.OrderBy((RefineryJob j) => j.FinishUnix).ToList();
		}
		catch (Exception ex)
		{
			refineryJobsRead.Ok = false;
			refineryJobsRead.Error = ex.Message;
		}
		return refineryJobsRead;
	}

	public static string Countdown(long seconds)
	{
		if (seconds <= 0)
		{
			return "READY";
		}
		long num = seconds / 3600;
		long num2 = seconds % 3600 / 60;
		long num3 = seconds % 60;
		if (num > 0)
		{
			return num + "h " + num2.ToString("00") + "m";
		}
		if (num2 > 0)
		{
			return num2 + "m " + num3.ToString("00") + "s";
		}
		return num3 + "s";
	}

	public static List<DrawerRow> RefineryRows(RefineryJobsRead read, long nowUnix, bool timerRunning, string saveKey = "Ctrl+Shift+R", string managerKey = "Ctrl+Shift+E")
	{
		List<DrawerRow> list = new List<DrawerRow>();
		List<RefineryJob> list2 = read?.Jobs ?? new List<RefineryJob>();
		list.Add(Row("REFINERY JOBS (" + list2.Count + ")", "section"));
		if (read != null && !read.Ok)
		{
			list.Add(Row("Could not read refinery-jobs.json: " + read.Error, "note", "#FFC857"));
		}
		if (list2.Count == 0)
		{
			list.Add(Row("No refinery jobs. Save one in game with the Refinery Timer hotkey (" + saveKey + ").", "note"));
		}
		foreach (RefineryJob item in list2)
		{
			long num = item.FinishUnix - nowUnix;
			string text = item.Short;
			if (item.Name != "")
			{
				text = item.Name + " (" + item.Short + ")";
			}
			list.Add(Row(text, "item", (num <= 0) ? "#7CFC9A" : "#E4F3F5", 0, "", null, Countdown(num)));
			if (item.Station != "" && item.Station != item.Short)
			{
				list.Add(Row(item.Station, "sub", "", 1));
			}
		}
		list.Add(Row("", "space"));
		list.Add(Row("Manage refinery timers anytime (add, edit, or clear):", "note", "", 0, "", new DrawerButton[1] { Btn("Manage jobs", "ref-manage") }));
		if (!timerRunning)
		{
			list.Add(Row("The Refinery Timer is not running: times still count down here, but new jobs are not saved and nothing rings.", "note", "#FFC857", 0, "", new DrawerButton[1] { Btn("Start", "ref-start") }));
		}
		list.Add(Row("Save jobs in game with " + saveKey + " or open the job manager (" + managerKey + ").", "note"));
		return list;
	}

	public static string ShortStationName(string station)
	{
		string text = (station ?? "").Trim();
		if (text == "")
		{
			return "UNKNOWN";
		}
		Match match = Regex.Match(text, "\\b(ARC|CRU|HUR|MIC)-L\\d\\b", RegexOptions.IgnoreCase);
		if (match.Success)
		{
			return match.Value.ToUpperInvariant();
		}
		if (text.EndsWith(" Station", StringComparison.OrdinalIgnoreCase))
		{
			return text.Substring(0, text.Length - 8).Trim();
		}
		return text;
	}

	public static void SaveRefineryJobs(string path, IEnumerable<RefineryJob> jobs, IEnumerable<RefineryJob> lastRemoved = null)
	{
		List<RefineryJob> source = (from j in jobs ?? Enumerable.Empty<RefineryJob>()
			where j != null
			orderby j.FinishUnix
			select j).ToList();
		List<RefineryJob> source2 = (lastRemoved ?? Enumerable.Empty<RefineryJob>()).Where((RefineryJob j) => j != null).ToList();
		long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		Func<RefineryJob, Dictionary<string, object>> selector = delegate(RefineryJob j)
		{
			string text = (j.Station ?? "").Trim();
			string text2 = (string.IsNullOrWhiteSpace(j.Short) ? ShortStationName(text) : j.Short.Trim());
			string value2 = Regex.Replace(text2.ToLowerInvariant(), "[^a-z0-9]", "");
			string value3 = (string.IsNullOrWhiteSpace(j.Id) ? Guid.NewGuid().ToString("N") : j.Id.Trim());
			return new Dictionary<string, object>
			{
				["id"] = value3,
				["station"] = text,
				["short"] = text2,
				["key"] = value2,
				["finishUnix"] = j.FinishUnix,
				["addedUnix"] = now,
				["notified"] = j.FinishUnix <= now,
				["name"] = (j.Name ?? "").Trim(),
				["finishUtc"] = DateTimeOffset.FromUnixTimeSeconds(j.FinishUnix).UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC"
			};
		};
		Dictionary<string, object> value = new Dictionary<string, object>
		{
			["version"] = 1,
			["note"] = "Saved by SC Tools / sc-refinery-timer. finishUnix = finish time in UTC seconds since 1970.",
			["jobs"] = source.Select(selector).ToList(),
			["lastRemoved"] = source2.Select(selector).ToList()
		};
		SettingsStore.WriteTextSafe(path, JsonSerializer.Serialize(value, new JsonSerializerOptions
		{
			WriteIndented = true
		}) + Environment.NewLine);
	}

	public static string FontLabel(string choice)
	{
		Tuple<string, string>[] fontChoices = FontChoices;
		foreach (Tuple<string, string> tuple in fontChoices)
		{
			if (string.Equals(tuple.Item1, choice, StringComparison.OrdinalIgnoreCase))
			{
				return tuple.Item2;
			}
		}
		return choice;
	}

	public static List<DrawerRow> SettingsRows(DrawerSettings ds)
	{
		List<DrawerRow> list = new List<DrawerRow>();
		list.Add(Row("PAGES", "section"));
		list.Add(Row("Pinned: hide finished ingredients", "check", "", 0, "set-flag|pinnedHideDone", null, "", ds.PinHideDone));
		list.Add(Row("Wishlist: show missions", "check", "", 0, "set-flag|wishShowMissions", null, "", ds.WishMissions));
		list.Add(Row("Wishlist: show notes", "check", "", 0, "set-flag|wishShowNotes", null, "", ds.WishNotes));
		list.Add(Row("Wikelo: hide finished items", "check", "", 0, "set-flag|wikeloHideDone", null, "", ds.WikeloHideDone));
		list.Add(Row("DRAWER", "section"));
		list.Add(Row("Screen edge: " + ((ds.Edge == "right") ? "Right" : "Left"), "item", "", 0, "", new DrawerButton[2]
		{
			Btn("Left", "set-edge|left"),
			Btn("Right", "set-edge|right")
		}));
		list.Add(Row("Vertical offset: " + ds.OffsetY + " px", "item", "", 0, "", new DrawerButton[4]
		{
			Btn("-50", "set-offsety|-50"),
			Btn("-10", "set-offsety|-10"),
			Btn("+10", "set-offsety|10"),
			Btn("+50", "set-offsety|50")
		}));
		list.Add(Row("Opacity: " + (int)Math.Round(ds.Opacity * 100.0, MidpointRounding.AwayFromZero) + "%", "item", "", 0, "", new DrawerButton[2]
		{
			Btn("-", "set-opacity|-5"),
			Btn("+", "set-opacity|5")
		}));
		list.Add(Row("Text size: " + ds.FontSize, "item", "", 0, "", new DrawerButton[2]
		{
			Btn("-", "set-size|-1"),
			Btn("+", "set-size|1")
		}));
		list.Add(Row("Font: " + FontLabel(ds.FontChoice), "item", "", 0, "", new DrawerButton[2]
		{
			Btn("<", "set-font|-1"),
			Btn(">", "set-font|1")
		}));
		list.Add(Row("Only show the tabs while Star Citizen runs", "check", "", 0, "set-showwhen", null, "", ds.ShowWhen == "game"));
		list.Add(Row("Hide the drawer from screenshots", "check", "", 0, "set-capture", null, "", ds.HideFromCapture));
		list.Add(Row("HOTKEYS", "section"));
		list.Add(Row("Open / close: " + ds.ToggleKey));
		list.Add(Row("Next page: " + ds.NextKey));
		list.Add(Row("Hauling manager: " + ds.HaulKey));
		list.Add(Row("Hold to click the drawer in game: " + ds.InteractKey));
		list.Add(Row("Clickable on / off: " + ds.ClickKey));
		list.Add(Row("In game the drawer is click-through, so the mouse stays yours. Hold the interaction key (or open a menu, so the cursor shows) to click it.", "note"));
		list.Add(Row("Change the hotkeys, monitor, size and colours on the Settings tab in SC Tools (Drawer section).", "note"));
		list.Add(Row("SC Tools v3.0.3", "section"));
		list.Add(Row("Turn the drawer off", "link", "#FFC857", 0, "set-off"));
		return list;
	}

	public static Tuple<string, object> SettingChange(DrawerSettings ds, string action)
	{
		string[] array = (action ?? "").Split('|');
		string text = ((array.Length > 1) ? array[1] : "");
		switch (array[0])
		{
		case "set-edge":
			return Tuple.Create("edge", (object)((text == "right") ? "right" : "left"));
		case "set-offsety":
		{
			int val3 = ds.OffsetY + (int)ParseD(text);
			return Tuple.Create("offsetY", (object)Math.Max(0, Math.Min(4000, val3)));
		}
		case "set-opacity":
		{
			double val2 = Math.Round(ds.Opacity + ParseD(text) / 100.0, 2);
			return Tuple.Create("opacity", (object)Math.Max(0.3, Math.Min(1.0, val2)));
		}
		case "set-size":
		{
			int val = ds.FontSize + (int)ParseD(text);
			return Tuple.Create("fontSize", (object)Math.Max(10, Math.Min(36, val)));
		}
		case "set-font":
		{
			int num = 0;
			for (int i = 0; i < FontChoices.Length; i++)
			{
				if (string.Equals(FontChoices[i].Item1, ds.FontChoice, StringComparison.OrdinalIgnoreCase))
				{
					num = i;
				}
			}
			int num2 = FontChoices.Length;
			num = ((num + (int)ParseD(text)) % num2 + num2) % num2;
			return Tuple.Create("fontChoice", (object)FontChoices[num].Item1);
		}
		case "set-showwhen":
			return Tuple.Create("showWhen", (object)((ds.ShowWhen == "game") ? "always" : "game"));
		case "set-capture":
			return Tuple.Create("hideFromScreenshots", (object)(!ds.HideFromCapture));
		case "set-off":
			return Tuple.Create("enabled", (object)false);
		case "set-flag":
			return text switch
			{
				"pinnedHideDone" => Tuple.Create("pages.pinnedHideDone", (object)(!ds.PinHideDone)), 
				"wishShowMissions" => Tuple.Create("pages.wishShowMissions", (object)(!ds.WishMissions)), 
				"wishShowNotes" => Tuple.Create("pages.wishShowNotes", (object)(!ds.WishNotes)), 
				"wikeloHideDone" => Tuple.Create("pages.wikeloHideDone", (object)(!ds.WikeloHideDone)), 
				_ => null, 
			};
		default:
			return null;
		}
	}

	private static double ParseD(string s)
	{
		double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var result);
		return result;
	}

	public static List<Scannable> ReadScannables(string root)
	{
		List<Scannable> list = new List<Scannable>();
		string path = Path.Combine(root, "tools", "mining-overlay", "signatures.json");
		if (!File.Exists(path))
		{
			return list;
		}
		try
		{
			using JsonDocument jsonDocument = J.ParseFile(path);
			JsonElement e2 = J.Get(jsonDocument.RootElement, "categories");
			if (!J.IsObj(e2))
			{
				return list;
			}
			List<string> list2 = J.List(jsonDocument.RootElement, "categoryOrder").Select(J.Text).ToList();
			if (list2.Count == 0)
			{
				list2 = (from kv in e2.EnumerateObject()
					select kv.Name).ToList();
			}
			if (J.Has(e2, "ship"))
			{
				foreach (JsonElement item in J.List(J.Get(e2, "ship"), "entries").OrderBy<JsonElement, string>((JsonElement e) => J.Str(e, "name"), StringComparer.OrdinalIgnoreCase))
				{
					long num = (long)J.Num(item, "base");
					list.Add(new Scannable
					{
						Key = J.Str(item, "name"),
						Name = J.Str(item, "name"),
						Group = "ship",
						Base = num,
						Rarity = J.Str(item, "rarity"),
						Note = Count(num) + " RS per rock, " + J.Str(item, "rarity")
					});
				}
			}
			foreach (string item2 in list2)
			{
				if (item2 == "ship" || !J.Has(e2, item2))
				{
					continue;
				}
				List<JsonElement> list3 = J.List(J.Get(e2, item2), "entries");
				if (list3.Count != 0)
				{
					List<long> list4 = (from x in list3.Select((JsonElement e) => (long)J.Num(e, "base")).Distinct()
						orderby x
						select x).ToList();
					string note = "";
					switch (item2)
					{
					case "salvage":
						note = Count(list4[0]) + " RS per panel";
						break;
					case "roc":
						note = "ROC / ground vehicle gems, " + Count(list4[0]) + " RS each";
						break;
					case "fps":
						note = "Hand-mining gems, " + Count(list4[0]) + " RS each";
						break;
					case "wreck":
						note = list3.Count + " wreck signatures (uncertain)";
						break;
					}
					string name = item2 switch
					{
						"wreck" => "Derelict wreck", 
						"fps" => "FPS mineable", 
						"roc" => "ROC mineable", 
						"salvage" => "Salvage", 
						_ => item2, 
					};
					list.Add(new Scannable
					{
						Key = item2,
						Name = name,
						Group = "other",
						Base = list4[0],
						Note = note
					});
				}
			}
		}
		catch
		{
		}
		return list;
	}

	private static string Count(long v)
	{
		return v.ToString("N0", CultureInfo.InvariantCulture);
	}

	public static List<string> ReadTags(string path)
	{
		List<string> list = new List<string>();
		if (!File.Exists(path))
		{
			return list;
		}
		try
		{
			using JsonDocument jsonDocument = J.ParseFile(path);
			foreach (JsonElement item in J.Arr(jsonDocument.RootElement, "tags"))
			{
				string text = J.Text(item).Trim();
				if (text != "" && !list.Contains<string>(text, StringComparer.OrdinalIgnoreCase))
				{
					list.Add(text);
				}
			}
		}
		catch
		{
		}
		return list;
	}

	public static void WriteTags(string path, IEnumerable<string> tags)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		List<string> list = new List<string>();
		foreach (string tag in tags)
		{
			string text = (tag ?? "").Trim();
			if (text != "" && hashSet.Add(text))
			{
				list.Add(text);
			}
		}
		string text2 = string.Join(", ", list.Select((string s) => JsonSerializer.Serialize(s)));
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		SettingsStore.WriteTextSafe(path, "{" + Environment.NewLine + "  \"tags\": [" + text2 + "]" + Environment.NewLine + "}" + Environment.NewLine);
	}

	public static List<string> SwitchTag(IEnumerable<string> tags, string key)
	{
		List<string> list = new List<string>();
		bool flag = false;
		foreach (string tag in tags)
		{
			if (!string.IsNullOrEmpty(tag))
			{
				if (string.Equals(tag, key, StringComparison.OrdinalIgnoreCase))
				{
					flag = true;
				}
				else
				{
					list.Add(tag);
				}
			}
		}
		if (!flag && !string.IsNullOrEmpty(key))
		{
			list.Add(key);
		}
		return list;
	}

	public static bool Tagged(IEnumerable<string> tags, string key)
	{
		if (!string.IsNullOrEmpty(key))
		{
			return tags.Any((string t) => string.Equals(t, key, StringComparison.OrdinalIgnoreCase));
		}
		return false;
	}

	public static MiningAlerts ReadAlerts(string root)
	{
		JsonObject defs = ReadObject(Path.Combine(root, "tools", "mining-overlay", "config.default.json")) ?? new JsonObject();
		JsonObject user = ReadObject(SettingsStore.SettingsFile(root, "mining-overlay.config.json")) ?? new JsonObject();
		MiningAlerts miningAlerts = new MiningAlerts();
		miningAlerts.Glow = B(Pick(user, defs, "alerts.glow")).GetValueOrDefault(true);
		miningAlerts.Flash = B(Pick(user, defs, "alerts.flash")).GetValueOrDefault(true);
		miningAlerts.Color = B(Pick(user, defs, "alerts.color")).GetValueOrDefault(true);
		miningAlerts.Bigger = B(Pick(user, defs, "alerts.bigger")).GetValueOrDefault();
		miningAlerts.Sound = B(Pick(user, defs, "alerts.sound")).GetValueOrDefault(true);
		string text = S(Pick(user, defs, "alerts.textColor"));
		if (Hex.IsMatch(text))
		{
			miningAlerts.TextColor = text.ToUpperInvariant();
		}
		miningAlerts.BiggerScale = Math.Round(Num(Pick(user, defs, "alerts.biggerScale"), 1.4, 1.1, 2.5), 2);
		miningAlerts.Volume = Math.Round(Num(Pick(user, defs, "alerts.volume"), 0.7, 0.0, 1.0), 2);
		JsonNode jsonNode = Pick(user, defs, "alerts.soundFile");
		if (jsonNode != null)
		{
			miningAlerts.SoundFile = S(jsonNode).Trim();
		}
		return miningAlerts;
	}

	public static string MiningLabelStyle(string root)
	{
		JsonObject defs = ReadObject(Path.Combine(root, "tools", "mining-overlay", "config.default.json")) ?? new JsonObject();
		string text = S(Pick(ReadObject(SettingsStore.SettingsFile(root, "mining-overlay.config.json")) ?? new JsonObject(), defs, "labelStyle")).Trim().ToLowerInvariant();
		if (!(text == ""))
		{
			return text;
		}
		return "stacked";
	}

	public static List<Tuple<string, string>> SoundChoices(string settingsDir)
	{
		List<Tuple<string, string>> list = new List<Tuple<string, string>>
		{
			Tuple.Create("sounds\\chime.wav", "Chime"),
			Tuple.Create("sounds\\comm-beep.wav", "Comm beep"),
			Tuple.Create("sounds\\klaxon.wav", "Klaxon"),
			Tuple.Create("sounds\\reactor-alarm.wav", "Reactor alarm"),
			Tuple.Create("sounds\\quantum-ready.wav", "Quantum ready")
		};
		try
		{
			string path = Path.Combine(settingsDir, "my-sounds");
			if (Directory.Exists(path))
			{
				foreach (string item in Directory.GetFiles(path, "*.wav").OrderBy<string, string>(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
				{
					list.Add(Tuple.Create("my-sounds\\" + Path.GetFileName(item), Path.GetFileNameWithoutExtension(item) + " (yours)"));
				}
			}
		}
		catch
		{
		}
		list.Add(Tuple.Create("", "Windows sound"));
		list.Add(Tuple.Create("none", "No sound"));
		return list;
	}

	private static int SoundIndex(string value, List<Tuple<string, string>> choices)
	{
		string text = (value ?? "").Trim().Replace('/', '\\');
		if (string.Equals(text, "off", StringComparison.OrdinalIgnoreCase))
		{
			text = "none";
		}
		for (int i = 0; i < choices.Count; i++)
		{
			if (string.Equals(choices[i].Item1.Replace('/', '\\'), text, StringComparison.OrdinalIgnoreCase))
			{
				return i;
			}
		}
		return -1;
	}

	public static string SoundLabel(string value, List<Tuple<string, string>> choices)
	{
		int num = SoundIndex(value, choices);
		if (num >= 0)
		{
			return choices[num].Item2;
		}
		return Path.GetFileNameWithoutExtension((value ?? "").Replace('\\', '/'));
	}

	public static string ColorLabel(string hex)
	{
		Tuple<string, string>[] alertColors = AlertColors;
		foreach (Tuple<string, string> tuple in alertColors)
		{
			if (string.Equals(tuple.Item1, hex, StringComparison.OrdinalIgnoreCase))
			{
				return tuple.Item2;
			}
		}
		return (hex ?? "").ToUpperInvariant();
	}

	public static Tuple<string, object> MineralAlertChange(MiningAlerts al, string action, List<Tuple<string, string>> sounds)
	{
		string[] array = (action ?? "").Split('|');
		string text = ((array.Length > 1) ? array[1] : "");
		switch (array[0])
		{
		case "min-alert":
			return text switch
			{
				"glow" => Tuple.Create("alerts.glow", (object)(!al.Glow)), 
				"flash" => Tuple.Create("alerts.flash", (object)(!al.Flash)), 
				"color" => Tuple.Create("alerts.color", (object)(!al.Color)), 
				"bigger" => Tuple.Create("alerts.bigger", (object)(!al.Bigger)), 
				"sound" => Tuple.Create("alerts.sound", (object)(!al.Sound)), 
				_ => null, 
			};
		case "min-color":
		{
			int num2 = -1;
			for (int i = 0; i < AlertColors.Length; i++)
			{
				if (string.Equals(AlertColors[i].Item1, al.TextColor, StringComparison.OrdinalIgnoreCase))
				{
					num2 = i;
				}
			}
			int num3 = (int)ParseD(text);
			int num4 = AlertColors.Length;
			num2 = ((num2 >= 0) ? (((num2 + num3) % num4 + num4) % num4) : ((num3 < 0) ? (num4 - 1) : 0));
			return Tuple.Create("alerts.textColor", (object)AlertColors[num2].Item1);
		}
		case "min-bigger":
			return Tuple.Create("alerts.biggerScale", (object)Math.Round(Math.Max(1.1, Math.Min(2.5, al.BiggerScale + ParseD(text) / 100.0)), 2));
		case "min-vol":
			return Tuple.Create("alerts.volume", (object)Math.Round(Math.Max(0.0, Math.Min(1.0, al.Volume + ParseD(text) / 100.0)), 2));
		case "min-sound":
		{
			if (sounds == null || sounds.Count == 0)
			{
				return null;
			}
			int num = SoundIndex(al.SoundFile, sounds);
			int count = sounds.Count;
			num = ((num >= 0) ? (((num + (int)ParseD(text)) % count + count) % count) : 0);
			return Tuple.Create("alerts.soundFile", (object)sounds[num].Item1);
		}
		default:
			return null;
		}
	}

	public static List<DrawerRow> MineralRows(List<Scannable> scan, List<string> tags, MiningAlerts al, string filter, bool overlayRunning, List<Tuple<string, string>> sounds, string labelStyle)
	{
		List<DrawerRow> list = new List<DrawerRow>();
		tags = tags.Where((string t) => !string.IsNullOrEmpty(t)).ToList();
		list.Add(Row("ALERTS FOR TAGGED", "section"));
		list.Add(Row("Glow", "check", "", 0, "min-alert|glow", new DrawerButton[1] { Btn("Test", "min-test|glow") }, "", al.Glow));
		list.Add(Row("Flash", "check", "", 0, "min-alert|flash", new DrawerButton[1] { Btn("Test", "min-test|flash") }, "", al.Flash));
		list.Add(Row("Text colour", "check", "", 0, "min-alert|color", new DrawerButton[3]
		{
			Btn("<", "min-color|-1"),
			Btn(">", "min-color|1"),
			Btn("Test", "min-test|color")
		}, ColorLabel(al.TextColor), al.Color));
		list.Add(Row("Bigger text", "check", "", 0, "min-alert|bigger", new DrawerButton[3]
		{
			Btn("-", "min-bigger|-10"),
			Btn("+", "min-bigger|10"),
			Btn("Test", "min-test|bigger")
		}, (int)Math.Round(al.BiggerScale * 100.0, MidpointRounding.AwayFromZero) + "%", al.Bigger));
		list.Add(Row("Sound", "check", "", 0, "min-alert|sound", new DrawerButton[3]
		{
			Btn("<", "min-sound|-1"),
			Btn(">", "min-sound|1"),
			Btn("Test", "min-test|sound")
		}, SoundLabel(al.SoundFile, sounds), al.Sound));
		list.Add(Row("Volume", "item", "", 1, "", new DrawerButton[2]
		{
			Btn("-", "min-vol|-10"),
			Btn("+", "min-vol|10")
		}, (int)Math.Round(al.Volume * 100.0, MidpointRounding.AwayFromZero) + "%"));
		list.Add(Row("Test every alert that is on", "link", "accent", 0, "min-test|all"));
		if (labelStyle == "panel")
		{
			list.Add(Row("Label style is Panel: only Text colour, Bigger text and Sound show there. Boxes (Settings tab, Mining Overlay) show them all.", "note", "#FFC857"));
		}
		if (overlayRunning)
		{
			list.Add(Row("Each alert goes off once when a tagged scannable shows up. Changes reach the running Mining Overlay by themselves.", "note"));
		}
		else
		{
			list.Add(Row("The Mining Overlay is not running. Your tags and alerts are used as soon as it runs.", "note", "#FFC857", 0, "", new DrawerButton[1] { Btn("Start", "min-start") }));
		}
		list.Add(Row("TAGGED (" + tags.Count + ")", "section"));
		if (tags.Count == 0)
		{
			list.Add(Row("Nothing tagged yet. Tick what you are looking for below.", "note"));
		}
		else
		{
			IEnumerable<string> values = tags.Select(delegate(string t)
			{
				Scannable scannable = scan.FirstOrDefault((Scannable x) => string.Equals(x.Key, t, StringComparison.OrdinalIgnoreCase));
				return (scannable == null) ? t : scannable.Name;
			});
			list.Add(Row(string.Join(", ", values), "item", "accent"));
			list.Add(Row("Clear all tags", "link", "#FFC857", 0, "min-clear"));
		}
		List<Scannable> list2 = scan.Where((Scannable s) => s.Group == "ship" && Filter(s.Name, filter)).ToList();
		List<Scannable> list3 = scan.Where((Scannable s) => s.Group != "ship" && Filter(s.Name + " " + s.Note, filter)).ToList();
		if (list2.Count > 0)
		{
			list.Add(Row("SHIP ORES", "section", "", 0, "", null, "RS each"));
			foreach (Scannable item in list2)
			{
				bool flag = Tagged(tags, item.Key);
				list.Add(Row(item.Name, "check", flag ? "accent" : "", 0, "min-tag|" + item.Key, null, Count(item.Base), flag));
			}
		}
		if (list3.Count > 0)
		{
			list.Add(Row("SALVAGE, ROC AND FPS", "section"));
			foreach (Scannable item2 in list3)
			{
				bool flag2 = Tagged(tags, item2.Key);
				list.Add(Row(item2.Name, "check", flag2 ? "accent" : "", 0, "min-tag|" + item2.Key, null, "", flag2));
				if (item2.Note != "")
				{
					list.Add(Row(item2.Note, "sub", "", 1));
				}
			}
		}
		if (list2.Count == 0 && list3.Count == 0)
		{
			if (scan.Count == 0)
			{
				list.Add(Row("The signature list (tools\\mining-overlay\\signatures.json) could not be read. Re-extract SC Tools.", "note", "#FF9F6B"));
			}
			else
			{
				list.Add(Row("Nothing matches \"" + filter + "\".", "note"));
			}
		}
		return list;
	}

	private static string Collapse(string s)
	{
		return Regex.Replace((s ?? "").Trim(), "\\s+", " ");
	}

	public static List<DrawerRow> HaulingRows(List<HaulLoad> loads, bool ok, string error, string managerKey, UexPriceDb prices)
	{
		List<DrawerRow> list = new List<DrawerRow>();
		if (!ok)
		{
			list.Add(Row("hauling.json could not be read: " + error, "note", "#FF9F6B"));
		}
		loads = loads ?? new List<HaulLoad>();
		list.Add(Row("LOADS", "section", "", 0, "", null, loads.Count((HaulLoad l) => l.Delivered) + "/" + loads.Count + " delivered"));
		if (loads.Count == 0)
		{
			list.Add(Row("No loads yet. Press Add / edit (or " + managerKey + ") to add what you are hauling and where it goes.", "note"));
		}
		List<Tuple<string, List<HaulLoad>>> list2 = new List<Tuple<string, List<HaulLoad>>>();
		Dictionary<string, List<HaulLoad>> dictionary = new Dictionary<string, List<HaulLoad>>();
		foreach (HaulLoad load in loads)
		{
			if (load != null)
			{
				string key = Collapse(load.Destination).ToLowerInvariant();
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = (dictionary[key] = new List<HaulLoad>());
					list2.Add(Tuple.Create(load.Destination, value));
				}
				value.Add(load);
			}
		}
		foreach (Tuple<string, List<HaulLoad>> item in list2)
		{
			int num = item.Item2.Where((HaulLoad l) => !l.Delivered).Sum((HaulLoad l) => l.Scu);
			bool flag = item.Item2.All((HaulLoad l) => l.Delivered);
			list.Add(Row(item.Item1, "title", flag ? "#7CFC9A" : "", 0, "", null, flag ? "done" : (num + " SCU left")));
			foreach (HaulLoad item2 in item.Item2)
			{
				string color = (item2.Delivered ? "#6F7F84" : "");
				list.Add(Row(item2.Scu + " SCU  " + item2.Commodity, "check", color, 1, "haul-done|" + item2.Id, null, "", item2.Delivered));
				string text = Hauling.EstimateText(Hauling.Estimate(prices, item2));
				if (text != "")
				{
					list.Add(Row(text, "note", color, 2));
				}
			}
		}
		if (loads.Count > 0)
		{
			Hauling.MoneyTotals moneyTotals = Hauling.Totals(prices, loads);
			string color2 = "";
			if (moneyTotals.ProfitCount > 0 && moneyTotals.Profit > 0.0)
			{
				color2 = "#7CFC9A";
			}
			else if (moneyTotals.ProfitCount > 0 && moneyTotals.Profit < 0.0)
			{
				color2 = "#FFC857";
			}
			string right = ((moneyTotals.ProfitCount > 0) ? (Fmt.Auec(moneyTotals.Profit, sign: true) + " aUEC") : "unknown");
			list.Add(Row("PROFIT", "section", color2, 0, "", null, right));
			list.Add(Row("Paid: " + Fmt.Auec(moneyTotals.Paid) + " aUEC  |  est. payout: " + Fmt.Auec(moneyTotals.Payout) + " aUEC"));
			if (moneyTotals.ProfitCount < loads.Count)
			{
				list.Add(Row("Profit counts the " + moneyTotals.ProfitCount + " of " + loads.Count + " loads with both a price paid and a sell price.", "note"));
			}
			list.Add(Row((prices == null || !prices.Ok) ? "No UEX price list (data\\uex-prices.json), so payouts are only shown for loads with your own sell price." : ("Prices from UEX, " + ((prices.Date != "") ? prices.Date : "unknown date") + " (crowdsourced by players; check the terminal in game)."), "note"));
		}
		list.Add(Row("", "space"));
		list.Add(Row("Loads", "item", "", 0, "", new DrawerButton[3]
		{
			Btn("Add / edit", "haul-manage"),
			Btn("Clear delivered", "haul-cleardone"),
			Btn("Clear all", "haul-clearall")
		}));
		list.Add(Row(managerKey + " opens the hauling manager from anywhere, also in game. Tick a load when it is delivered.", "note"));
		return list;
	}

	public static string[] SplitAction(string action)
	{
		action = action ?? "";
		string[] array = action.Split(new char[1] { '|' }, 2);
		string text = array[0];
		string text2 = ((array.Length > 1) ? array[1] : "");
		if (text == "wk-open" || text == "wk-pin")
		{
			return new string[2] { text, text2 };
		}
		return action.Split('|');
	}

	public static void EstimateMeasure(string text, double px, bool bold, double maxWidth, out double w, out double h)
	{
		double num = (double)(text ?? "").Length * px * (bold ? 0.66 : 0.6);
		double num2 = Math.Max(1.0, maxWidth);
		double num3 = Math.Max(1.0, Math.Ceiling(num / num2));
		w = Math.Min(num, num2);
		h = px * 1.3 * num3;
	}

	public static DrawerLayout Layout(List<DrawerRow> rows, int width, int fontSize, DrawerMeasure measure = null)
	{
		if (measure == null)
		{
			measure = EstimateMeasure;
		}
		DrawerLayout drawerLayout = new DrawerLayout
		{
			Width = width
		};
		int num = 0;
		int num2 = (int)Math.Round((double)fontSize * 0.9, MidpointRounding.AwayFromZero);
		double num3 = (double)fontSize * 0.8;
		int num4 = (int)Math.Ceiling(num3 * 1.3) + 6;
		foreach (DrawerRow row in rows)
		{
			if (row == null)
			{
				continue;
			}
			if (row.Kind == "space")
			{
				int num5 = (int)Math.Round((double)fontSize * 0.6, MidpointRounding.AwayFromZero);
				drawerLayout.Items.Add(new DrawerLayoutItem
				{
					Row = row,
					Y = num,
					H = num5
				});
				num += num5;
				continue;
			}
			int num6 = ((row.Kind == "section" && num > 0) ? ((int)Math.Round((double)fontSize * 0.6, MidpointRounding.AwayFromZero)) : 0);
			int num7 = num + num6;
			int num8 = row.Indent * num2;
			double num9 = (double)fontSize * row.Scale;
			List<DrawerLayoutButton> list = new List<DrawerLayoutButton>();
			int num10 = width;
			double height;
			for (int num11 = row.Buttons.Count - 1; num11 >= 0; num11--)
			{
				DrawerButton drawerButton = row.Buttons[num11];
				measure(drawerButton.Text, num3, bold: true, 1000.0, out var width2, out height);
				int num12 = Math.Max(num4, (int)Math.Ceiling(width2) + 14);
				num10 -= num12;
				list.Insert(0, new DrawerLayoutButton
				{
					X = num10,
					Y = num7 + 2,
					W = num12,
					H = num4,
					Text = drawerButton.Text,
					Action = drawerButton.Action
				});
				num10 -= 4;
			}
			int rightX = 0;
			int num13 = 0;
			if (row.Right != "")
			{
				measure(row.Right, num9, bold: true, 1000.0, out var width3, out height);
				num13 = (int)Math.Ceiling(width3) + 4;
				num10 -= num13;
				rightX = num10;
				num10 -= 8;
			}
			DrawerCheck drawerCheck = null;
			int num14 = Math.Max(10, (int)Math.Round(num9 * 0.95, MidpointRounding.AwayFromZero));
			if (row.Kind == "check")
			{
				drawerCheck = new DrawerCheck
				{
					X = num8,
					Y = num7 + 3,
					Size = num14
				};
				num8 += num14 + 8;
			}
			int num15 = Math.Max(20, num10 - num8 - 4);
			measure(row.Text, num9, row.Bold, num15, out height, out var height2);
			int num16 = (int)Math.Ceiling(height2);
			int num17 = num16;
			if (list.Count > 0 && num4 > num17)
			{
				num17 = num4;
			}
			if (drawerCheck != null && num14 + 2 > num17)
			{
				num17 = num14 + 2;
			}
			num17 += 4;
			drawerLayout.Items.Add(new DrawerLayoutItem
			{
				Row = row,
				Y = num7,
				H = num17,
				TextX = num8,
				TextW = num15,
				TextH = num16,
				Check = drawerCheck,
				Buttons = list,
				RightX = rightX,
				RightW = num13
			});
			num = num7 + num17;
		}
		drawerLayout.Height = num;
		return drawerLayout;
	}

	public static DrawerHit FindHit(DrawerLayout layout, double x, double y)
	{
		foreach (DrawerLayoutItem item in layout.Items)
		{
			if (y < (double)item.Y || y >= (double)(item.Y + item.H))
			{
				continue;
			}
			foreach (DrawerLayoutButton button in item.Buttons)
			{
				if (x >= (double)button.X && x < (double)(button.X + button.W) && y >= (double)button.Y && y < (double)(button.Y + button.H))
				{
					return new DrawerHit
					{
						Kind = "button",
						Action = button.Action
					};
				}
			}
			if (item.Row.Action != "")
			{
				int num = layout.Width;
				if (item.Buttons.Count > 0)
				{
					num = item.Buttons[0].X - 4;
				}
				if (x >= 0.0 && x < (double)num)
				{
					return new DrawerHit
					{
						Kind = "row",
						Action = item.Row.Action
					};
				}
			}
			return null;
		}
		return null;
	}

	public static int LimitScroll(double scroll, double content, double view)
	{
		double num = Math.Max(0.0, content - view);
		if (scroll < 0.0)
		{
			return 0;
		}
		if (scroll > num)
		{
			return (int)num;
		}
		return (int)scroll;
	}

	public static Tuple<int, int> Thumb(double content, double view, double scroll, double track)
	{
		if (content <= view || track <= 0.0)
		{
			return null;
		}
		int num = (int)Math.Min(track, Math.Max(24.0, Math.Round(track * view / content, MidpointRounding.AwayFromZero)));
		int num2 = LimitScroll(scroll, content, view);
		return Tuple.Create((int)Math.Round((track - (double)num) * (double)num2 / (content - view), MidpointRounding.AwayFromZero), num);
	}

	public static int WheelScroll(double scroll, int delta, int fontSize, double content, double view)
	{
		double num = (double)fontSize * 1.4;
		return LimitScroll(scroll - Math.Round((double)delta / 120.0 * num * 3.0, MidpointRounding.AwayFromZero), content, view);
	}

	public static bool Clickable(bool interactDown, bool cursorShowing, bool cursorOverDrawer, bool gameInFront, bool manualOn, bool wasClickable, bool typing)
	{
		if (typing || manualOn || interactDown)
		{
			return true;
		}
		if (!gameInFront)
		{
			return true;
		}
		if (cursorOverDrawer)
		{
			return wasClickable;
		}
		return cursorShowing;
	}
}
