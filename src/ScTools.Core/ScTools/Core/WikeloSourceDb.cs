using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ScTools.Core;

public sealed class WikeloSourceDb
{
	public bool Ok;

	public Dictionary<string, JsonElement> ItemsByKey = new Dictionary<string, JsonElement>();

	public Dictionary<string, JsonElement> ProseByUuid = new Dictionary<string, JsonElement>();

	internal JsonDocument ItemsDoc;

	internal JsonDocument ProseDoc;

	public List<string> LinesFor(string itemName, RecipeIndex idx = null)
	{
		List<string> list = new List<string>();
		if (!Ok || string.IsNullOrEmpty(itemName))
		{
			return list;
		}
		string key = NameFold.Fold(itemName);
		if (!ItemsByKey.TryGetValue(key, out var value))
		{
			list.Add(itemName + ": Unknown where to find it.");
			return list;
		}
		string text = J.Str(value, "uuid");
		bool flag = false;
		List<JsonElement> list2 = J.List(value, "shops");
		if (list2.Count > 0)
		{
			List<string> list3 = new List<string>();
			foreach (JsonElement item in list2)
			{
				string text2 = J.Str(item, "shop");
				if (text2 == "")
				{
					text2 = J.Str(item, "at");
				}
				if (text2 == "")
				{
					text2 = J.Str(item, "place");
				}
				text2 = text2.Trim();
				if (!(text2 == ""))
				{
					string text3 = J.Str(item, "place").Trim();
					double num = (J.Has(item, "price") ? J.Num(item, "price") : J.Num(item, "p"));
					string text4 = text2;
					if (text3 != "" && text2.IndexOf(text3, StringComparison.OrdinalIgnoreCase) < 0)
					{
						text4 = text4 + " (" + text3 + ")";
					}
					if (num > 0.0)
					{
						text4 = text4 + " (" + Fmt.Auec(num) + " aUEC)";
					}
					list3.Add(text4);
				}
			}
			if (list3.Count > 0)
			{
				flag = true;
				list.Add("  Buy at: " + string.Join("; ", list3.Take(4)) + ((list3.Count > 4) ? (" (+" + (list3.Count - 4) + " more)") : ""));
			}
		}
		List<JsonElement> list4 = J.List(value, "missions");
		if (list4.Count > 0)
		{
			List<string> list5 = new List<string>();
			foreach (JsonElement item2 in list4)
			{
				string text5 = "";
				if (item2.ValueKind == JsonValueKind.String)
				{
					text5 = (item2.GetString() ?? "").Trim();
				}
				else if (J.IsObj(item2))
				{
					text5 = J.Str(item2, "title").Trim();
					if (text5 == "")
					{
						text5 = J.Str(item2, "name").Trim();
					}
					if (text5 != "")
					{
						string text6 = J.Str(item2, "giver").Trim();
						int num2 = J.Int(item2, "amount");
						if (text6 != "")
						{
							text5 = text5 + " (" + text6 + ")";
						}
						if (num2 > 1)
						{
							text5 = text5 + " x" + num2;
						}
					}
				}
				if (!string.IsNullOrWhiteSpace(text5))
				{
					list5.Add(text5);
				}
			}
			if (list5.Count > 0)
			{
				flag = true;
				list.Add("  Mission reward: " + string.Join("; ", list5.Take(3)) + ((list5.Count > 3) ? (" (+" + (list5.Count - 3) + " more)") : ""));
			}
		}
		List<string> list6 = new List<string>();
		foreach (JsonElement item3 in J.List(value, "locations"))
		{
			string text7 = ((item3.ValueKind == JsonValueKind.String) ? (item3.GetString() ?? "").Trim() : J.Str(item3, "place").Trim());
			if (!string.IsNullOrWhiteSpace(text7))
			{
				list6.Add(text7);
			}
		}
		JsonElement e = J.Get(value, "commodity");
		if (J.IsObj(e))
		{
			foreach (JsonElement item4 in J.List(e, "places"))
			{
				if (!J.IsObj(item4))
				{
					continue;
				}
				string text8 = J.Str(item4, "place").Trim();
				if (!(text8 == ""))
				{
					string text9 = J.Str(item4, "system").Trim();
					string text10 = J.Str(item4, "how").Trim();
					string text11 = text8;
					if (text9 != "" && !string.Equals(text8, text9, StringComparison.OrdinalIgnoreCase))
					{
						text11 = text11 + " (" + text9 + ")";
					}
					if (text10 != "")
					{
						text11 = text11 + " [" + text10 + "]";
					}
					if (!list6.Contains<string>(text11, StringComparer.OrdinalIgnoreCase))
					{
						list6.Add(text11);
					}
				}
			}
		}
		if (list6.Count > 0)
		{
			flag = true;
			list.Add("  Ore / raw: " + string.Join(", ", list6.Take(5)) + ((list6.Count > 5) ? (" (+" + (list6.Count - 5) + " more)") : ""));
		}
		if (text != "" && ProseByUuid.TryGetValue(text, out var value2))
		{
			string text12 = J.Str(value2, "short").Trim();
			if (text12 != "")
			{
				flag = true;
				list.Add("  Wiki note: " + text12);
			}
		}
		List<string> list7 = (from x in J.List(value, "recipes").Select(J.Text)
			select (x ?? "").Trim() into x
			where x != ""
			select x).ToList();
		if (list7.Count > 0)
		{
			flag = true;
			list.Add("  Craft it: " + string.Join(", ", list7));
		}
		if (!flag)
		{
			list.Add("  Unknown where to find it.");
		}
		return list;
	}
}
