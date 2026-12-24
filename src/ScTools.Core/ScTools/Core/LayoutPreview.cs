using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ScTools.Core;

public static class LayoutPreview
{
	public static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
	{
		["mining-overlay"] = "#7CFC9A",
		["refinery-timer"] = "#4DB8FF",
		["region"] = "#D0D0D0",
		["overlap"] = "#FF3B3B",
		["warn"] = "#FFC857"
	};

	private static JsonNode Pick(JsonObject user, JsonObject defs, string key)
	{
		return Get(user) ?? Get(defs);
		JsonNode Get(JsonObject o)
		{
			if (o == null)
			{
				return null;
			}
			JsonNode jsonNode = o;
			string[] array = key.Split('.');
			foreach (string propertyName in array)
			{
				if (!(jsonNode is JsonObject jsonObject) || !jsonObject.TryGetPropertyValue(propertyName, out JsonNode jsonNode2))
				{
					return null;
				}
				jsonNode = jsonNode2;
			}
			return jsonNode;
		}
	}

	private static string S(JsonNode n)
	{
		if (n is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string value))
		{
			return value;
		}
		return n?.ToJsonString();
	}

	private static int I(JsonNode n, int def)
	{
		try
		{
			if (n is JsonValue jsonValue)
			{
				if (jsonValue.TryGetValue<double>(out var value))
				{
					return (int)value;
				}
				if (jsonValue.TryGetValue<string>(out string value2) && double.TryParse(value2, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
				{
					return (int)value;
				}
			}
		}
		catch
		{
		}
		return def;
	}

	public static string ResolveFont(string family, IEnumerable<string> fallbacks, ICollection<string> installed)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (string item in installed ?? new string[0])
		{
			if (!string.IsNullOrEmpty(item) && !dictionary.ContainsKey(item.ToLowerInvariant()))
			{
				dictionary[item.ToLowerInvariant()] = item;
			}
		}
		foreach (string item2 in new string[1] { family }.Concat(fallbacks ?? new string[0]).Concat(new string[2] { "Verdana", "Arial" }))
		{
			if (!string.IsNullOrEmpty(item2) && dictionary.TryGetValue(item2.ToLowerInvariant(), out var value))
			{
				return value;
			}
		}
		return "Arial";
	}

	public static string EffectiveFontFamily(string root, string toolId, LauncherSettings app)
	{
		string text = ((toolId == "mining-overlay") ? "mining-overlay" : "refinery-timer");
		JsonObject defs = Drawer.ReadObject(Path.Combine(root, "tools", text, "config.default.json")) ?? new JsonObject();
		JsonObject user = Drawer.ReadObject(SettingsStore.SettingsFile(root, text + ".config.json")) ?? new JsonObject();
		string choice = (S(Pick(user, defs, "fontChoice")) ?? "").Trim().ToLowerInvariant();
		string text2 = ((app != null) ? (app.UiFont ?? "") : "");
		if (choice == "" || choice == "app" || !ToolsConfig.UiFonts.Any((UiFontDef f) => f.Id == choice))
		{
			choice = text2.Trim().ToLowerInvariant();
			if (!ToolsConfig.UiFonts.Any((UiFontDef f) => f.Id == choice))
			{
				choice = "standard";
			}
		}
		return ToolsConfig.GetFontDef(choice).Family;
	}

	public static PreviewToolSettings ToolSettings(string root, string toolId, ICollection<string> installedFonts, LauncherSettings app = null)
	{
		string text = ((toolId == "mining-overlay") ? "mining-overlay" : "refinery-timer");
		JsonObject defs = Drawer.ReadObject(Path.Combine(root, "tools", text, "config.default.json")) ?? new JsonObject();
		JsonObject user = Drawer.ReadObject(SettingsStore.SettingsFile(root, text + ".config.json")) ?? new JsonObject();
		bool flag = toolId == "mining-overlay";
		PreviewToolSettings previewToolSettings = new PreviewToolSettings
		{
			ToolId = toolId
		};
		previewToolSettings.OffsetX = I(Pick(user, defs, "offsetX"), flag ? 30 : 0);
		previewToolSettings.OffsetY = I(Pick(user, defs, "offsetY"), flag ? 200 : 12);
		previewToolSettings.FontSize = I(Pick(user, defs, "fontSize"), flag ? 28 : 24);
		previewToolSettings.Padding = I(Pick(user, defs, "padding"), flag ? 12 : 10);
		string text2 = S(Pick(user, defs, "anchor"));
		previewToolSettings.Anchor = ((!string.IsNullOrWhiteSpace(text2)) ? text2.Trim() : (flag ? "top-right" : "top-center"));
		JsonNode jsonNode = Pick(user, defs, "monitor");
		previewToolSettings.Monitor = ((jsonNode != null) ? S(jsonNode) : (flag ? "0" : "game"));
		int num = I(Pick(user, defs, flag ? "maxResultLines" : "maxLines"), 4);
		if (num < 1)
		{
			num = 1;
		}
		previewToolSettings.Lines = num;
		string text3 = S(Pick(user, defs, "hotkeys.manager"));
		if (!flag && !string.IsNullOrWhiteSpace(text3))
		{
			previewToolSettings.ManagerKey = text3.Trim();
		}
		string family = S(Pick(user, defs, "fontFamily")) ?? "OpenDyslexic";
		List<string> list = new List<string>();
		if (Pick(user, defs, "fontFallbacks") is JsonArray jsonArray)
		{
			foreach (JsonNode item in jsonArray)
			{
				list.Add(S(item));
			}
		}
		if (app != null)
		{
			family = EffectiveFontFamily(root, toolId, app);
			list.Clear();
		}
		previewToolSettings.FontName = ResolveFont(family, list, installedFonts);
		return previewToolSettings;
	}

	private static PreviewLine L(string t, double s, bool b, string c)
	{
		return new PreviewLine
		{
			Text = t,
			Scale = s,
			Bold = b,
			Color = c
		};
	}

	public static List<PreviewLine> SampleLines(PreviewToolSettings s)
	{
		List<PreviewLine> list = new List<PreviewLine>();
		string text = "·";
		if (s.ToolId == "refinery-timer")
		{
			string[] array = new string[8] { "MIC-L1", "CRU-L1", "HUR-L2", "ARC-L1", "MIC-L4", "CRU-L3", "HUR-L1", "ARC-L2" };
			for (int i = 0; i < s.Lines; i++)
			{
				string text2 = ((i < array.Length) ? array[i] : ("ST-L" + (i + 1)));
				if (i == 0)
				{
					list.Add(L(text2 + " " + text + " ready", 1.0, b: true, "#7CFC9A"));
					continue;
				}
				list.Add(L(text2 + " " + text + " " + (1 + i * 3) + "h 1" + i % 10 + "m left", 1.0, b: false, "#FFFFFF"));
			}
			list.Add(L("+2 more (" + s.ManagerKey + ")", 0.7, b: false, "#B0B8C0"));
			return list;
		}
		string[] array2 = new string[8] { "Prospector x1", "Hand mining x3 (?)", "Mole x1 (?)", "Cutter x2 (?)", "Golem x1 (?)", "ROC x2 (?)", "Vulture x1 (?)", "Reclaimer x1 (?)" };
		for (int j = 0; j < s.Lines; j++)
		{
			string text3 = ((j < array2.Length) ? array2[j] : ("Rock " + (j + 1) + " x1 (?)"));
			if (j == 0)
			{
				list.Add(L(text3, 1.0, b: true, "#7CFC9A"));
			}
			else
			{
				list.Add(L("or " + text3, 0.7, b: false, "#D0D0D0"));
			}
		}
		list.Add(L("+2 more possible", 0.7, b: false, "#D0D0D0"));
		list.Add(L("3,170 RS", 0.6, b: false, "#FFFFFF"));
		return list;
	}

	public static PreviewScreenInfo ResolveScreen(string monitor, List<DrawerRect> screens, DrawerRect game, DrawerRect primary, bool allowGame)
	{
		List<DrawerRect> list = screens ?? new List<DrawerRect>();
		if (allowGame && Regex.IsMatch(monitor ?? "", "^\\s*game\\s*$"))
		{
			return new PreviewScreenInfo
			{
				Rect = (game ?? primary),
				Index = -1,
				IsGame = true
			};
		}
		int result = 0;
		int.TryParse(monitor, out result);
		if (result < 0 || result >= list.Count)
		{
			if (primary != null)
			{
				return new PreviewScreenInfo
				{
					Rect = primary,
					Index = -1,
					IsGame = false
				};
			}
			result = 0;
		}
		return new PreviewScreenInfo
		{
			Rect = ((list.Count > 0) ? list[Math.Min(result, list.Count - 1)] : primary),
			Index = result,
			IsGame = false
		};
	}

	public static DrawerRect Anchored(DrawerRect screen, string anchor, int ox, int oy, int w, int h)
	{
		string text = (anchor ?? "").ToLowerInvariant();
		int x = (text.EndsWith("left") ? (screen.X + ox) : ((!text.EndsWith("right")) ? (screen.X + (int)Math.Truncate((double)(screen.Width - w) / 2.0) + ox) : (screen.Right - w - ox)));
		int y = (text.StartsWith("bottom") ? (screen.Bottom - h - oy) : ((!text.StartsWith("center")) ? (screen.Y + oy) : (screen.Y + (int)Math.Truncate((double)(screen.Height - h) / 2.0) + oy)));
		return new DrawerRect(x, y, w, h);
	}

	public static void Estimate(string text, double px, bool bold, string font, out double w, out double h)
	{
		w = (double)(text ?? "").Length * px * (bold ? 0.66 : 0.6);
		h = px * 1.3;
	}

	public static Tuple<int, int> BoxSize(List<PreviewLine> lines, double baseSize, int pad, PreviewMeasure measure, string font)
	{
		if (measure == null)
		{
			measure = Estimate;
		}
		double num = 0.0;
		double num2 = 0.0;
		foreach (PreviewLine line in lines)
		{
			double px = Math.Max(6.0, baseSize * line.Scale);
			measure(line.Text, px, line.Bold, font, out var width, out var height);
			if (width > num)
			{
				num = width;
			}
			num2 += height + 2.0;
		}
		return Tuple.Create((int)Math.Ceiling(num) + pad * 2 + (int)Math.Ceiling(baseSize * 0.35), (int)Math.Ceiling(num2) + pad * 2 - 2);
	}

	public static string DisplayName(string id)
	{
		if (!(id == "mining-overlay"))
		{
			if (!(id == "refinery-timer"))
			{
				return id;
			}
			return "Refinery Timer";
		}
		return "Mining Overlay";
	}

	public static DrawerRect DrawerStripRect(string root, List<DrawerRect> screens, DrawerRect game, DrawerRect primary)
	{
		DrawerSettings drawerSettings = Drawer.ReadSettings(root);
		if (drawerSettings == null || !drawerSettings.Enabled)
		{
			return null;
		}
		int result;
		DrawerRect drawerRect = (string.Equals(drawerSettings.Monitor, "primary", StringComparison.OrdinalIgnoreCase) ? primary : ((!int.TryParse(drawerSettings.Monitor, out result) || screens == null || result < 0 || result >= screens.Count) ? (game ?? primary) : screens[result]));
		if (drawerRect == null)
		{
			return null;
		}
		return Drawer.Geometry(drawerRect, drawerSettings, Drawer.Pages.Length, open: false).Window;
	}

	public static PreviewLayout Build(List<PreviewToolSettings> tools, List<DrawerRect> screens, DrawerRect game, DrawerRect primary, DrawerRect preview, PreviewMeasure measure, DrawerRect scanRegion, DrawerRect drawerStrip = null)
	{
		List<PreviewBox> list = new List<PreviewBox>();
		foreach (PreviewToolSettings tool in tools)
		{
			List<PreviewLine> lines = SampleLines(tool);
			PreviewScreenInfo previewScreenInfo = ResolveScreen(tool.Monitor, screens, game, primary, tool.ToolId == "refinery-timer");
			Tuple<int, int> tuple = BoxSize(lines, tool.FontSize, tool.Padding, measure, tool.FontName);
			DrawerRect drawerRect = Anchored(previewScreenInfo.Rect, tool.Anchor, tool.OffsetX, tool.OffsetY, tuple.Item1, tuple.Item2);
			string text = DisplayName(tool.ToolId);
			list.Add(new PreviewBox
			{
				Id = tool.ToolId,
				Kind = "overlay",
				Name = text,
				Label = text + " (sample)",
				Rect = drawerRect,
				Lines = lines,
				FontSize = tool.FontSize,
				Pad = tool.Padding,
				FontName = tool.FontName,
				ColorHex = Colors[tool.ToolId],
				OnPreview = drawerRect.Overlaps(preview),
				Note = ((!previewScreenInfo.IsGame && previewScreenInfo.Index >= 0) ? ("monitor " + (previewScreenInfo.Index + 1)) : ""),
				Screen = previewScreenInfo.Rect
			});
		}
		PreviewLayout previewLayout = new PreviewLayout
		{
			PreviewScreen = preview
		};
		for (int i = 0; i < list.Count; i++)
		{
			for (int j = i + 1; j < list.Count; j++)
			{
				if (list[i].Rect.Overlaps(list[j].Rect))
				{
					list[i].Overlap = true;
					list[j].Overlap = true;
					previewLayout.Overlaps.Add(list[i].Name + " and " + list[j].Name + " overlap");
				}
			}
		}
		if (drawerStrip != null)
		{
			foreach (PreviewBox item in list)
			{
				if (item.Kind == "overlay" && item.Rect.Overlaps(drawerStrip))
				{
					item.Overlap = true;
					previewLayout.Overlaps.Add(item.Name + " and the Side Drawer tabs overlap");
				}
			}
			previewLayout.Boxes.Add(new PreviewBox
			{
				Id = "drawer",
				Kind = "drawer",
				Name = "Side Drawer",
				Label = "Side Drawer tabs",
				Rect = drawerStrip,
				ColorHex = "#1E6C77",
				OnPreview = drawerStrip.Overlaps(preview),
				Screen = preview
			});
		}
		foreach (PreviewBox item2 in list)
		{
			DrawerRect screen = item2.Screen;
			if (screen == null || item2.Rect.X < screen.X || item2.Rect.Y < screen.Y || item2.Rect.Right > screen.Right || item2.Rect.Bottom > screen.Bottom)
			{
				previewLayout.Warnings.Add(item2.Name + " sticks out past the edge of its screen");
			}
			if (!item2.OnPreview)
			{
				previewLayout.Warnings.Add(item2.Name + " is on another monitor, so it is not drawn here");
			}
		}
		previewLayout.Boxes.AddRange(list);
		if (scanRegion != null)
		{
			previewLayout.Boxes.Add(new PreviewBox
			{
				Id = "region",
				Kind = "region",
				Name = "Scan region",
				Label = "Scan region (where the Mining Overlay reads the number)",
				Rect = scanRegion,
				ColorHex = Colors["region"],
				OnPreview = scanRegion.Overlaps(preview),
				Screen = preview
			});
		}
		return previewLayout;
	}

	public static DrawerRect BannerRect(DrawerRect screen, int w, int h, List<DrawerRect> boxes)
	{
		int x = screen.X + (int)Math.Truncate((double)(screen.Width - w) / 2.0);
		int[] array = new int[3]
		{
			screen.Y + 40,
			screen.Bottom - h - 40,
			screen.Y + (int)Math.Truncate((double)(screen.Height - h) / 2.0)
		};
		int[] array2 = array;
		foreach (int y in array2)
		{
			DrawerRect cand = new DrawerRect(x, y, w, h);
			if (!boxes.Any((DrawerRect b) => cand.Overlaps(b)))
			{
				return cand;
			}
		}
		return new DrawerRect(x, array[0], w, h);
	}

	public static List<Tuple<string, string>> BannerText(PreviewLayout l)
	{
		List<Tuple<string, string>> list = new List<Tuple<string, string>>();
		foreach (string overlap in l.Overlaps)
		{
			list.Add(Tuple.Create("WARNING: " + overlap, "overlap"));
		}
		foreach (string warning in l.Warnings)
		{
			list.Add(Tuple.Create(warning, "warn"));
		}
		if (list.Count == 0)
		{
			list.Add(Tuple.Create("No overlaps", "ok"));
		}
		list.Add(Tuple.Create("Layout preview: sample boxes at the position and size your settings give. Esc closes it.", "info"));
		return list;
	}

	public static DrawerRect ScanRegion(string root, DrawerRect gameOrPrimary)
	{
		JsonObject defs = Drawer.ReadObject(Path.Combine(root, "tools", "mining-overlay", "config.default.json")) ?? new JsonObject();
		JsonObject user = Drawer.ReadObject(SettingsStore.SettingsFile(root, "mining-overlay.config.json")) ?? new JsonObject();
		string text = (S(Pick(user, defs, "reader")) ?? "").Trim().ToLowerInvariant();
		string text2 = (S(Pick(user, defs, "scanArea")) ?? "").Trim().ToLowerInvariant();
		if (!(text == "classic") && !(text2 == "box"))
		{
			if (gameOrPrimary == null)
			{
				return null;
			}
			double[] array = new double[4] { 0.38, 0.28, 0.24, 0.17 };
			if (Pick(user, defs, "scanFraction") is JsonArray { Count: 4 } jsonArray)
			{
				for (int i = 0; i < 4; i++)
				{
					try
					{
						array[i] = (double)jsonArray[i];
					}
					catch
					{
					}
				}
			}
			return new DrawerRect((int)((double)gameOrPrimary.X + Math.Round(array[0] * (double)gameOrPrimary.Width)), (int)((double)gameOrPrimary.Y + Math.Round(array[1] * (double)gameOrPrimary.Height)), (int)Math.Max(1.0, Math.Round(array[2] * (double)gameOrPrimary.Width)), (int)Math.Max(1.0, Math.Round(array[3] * (double)gameOrPrimary.Height)));
		}
		string[] array2 = new string[2]
		{
			SettingsStore.SettingsFile(root, "region.json"),
			Path.Combine(root, "tools", "mining-overlay", "region.json")
		};
		for (int j = 0; j < array2.Length; j++)
		{
			JsonObject jsonObject = Drawer.ReadObject(array2[j]);
			if (jsonObject == null || jsonObject.Count == 0)
			{
				continue;
			}
			try
			{
				int num = I(jsonObject["width"], 0);
				int num2 = I(jsonObject["height"], 0);
				if (num < 8 || num2 < 8)
				{
					return null;
				}
				return new DrawerRect(I(jsonObject["x"], 0), I(jsonObject["y"], 0), num, num2);
			}
			catch
			{
				return null;
			}
		}
		return null;
	}
}
