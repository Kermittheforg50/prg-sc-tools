using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ScTools.Core;

public static class HaulShips
{
	public sealed class Choice
	{
		public string Label;

		public string Name;

		public int Cargo;

		public bool Owned;
	}

	public static List<Choice> Choices(ShipDb db, List<HangarRow> hangarRows)
	{
		List<Choice> list = new List<Choice>();
		HashSet<string> hashSet = new HashSet<string>();
		if (db == null || !db.Ok)
		{
			return list;
		}
		foreach (HangarRow item3 in hangarRows ?? new List<HangarRow>())
		{
			if (item3 != null && item3.Ship.HasValue && !(item3.Group == "concept"))
			{
				int num = J.Int(item3.Ship.Value, "cargo");
				string item = Names.Key(J.Str(item3.Ship.Value, "name"));
				if (num >= 1 && !hashSet.Contains(item))
				{
					hashSet.Add(item);
					list.Add(new Choice
					{
						Label = "[Hangar] " + J.Str(item3.Ship.Value, "name") + " - " + num + " SCU",
						Name = J.Str(item3.Ship.Value, "name"),
						Cargo = num,
						Owned = true
					});
				}
			}
		}
		list = list.OrderBy<Choice, string>((Choice x) => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
		List<Choice> list2 = new List<Choice>();
		foreach (JsonElement ship in db.Ships)
		{
			if (!(J.Str(ship, "src") != "game"))
			{
				int num2 = J.Int(ship, "cargo");
				string item2 = Names.Key(J.Str(ship, "name"));
				if (num2 >= 1 && !hashSet.Contains(item2))
				{
					hashSet.Add(item2);
					list2.Add(new Choice
					{
						Label = J.Str(ship, "name") + " - " + num2 + " SCU",
						Name = J.Str(ship, "name"),
						Cargo = num2,
						Owned = false
					});
				}
			}
		}
		list.AddRange(list2.OrderBy<Choice, string>((Choice x) => x.Name, StringComparer.OrdinalIgnoreCase));
		return list;
	}
}
