using System.Collections.Generic;
using System.Text.Json;

namespace ScTools.Core;

public static class AutoLoadStations
{
	public static readonly HashSet<int> UexAutoLoadTerminalIds = new HashSet<int>
	{
		1, 2, 3, 4, 5, 12, 13, 18, 19, 20,
		22, 25, 27, 44, 45, 46, 47, 48, 49, 51,
		54, 55, 56, 57, 58, 59, 62, 66, 89, 90,
		251, 252, 253, 257, 258, 259, 262, 263, 301, 302,
		303, 304, 318, 331, 344, 436, 443, 450, 453, 466,
		479, 482, 486, 511, 520, 523, 549, 742, 778, 802,
		830, 855
	};

	public static bool IsAutoLoad(JsonElement terminalJson, int id)
	{
		string[] array = new string[4] { "auto", "is_auto_load", "autoLoad", "al" };
		foreach (string name in array)
		{
			JsonElement jsonElement = J.Get(terminalJson, name);
			if (jsonElement.ValueKind == JsonValueKind.True)
			{
				return true;
			}
			if (jsonElement.ValueKind == JsonValueKind.False)
			{
				return false;
			}
			if (jsonElement.ValueKind == JsonValueKind.Number)
			{
				return jsonElement.GetDouble() != 0.0;
			}
		}
		return UexAutoLoadTerminalIds.Contains(id);
	}
}
