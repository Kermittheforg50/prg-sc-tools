using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace ScTools.Core;

public static class SuggestHaulRuns
{
	public const string FileName = "suggest-haul-runs.json";

	public static SavedHaulRun FromPlan(Trade.HaulPlan plan, double capital, int capacity, string name = "")
	{
		SavedHaulRun savedHaulRun = new SavedHaulRun
		{
			Id = Guid.NewGuid().ToString("N").Substring(0, 12),
			Name = (name ?? ""),
			SavedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
			Capital = capital,
			Capacity = capacity
		};
		if (plan != null)
		{
			foreach (Trade.HaulLeg leg in plan.Legs)
			{
				savedHaulRun.Legs.Add(new SavedHaulLeg
				{
					Commodity = (leg.Pair?.Com ?? ""),
					Scu = leg.Scu,
					BuyAt = (leg.Pair?.BuyT?.Name ?? ""),
					SellAt = (leg.Pair?.SellT?.Name ?? ""),
					BuyPrice = (leg.Pair?.Buy ?? 0.0),
					SellPrice = (leg.Pair?.Sell ?? 0.0),
					Cost = leg.Cost,
					Sale = leg.Sale,
					Profit = leg.Profit
				});
			}
		}
		if (savedHaulRun.Name == "" && savedHaulRun.Legs.Count > 0)
		{
			savedHaulRun.Name = savedHaulRun.Legs[0].BuyAt + " → " + savedHaulRun.Legs[savedHaulRun.Legs.Count - 1].SellAt;
		}
		return savedHaulRun;
	}

	public static List<HaulLoad> ToHaulLoads(IEnumerable<SavedHaulLeg> legs, bool onlyRemaining = false)
	{
		List<HaulLoad> list = new List<HaulLoad>();
		foreach (SavedHaulLeg item in legs ?? Enumerable.Empty<SavedHaulLeg>())
		{
			if (item != null && (!onlyRemaining || !item.Done))
			{
				string scu = Math.Max(1, item.Scu).ToString(CultureInfo.InvariantCulture);
				string error;
				HaulLoad haulLoad = Hauling.NewLoad(item.Commodity, scu, (item.SellAt == "") ? "Unknown" : item.SellAt, out error, "", item.Done, (item.Cost > 0.0) ? item.Cost.ToString("0.##", CultureInfo.InvariantCulture) : null, (item.SellPrice > 0.0) ? item.SellPrice.ToString("0.##", CultureInfo.InvariantCulture) : null, item.BuyAt, item.AutoLoadCost?.ToString("0.##", CultureInfo.InvariantCulture), item.AutoUnloadCost?.ToString("0.##", CultureInfo.InvariantCulture));
				if (haulLoad != null)
				{
					list.Add(haulLoad);
				}
			}
		}
		return list;
	}

	public static List<SavedHaulLeg> PlanLegs(Trade.HaulPlan plan)
	{
		return FromPlan(plan, 0.0, 0).Legs;
	}

	private static string Q(string s)
	{
		return JsonSerializer.Serialize(s ?? "");
	}

	private static string N(double v)
	{
		return v.ToString("0.####", CultureInfo.InvariantCulture);
	}

