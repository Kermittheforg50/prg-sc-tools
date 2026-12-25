using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace ScTools.Core;

public static class J
{
	private static readonly JsonDocumentOptions Opts = new JsonDocumentOptions
	{
		AllowTrailingCommas = true,
		CommentHandling = JsonCommentHandling.Skip
	};

	public static JsonDocument ParseFile(string path)
	{
		string text = File.ReadAllText(path);
		if (text.Length > 0 && text[0] == '\ufeff')
		{
			text = text.Substring(1);
		}
		return JsonDocument.Parse(text, Opts);
	}

	public static JsonDocument ParseText(string text)
	{
		string text2 = text ?? "";
		if (text2.Length > 0 && text2[0] == '\ufeff')
		{
			text2 = text2.Substring(1);
		}
		return JsonDocument.Parse(text2, Opts);
	}

	public static bool IsObj(JsonElement e)
	{
		return e.ValueKind == JsonValueKind.Object;
	}

	public static bool Has(JsonElement e, string name)
	{
		JsonElement value;
		if (e.ValueKind == JsonValueKind.Object)
		{
			return e.TryGetProperty(name, out value);
		}
		return false;
	}

	public static JsonElement Get(JsonElement e, string name)
	{
		if (e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var value))
		{
			return value;
		}
		return default(JsonElement);
	}

	public static string Str(JsonElement e, string name)
	{
		return Text(Get(e, name));
	}

	public static string Text(JsonElement v)
	{
		return v.ValueKind switch
		{
			JsonValueKind.String => v.GetString() ?? "", 
			JsonValueKind.Number => v.GetRawText(), 
			JsonValueKind.True => "True", 
			JsonValueKind.False => "False", 
			_ => "", 
		};
	}

	public static double Num(JsonElement e, string name, double def = 0.0)
	{
		return NumOf(Get(e, name), def);
	}

	public static double NumOf(JsonElement v, double def = 0.0)
	{
		if (v.ValueKind == JsonValueKind.Number)
		{
			return v.GetDouble();
		}
		if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return def;
	}

	public static int Int(JsonElement e, string name, int def = 0)
	{
		JsonElement v = Get(e, name);
		if (v.ValueKind == JsonValueKind.Undefined || v.ValueKind == JsonValueKind.Null)
		{
			return def;
		}
		return (int)Math.Round(NumOf(v, def));
	}

	public static bool? Bool(JsonElement e, string name)
	{
		JsonElement jsonElement = Get(e, name);
		if (jsonElement.ValueKind == JsonValueKind.True)
		{
			return true;
		}
		if (jsonElement.ValueKind == JsonValueKind.False)
		{
			return false;
		}
		return null;
	}

	public static IEnumerable<JsonElement> Arr(JsonElement e, string name)
	{
		JsonElement jsonElement = Get(e, name);
		if (jsonElement.ValueKind == JsonValueKind.Array)
		{
			foreach (JsonElement item in jsonElement.EnumerateArray())
			{
				yield return item;
			}
		}
		else if (jsonElement.ValueKind == JsonValueKind.Object || jsonElement.ValueKind == JsonValueKind.String)
		{
			yield return jsonElement;
		}
	}

	public static List<JsonElement> List(JsonElement e, string name)
	{
		return new List<JsonElement>(Arr(e, name));
	}

	public static double[] Nums(JsonElement e, string name)
	{
		List<double> list = new List<double>();
		foreach (JsonElement item in Arr(e, name))
		{
			list.Add(NumOf(item, double.NaN));
		}
		return list.ToArray();
	}
}