	public static string ToJson(IEnumerable<SavedHaulRun> runs)
	{
		string newLine = Environment.NewLine;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("{").Append(newLine).Append("  \"_help\": ")
			.Append(Q("Saved / paused Suggest a haul runs (SC Tools 3.0.3). Stored in my-settings so they survive restarts and updates."))
			.Append(",")
			.Append(newLine);
		stringBuilder.Append("  \"runs\": [");
		List<SavedHaulRun> list = (runs ?? Enumerable.Empty<SavedHaulRun>()).Where((SavedHaulRun r) => r != null).ToList();
		for (int i = 0; i < list.Count; i++)
		{
			SavedHaulRun savedHaulRun = list[i];
			stringBuilder.Append((i == 0) ? newLine : ("," + newLine));
			stringBuilder.Append("    {\"id\":").Append(Q(savedHaulRun.Id)).Append(",\"name\":")
				.Append(Q(savedHaulRun.Name))
				.Append(",\"savedUtc\":")
				.Append(Q(savedHaulRun.SavedUtc))
				.Append(",\"capital\":")
				.Append(N(savedHaulRun.Capital))
				.Append(",\"capacity\":")
				.Append(savedHaulRun.Capacity)
				.Append(",\"legs\":[");
			for (int j = 0; j < savedHaulRun.Legs.Count; j++)
			{
				SavedHaulLeg savedHaulLeg = savedHaulRun.Legs[j];
				if (j > 0)
				{
					stringBuilder.Append(",");
				}
				stringBuilder.Append("{\"commodity\":").Append(Q(savedHaulLeg.Commodity)).Append(",\"scu\":")
					.Append(savedHaulLeg.Scu)
					.Append(",\"buyAt\":")
					.Append(Q(savedHaulLeg.BuyAt))
					.Append(",\"sellAt\":")
					.Append(Q(savedHaulLeg.SellAt))
					.Append(",\"buyPrice\":")
					.Append(N(savedHaulLeg.BuyPrice))
					.Append(",\"sellPrice\":")
					.Append(N(savedHaulLeg.SellPrice))
					.Append(",\"cost\":")
					.Append(N(savedHaulLeg.Cost))
					.Append(",\"sale\":")
					.Append(N(savedHaulLeg.Sale))
					.Append(",\"profit\":")
					.Append(N(savedHaulLeg.Profit))
					.Append(",\"done\":")
					.Append(savedHaulLeg.Done ? "true" : "false");
				if (savedHaulLeg.AutoLoadCost.HasValue)
				{
					stringBuilder.Append(",\"autoLoadCost\":").Append(N(savedHaulLeg.AutoLoadCost.Value));
				}
				if (savedHaulLeg.AutoUnloadCost.HasValue)
				{
					stringBuilder.Append(",\"autoUnloadCost\":").Append(N(savedHaulLeg.AutoUnloadCost.Value));
				}
				stringBuilder.Append("}");
			}
			stringBuilder.Append("]}");
		}
		if (list.Count > 0)
		{
			stringBuilder.Append(newLine).Append("  ");
		}
		stringBuilder.Append("]").Append(newLine).Append("}")
			.Append(newLine);
		return stringBuilder.ToString();
	}

	private static double D(JsonElement o, string k)
	{
		if (!J.Has(o, k))
		{
			return 0.0;
		}
		return J.Num(o, k);
	}

	public static List<SavedHaulRun> Read(string path)
	{
		List<SavedHaulRun> list = new List<SavedHaulRun>();
		if (string.IsNullOrEmpty(path) || !File.Exists(path))
		{
			return list;
		}
		JsonDocument jsonDocument;
		try
		{
			jsonDocument = J.ParseFile(path);
		}
		catch
		{
			return list;
		}
		using (jsonDocument)
		{
			foreach (JsonElement item in J.Arr(jsonDocument.RootElement, "runs"))
			{
				if (!J.IsObj(item))
				{
					continue;
				}
				SavedHaulRun savedHaulRun = new SavedHaulRun
				{
					Id = J.Str(item, "id"),
					Name = J.Str(item, "name"),
					SavedUtc = J.Str(item, "savedUtc"),
					Capital = D(item, "capital"),
					Capacity = J.Int(item, "capacity")
				};
				if (savedHaulRun.Id == "")
				{
					savedHaulRun.Id = Guid.NewGuid().ToString("N").Substring(0, 12);
				}
				foreach (JsonElement item2 in J.Arr(item, "legs"))
				{
					if (J.IsObj(item2))
					{
						SavedHaulLeg savedHaulLeg = new SavedHaulLeg
						{
							Commodity = J.Str(item2, "commodity"),
							Scu = J.Int(item2, "scu"),
							BuyAt = J.Str(item2, "buyAt"),
							SellAt = J.Str(item2, "sellAt"),
							BuyPrice = D(item2, "buyPrice"),
							SellPrice = D(item2, "sellPrice"),
							Cost = D(item2, "cost"),
							Sale = D(item2, "sale"),
							Profit = D(item2, "profit"),
							Done = J.Bool(item2, "done").GetValueOrDefault()
						};
						if (J.Has(item2, "autoLoadCost"))
						{
							savedHaulLeg.AutoLoadCost = D(item2, "autoLoadCost");
						}
						if (J.Has(item2, "autoUnloadCost"))
						{
							savedHaulLeg.AutoUnloadCost = D(item2, "autoUnloadCost");
						}
						savedHaulRun.Legs.Add(savedHaulLeg);
					}
				}
				list.Add(savedHaulRun);
			}
			return list;
		}
	}
}
