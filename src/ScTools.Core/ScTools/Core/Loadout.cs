using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ScTools.Core;

public static class Loadout
{
	public sealed class ShipChoice
	{
		public string Label;

		public string Key;

		public bool Owned;
	}

	public sealed class StripSettings
	{
		public bool Show;

		public string Monitor = "game";

		public JsonElement? Last;

		internal JsonDocument Doc;
	}

	public sealed class StripData
	{
		public string Ship;

		public string Preset;

		public string CoolLevel;

		public string CoolText;

		public string LifeLevel;

		public string LifeText;

		public int CoolPct;

		public int LifePct;
	}

	public static readonly string[] Cats = new string[9] { "Engines", "Shields", "Quantum", "Coolers", "Life support", "Radar", "Weapons", "Mining", "QED" };

	private static readonly Dictionary<string, string> CatOf = new Dictionary<string, string>
	{
		{ "FlightController", "Engines" },
		{ "Shield", "Shields" },
		{ "QuantumDrive", "Quantum" },
		{ "JumpDrive", "Quantum" },
		{ "Cooler", "Coolers" },
		{ "LifeSupportGenerator", "Life support" },
		{ "Radar", "Radar" },
		{ "WeaponMining", "Mining" },
		{ "QuantumInterdictionGenerator", "QED" },
		{ "WeaponGun", "Weapons" }
	};

	public static readonly Dictionary<string, string> TypeLabel = new Dictionary<string, string>
	{
		{ "PowerPlant", "Power plant" },
		{ "Cooler", "Cooler" },
		{ "Shield", "Shield generator" },
		{ "QuantumDrive", "Quantum drive" },
		{ "JumpDrive", "Jump drive" },
		{ "QuantumInterdictionGenerator", "Quantum interdiction" },
		{ "LifeSupportGenerator", "Life support" },
		{ "FlightController", "Flight controller" },
		{ "Radar", "Radar" },
		{ "WeaponMining", "Mining head" },
		{ "MiningModifier", "Mining module" },
		{ "WeaponGun", "Weapon" }
	};

	private static readonly string[] TypeOrder = new string[11]
	{
		"PowerPlant", "Cooler", "Shield", "QuantumDrive", "JumpDrive", "QuantumInterdictionGenerator", "LifeSupportGenerator", "FlightController", "Radar", "WeaponMining",
		"WeaponGun"
	};

	private static readonly string[] NoCoolant = new string[3] { "PowerPlant", "Cooler", "FlightController" };

	public static LoadoutPlanDb ReadPlanDb(string path)
	{
		LoadoutPlanDb loadoutPlanDb = new LoadoutPlanDb();
		if (!File.Exists(path))
		{
			loadoutPlanDb.Error = "the loadout file is missing (data\\loadout-planner.json).";
			return loadoutPlanDb;
		}
		try
		{
			loadoutPlanDb.Doc = J.ParseFile(path);
		}
		catch (Exception ex)
		{
			loadoutPlanDb.Error = "the loadout file could not be read (" + ex.Message + ").";
			return loadoutPlanDb;
		}
		JsonElement rootElement = loadoutPlanDb.Doc.RootElement;
		loadoutPlanDb.Date = J.Str(rootElement, "date");
		loadoutPlanDb.GameVersion = J.Str(rootElement, "gameVersion");
		loadoutPlanDb.Credit = J.Str(rootElement, "credit");
		loadoutPlanDb.Items = J.List(rootElement, "items");
		foreach (JsonElement item in loadoutPlanDb.Items)
		{
			if (J.IsObj(item))
			{
				string text = J.Str(item, "u");
				if (text != "")
				{
					loadoutPlanDb.ByUuid[text] = item;
				}
				string key = J.Str(item, "t") + "|" + J.Int(item, "s");
				if (!loadoutPlanDb.Fit.ContainsKey(key))
				{
					loadoutPlanDb.Fit[key] = new List<JsonElement>();
				}
				loadoutPlanDb.Fit[key].Add(item);
			}
		}
		JsonElement e = J.Get(rootElement, "ships");
		if (J.IsObj(e))
		{
			foreach (JsonProperty item2 in e.EnumerateObject())
			{
				loadoutPlanDb.Ships[item2.Name.ToLowerInvariant()] = item2.Value;
			}
		}
		loadoutPlanDb.Ok = loadoutPlanDb.Items.Count > 0 && loadoutPlanDb.Ships.Count > 0;
		if (!loadoutPlanDb.Ok)
		{
			loadoutPlanDb.Error = "the loadout file has no parts or ships.";
		}
		return loadoutPlanDb;
	}

	public static double[] Range(JsonElement? item, string field = "pw")
	{
		if (!item.HasValue)
		{
			return new double[2];
		}
		double[] array = J.Nums(item.Value, field);
		if (array.Length < 2 || double.IsNaN(array[0]))
		{
			return new double[2];
		}
		return new double[2]
		{
			array[0],
			array[1]
		};
	}

	private static int ModuleSlots(JsonElement? head)
	{
		if (!head.HasValue)
		{
			return 0;
		}
		JsonElement e = J.Get(head.Value, "x");
		if (!J.IsObj(e))
		{
			return 0;
		}
		return J.Int(e, "ms");
	}

	public static LoadoutState NewState(LoadoutPlanDb db, string key)
	{
		if (db == null || !db.Ok || key == null)
		{
			return null;
		}
		string key2 = key.ToLowerInvariant();
		if (!db.Ships.TryGetValue(key2, out var value))
		{
			return null;
		}
		Dictionary<string, int> order = new Dictionary<string, int>();
		for (int i = 0; i < TypeOrder.Length; i++)
		{
			order[TypeOrder[i]] = i;
		}
		int value2;
		List<JsonElement> list = (from s in J.Arr(value, "slots").Where(J.IsObj)
			orderby (!order.TryGetValue(J.Str(s, "t"), out value2)) ? 99 : value2
			select s).ThenBy<JsonElement, string>((JsonElement s) => J.Str(s, "p"), StringComparer.OrdinalIgnoreCase).ToList();
		List<LoadoutSlot> list2 = new List<LoadoutSlot>();
		int num = 0;
		foreach (JsonElement item in list)
		{
			JsonElement? jsonElement = db.Item(J.Has(item, "i") ? new int?(J.Int(item, "i")) : null);
			List<JsonElement?> list3 = new List<JsonElement?>();
			foreach (JsonElement item2 in J.Arr(item, "md"))
			{
				list3.Add(db.Item((int)J.NumOf(item2, -1.0)));
			}
			if (J.Str(item, "t") == "WeaponMining")
			{
				int num2 = ModuleSlots(jsonElement);
				List<JsonElement?> list4 = new List<JsonElement?>();
				for (int j = 0; j < num2; j++)
				{
					list4.Add((j < list3.Count) ? list3[j] : null);
				}
				list3 = list4;
			}
			list2.Add(new LoadoutSlot
			{
				N = num,
				Type = J.Str(item, "t"),
				Size = J.Int(item, "s"),
				Port = J.Str(item, "p"),
				Stock = jsonElement,
				Item = jsonElement,
				Pips = 0.0,
				Modules = list3,
				StockModules = new List<JsonElement?>(list3)
			});
			num++;
		}
		double num3 = 0.0;
		List<string> list5 = new List<string>();
		JsonElement e = J.Get(value, "pwg");
		bool flag = list2.Any((LoadoutSlot s) => s.Type == "WeaponGun");
		if (J.IsObj(e))
		{
			foreach (JsonProperty item3 in e.EnumerateObject())
			{
				if (!CatOf.ContainsKey(item3.Name) && !(item3.Name == "PowerPlant") && (!flag || !(item3.Name == "WeaponGun")) && item3.Value.ValueKind != JsonValueKind.Null && J.NumOf(item3.Value) > 0.0)
				{
					num3 += J.NumOf(item3.Value);
					list5.Add(item3.Name);
				}
			}
		}
		LoadoutState obj = new LoadoutState
		{
			Key = key2,
			Name = J.Str(value, "name"),
			Mode = "shields",
			Slots = list2,
			Fixed = num3,
			FixedNames = list5,
			Pg = J.Num(value, "pg"),
			Cg = J.Num(value, "cg"),
			Api = (J.IsObj(J.Get(value, "api")) ? new JsonElement?(J.Get(value, "api")) : null)
		};
		PipsDefault(obj);
		return obj;
	}

	public static double WeaponDraw(LoadoutSlot slot, string field = "pw")
	{
		if (slot == null || slot.Type != "WeaponGun" || !slot.Item.HasValue)
		{
			return 0.0;
		}
		double[] array = Range(slot.Item, field);
		return Math.Max(array[0], array[1]);
	}

	public static bool IsCategoryPoweredOff(LoadoutState state, string cat)
	{
		if (state != null && !string.IsNullOrEmpty(cat))
		{
			return state.PoweredOff.Contains(cat);
		}
		return false;
	}

	public static bool IsCategoryModeDisabled(LoadoutState state, string cat)
	{
		if (state == null)
		{
			return false;
		}
		if (state.Mode == "shields" && string.Equals(cat, "Quantum", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (state.Mode == "quantum" && string.Equals(cat, "Shields", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		return false;
	}

	public static void SetCategoryPower(LoadoutState state, string cat, bool on)
	{
		if (state == null || string.IsNullOrEmpty(cat) || IsCategoryModeDisabled(state, cat))
		{
			return;
		}
		if (!on)
		{
			if (state.PoweredOff.Contains(cat))
			{
				foreach (LoadoutSlot slot in state.Slots)
				{
					if (slot.Item.HasValue && CatOf.ContainsKey(slot.Type) && string.Equals(CatOf[slot.Type], cat, StringComparison.OrdinalIgnoreCase))
					{
						slot.Pips = 0.0;
					}
				}
				return;
			}
			Dictionary<int, double> dictionary = new Dictionary<int, double>();
			foreach (LoadoutSlot slot2 in state.Slots)
			{
				if (slot2.Item.HasValue && CatOf.ContainsKey(slot2.Type) && string.Equals(CatOf[slot2.Type], cat, StringComparison.OrdinalIgnoreCase))
				{
					dictionary[slot2.N] = slot2.Pips;
					slot2.Pips = 0.0;
				}
			}
			state.SavedPips[cat] = dictionary;
			state.PoweredOff.Add(cat);
		}
		else
		{
			if (!state.PoweredOff.Remove(cat))
			{
				return;
			}
			state.SavedPips.TryGetValue(cat, out var value);
			foreach (LoadoutSlot slot3 in state.Slots)
			{
				if (SlotActive(state, slot3) && string.Equals(CatOf[slot3.Type], cat, StringComparison.OrdinalIgnoreCase))
				{
					slot3.Pips = Range(slot3.Item)[0];
				}
			}
			if (value == null)
			{
				return;
			}
			bool flag = true;
			while (flag)
			{
				flag = false;
				foreach (LoadoutSlot slot4 in state.Slots)
				{
					if (SlotActive(state, slot4) && string.Equals(CatOf[slot4.Type], cat, StringComparison.OrdinalIgnoreCase) && value.TryGetValue(slot4.N, out var value2))
					{
						double[] array = Range(slot4.Item);
						if (slot4.Pips + 1.0 <= Math.Min(array[1], value2) + 0.0001 && PowerUsed(state) + 1.0 <= PowerAvailable(state) + 0.0001)
						{
							slot4.Pips += 1.0;
							flag = true;
						}
					}
				}
			}
		}
	}

	public static bool ToggleCategoryPower(LoadoutState state, string cat)
	{
		if (state == null || string.IsNullOrEmpty(cat) || IsCategoryModeDisabled(state, cat))
		{
			return false;
		}
		bool on = IsCategoryPoweredOff(state, cat);
		SetCategoryPower(state, cat, on);
		return true;
	}

	public static bool SlotActive(LoadoutState state, LoadoutSlot slot)
	{
		if (slot == null || !slot.Item.HasValue || !CatOf.ContainsKey(slot.Type))
		{
			return false;
		}
		if (slot.Type == "WeaponGun")
		{
			return false;
		}
		string cat = CatOf[slot.Type];
		if (IsCategoryModeDisabled(state, cat))
		{
			return false;
		}
		if (IsCategoryPoweredOff(state, cat))
		{
			return false;
		}
		if (!slot.Enabled)
		{
			return false;
		}
		return Range(slot.Item)[1] > 0.0;
	}

	public static double PowerAvailable(LoadoutState state)
	{
		List<(double Pips, int Size)> plants = new List<(double Pips, int Size)>();
		foreach (LoadoutSlot slot in state.Slots)
		{
			if (slot.Type == "PowerPlant" && slot.Item.HasValue && slot.Enabled)
			{
				JsonElement jsonElement = J.Get(slot.Item.Value, "gp");
				if (jsonElement.ValueKind == JsonValueKind.Number)
				{
					int size = J.Int(slot.Item.Value, "s");
					if (size <= 0)
					{
						size = slot.Size;
					}
					plants.Add((jsonElement.GetDouble(), size));
				}
			}
		}
		if (plants.Count == 0)
		{
			bool anyFitted = state.Slots.Any(s => s.Type == "PowerPlant" && s.Item.HasValue);
			return anyFitted ? 0.0 : state.Pg;
		}
		if (plants.Count == 1)
		{
			return plants[0].Pips;
		}
		int n = plants.Count;
		double sumRounded = 0.0;
		int sumSize = 0;
		foreach (var plant in plants)
		{
			sumRounded += Math.Round(plant.Pips / n, MidpointRounding.AwayFromZero);
			sumSize += plant.Size;
		}
		return sumRounded + (n - 1) * sumSize;
	}

	public static double PowerUsed(LoadoutState state)
	{
		double num = state.Fixed;
		bool flag = IsCategoryPoweredOff(state, "Weapons");
		foreach (LoadoutSlot slot in state.Slots)
		{
			if (slot.Type == "WeaponGun")
			{
				if (!flag)
				{
					num += WeaponDraw(slot);
				}
			}
			else if (SlotActive(state, slot))
			{
				num += slot.Pips;
			}
		}
		return num;
	}

	public static List<LoadoutCategory> Categories(LoadoutState state)
	{
		List<LoadoutCategory> list = new List<LoadoutCategory>();
		string[] cats = Cats;
		foreach (string text in cats)
		{
			double num = 0.0;
			double num2 = 0.0;
			double num3 = 0.0;
			int num4 = 0;
			bool flag = false;
			bool flag2 = IsCategoryModeDisabled(state, text);
			bool flag3 = !flag2 && IsCategoryPoweredOff(state, text);
			foreach (LoadoutSlot slot in state.Slots)
			{
				if (!slot.Item.HasValue || !CatOf.ContainsKey(slot.Type) || CatOf[slot.Type] != text)
				{
					continue;
				}
				if (slot.Type == "WeaponGun")
				{
					double num5 = WeaponDraw(slot);
					if (!(num5 <= 0.0))
					{
						flag = true;
						num3 += num5;
						if (!flag3 && !flag2)
						{
							num += num5;
							num2 += num5;
							num4++;
						}
					}
					continue;
				}
				double[] array = Range(slot.Item);
				if (!(array[1] <= 0.0))
				{
					flag = true;
					if (SlotActive(state, slot))
					{
						num += slot.Pips;
						num2 += array[0];
						num3 += array[1];
						num4++;
					}
					else if (flag3)
					{
						num3 += array[1];
					}
				}
			}
			if (flag)
			{
				list.Add(new LoadoutCategory
				{
					Name = text,
					Pips = num,
					Min = num2,
					Max = num3,
					Active = (!flag2 && !flag3 && num4 > 0),
					PoweredOff = flag3,
					ModeDisabled = flag2,
					Parts = num4
				});
			}
		}
		return list;
	}


	public static List<LoadoutCategory> DisplayColumns(LoadoutState state)
	{
		List<LoadoutCategory> columns = new List<LoadoutCategory>();
		foreach (LoadoutCategory category in Categories(state))
		{
			string cat = category.Name;
			List<int> split = SplitSlotIndexes(state, cat);
			if (split.Count >= 2 && (cat == "Coolers" || cat == "Mining"))
			{
				for (int i = 0; i < split.Count; i++)
				{
					columns.Add(SlotColumn(state, cat, split[i], i + 1));
				}
				continue;
			}
			category.Cat = cat;
			category.SlotIndex = -1;
			columns.Add(category);
		}
		return columns;
	}

	private static List<int> SplitSlotIndexes(LoadoutState state, string cat)
	{
		List<int> list = new List<int>();
		if (state == null)
		{
			return list;
		}
		for (int i = 0; i < state.Slots.Count; i++)
		{
			LoadoutSlot slot = state.Slots[i];
			if (!slot.Item.HasValue || !CatOf.ContainsKey(slot.Type) || CatOf[slot.Type] != cat)
			{
				continue;
			}
			if (slot.Type == "WeaponGun")
			{
				continue;
			}
			if (Range(slot.Item)[1] <= 0.0)
			{
				continue;
			}
			list.Add(i);
		}
		return list;
	}

	private static LoadoutCategory SlotColumn(LoadoutState state, string cat, int index, int number)
	{
		LoadoutSlot slot = state.Slots[index];
		double[] range = Range(slot.Item);
		bool modeDisabled = IsCategoryModeDisabled(state, cat);
		bool categoryOff = !modeDisabled && IsCategoryPoweredOff(state, cat);
		bool slotOff = !slot.Enabled;
		bool off = categoryOff || slotOff;
		string label = (cat == "Coolers" ? "Cooler " : "Mining ") + number;
		return new LoadoutCategory
		{
			Name = label,
			Cat = cat,
			SlotIndex = index,
			Pips = (off || modeDisabled) ? 0.0 : slot.Pips,
			Min = range[0],
			Max = range[1],
			Active = !off && !modeDisabled,
			PoweredOff = off,
			ModeDisabled = modeDisabled,
			Parts = 1
		};
	}

	public static bool SetSlotPips(LoadoutState state, int index, double target)
	{
		if (state == null || index < 0 || index >= state.Slots.Count)
		{
			return false;
		}
		LoadoutSlot slot = state.Slots[index];
		if (!SlotActive(state, slot))
		{
			return false;
		}
		double[] range = Range(slot.Item);
		double want = Math.Max(range[0], Math.Min(range[1], Math.Round(target)));
		bool changed = false;
		int guard = 0;
		while (guard++ < 200 && Math.Abs(slot.Pips - want) > 0.0001)
		{
			int delta = slot.Pips < want ? 1 : -1;
			if (!StepSlotPips(state, index, delta))
			{
				break;
			}
			changed = true;
		}
		return changed;
	}

	public static bool StepSlotPips(LoadoutState state, int index, int delta)
	{
		if (state == null || index < 0 || index >= state.Slots.Count || delta == 0)
		{
			return false;
		}
		LoadoutSlot slot = state.Slots[index];
		if (!SlotActive(state, slot))
		{
			return false;
		}
		double[] range = Range(slot.Item);
		if (delta > 0)
		{
			if (slot.Pips + 1.0 > range[1] + 0.0001)
			{
				return false;
			}
			if (PowerUsed(state) + 1.0 > PowerAvailable(state) + 0.0001)
			{
				return false;
			}
			slot.Pips += 1.0;
			return true;
		}
		if (slot.Pips - 1.0 < range[0] - 0.0001)
		{
			return false;
		}
		slot.Pips -= 1.0;
		return true;
	}

	public static bool CanStepSlot(LoadoutState state, int index, int delta)
	{
		if (state == null || index < 0 || index >= state.Slots.Count)
		{
			return false;
		}
		LoadoutSlot slot = state.Slots[index];
		if (!SlotActive(state, slot))
		{
			return false;
		}
		double[] range = Range(slot.Item);
		if (delta > 0)
		{
			return slot.Pips + 1.0 <= range[1] + 0.0001 && PowerUsed(state) + 1.0 <= PowerAvailable(state) + 0.0001;
		}
		return slot.Pips - 1.0 >= range[0] - 0.0001;
	}

	public static bool ToggleSplitSlot(LoadoutState state, int index)
	{
		if (state == null || index < 0 || index >= state.Slots.Count)
		{
			return false;
		}
		LoadoutSlot slot = state.Slots[index];
		if (slot.Type != "Cooler" && slot.Type != "WeaponMining")
		{
			return false;
		}
		string cat = CatOf[slot.Type];
		if (IsCategoryModeDisabled(state, cat))
		{
			return false;
		}
		if (IsCategoryPoweredOff(state, cat))
		{
			SetCategoryPower(state, cat, true);
			for (int i = 0; i < state.Slots.Count; i++)
			{
				LoadoutSlot other = state.Slots[i];
				if (other.Item.HasValue && CatOf.ContainsKey(other.Type) && CatOf[other.Type] == cat)
				{
					other.Enabled = i == index;
					if (!other.Enabled)
					{
						other.Pips = 0.0;
					}
				}
			}
			if (SlotActive(state, slot))
			{
				slot.Pips = Range(slot.Item)[0];
			}
			ClampToAvailable(state);
			return true;
		}
		return SetSlotEnabled(state, index, !slot.Enabled);
	}

	public static void AutoAllocate(LoadoutState state)
	{
		PipsDefault(state);
	}

	public static void ResetToStock(LoadoutPlanDb db, LoadoutState state)
	{
		if (state == null)
		{
			return;
		}
		state.Mode = "shields";
		state.PoweredOff.Clear();
		state.SavedPips.Clear();
		foreach (LoadoutSlot slot in state.Slots)
		{
			slot.Item = slot.Stock;
			slot.Modules = new List<JsonElement?>(slot.StockModules ?? new List<JsonElement?>());
			slot.Quality = new Dictionary<string, int>();
			slot.Enabled = true;
			slot.Pips = 0.0;
		}
		PipsDefault(state);
	}

	public static bool SetSlotEnabled(LoadoutState state, int index, bool enabled)
	{
		if (state == null || index < 0 || index >= state.Slots.Count)
		{
			return false;
		}
		LoadoutSlot slot = state.Slots[index];
		if (slot.Type != "Cooler" && slot.Type != "PowerPlant" && slot.Type != "WeaponMining")
		{
			return false;
		}
		slot.Enabled = enabled;
		if (!enabled)
		{
			slot.Pips = 0.0;
		}
		else if (SlotActive(state, slot))
		{
			slot.Pips = Range(slot.Item)[0];
		}
		ClampToAvailable(state);
		return true;
	}

	public static bool SetCategoryPips(LoadoutState state, string cat, double target)
	{
		if (state == null || string.IsNullOrEmpty(cat) || IsCategoryModeDisabled(state, cat) || IsCategoryPoweredOff(state, cat))
		{
			return false;
		}
		List<LoadoutCategory> cats = Categories(state);
		LoadoutCategory match = cats.FirstOrDefault(c => string.Equals(c.Name, cat, StringComparison.OrdinalIgnoreCase));
		if (match == null)
		{
			return false;
		}
		double want = Math.Max(match.Min, Math.Min(match.Max, Math.Round(target)));
		int guard = 0;
		bool changed = false;
		while (guard++ < 400)
		{
			LoadoutCategory now = Categories(state).FirstOrDefault(c => string.Equals(c.Name, cat, StringComparison.OrdinalIgnoreCase));
			if (now == null)
			{
				break;
			}
			if (now.Pips + 0.0001 < want)
			{
				if (!StepPips(state, cat, 1))
				{
					break;
				}
				changed = true;
			}
			else if (now.Pips - 0.0001 > want)
			{
				if (!StepPips(state, cat, -1))
				{
					break;
				}
				changed = true;
			}
			else
			{
				break;
			}
		}
		return changed;
	}

	private static void ClampToAvailable(LoadoutState state)
	{
		int guard = 0;
		while (PowerUsed(state) > PowerAvailable(state) + 0.0001 && guard++ < 400)
		{
			bool stepped = false;
			foreach (string cat in Cats)
			{
				if (StepPips(state, cat, -1))
				{
					stepped = true;
					break;
				}
			}
			if (!stepped)
			{
				break;
			}
		}
	}

	public static void PipsDefault(LoadoutState state)
	{
		foreach (LoadoutSlot slot in state.Slots)
		{
			slot.Pips = (SlotActive(state, slot) ? Range(slot.Item)[0] : 0.0);
		}
		int num = 0;
		bool flag = true;
		while (flag && num < 2000)
		{
			flag = false;
			string[] cats = Cats;
			foreach (string cat in cats)
			{
				if (StepPips(state, cat, 1))
				{
					flag = true;
				}
				num++;
			}
		}
	}

	public static bool StepPips(LoadoutState state, string cat, int delta)
	{
		LoadoutSlot loadoutSlot = null;
		foreach (LoadoutSlot slot in state.Slots)
		{
			if (!SlotActive(state, slot) || CatOf[slot.Type] != cat)
			{
				continue;
			}
			double[] array = Range(slot.Item);
			if (delta > 0)
			{
				if (!(slot.Pips + 1.0 > array[1] + 0.0001) && (loadoutSlot == null || slot.Pips - array[0] < loadoutSlot.Pips - Range(loadoutSlot.Item)[0]))
				{
					loadoutSlot = slot;
				}
			}
			else if (!(slot.Pips - 1.0 < array[0] - 0.0001) && (loadoutSlot == null || slot.Pips - array[0] > loadoutSlot.Pips - Range(loadoutSlot.Item)[0]))
			{
				loadoutSlot = slot;
			}
		}
		if (loadoutSlot == null)
		{
			return false;
		}
		if (delta > 0)
		{
			if (PowerUsed(state) + 1.0 > PowerAvailable(state) + 0.0001)
			{
				return false;
			}
			loadoutSlot.Pips += 1.0;
		}
		else
		{
			loadoutSlot.Pips -= 1.0;
		}
		return true;
	}

	public static bool CanStep(LoadoutState state, string cat, int delta)
	{
		foreach (LoadoutSlot slot in state.Slots)
		{
			if (SlotActive(state, slot) && !(CatOf[slot.Type] != cat))
			{
				double[] array = Range(slot.Item);
				if (delta > 0 && slot.Pips + 1.0 <= array[1] + 0.0001)
				{
					return PowerUsed(state) + 1.0 <= PowerAvailable(state) + 0.0001;
				}
				if (delta < 0 && slot.Pips - 1.0 >= array[0] - 0.0001)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static double SlotCoolant(LoadoutSlot slot)
	{
		if (slot.Type == "WeaponGun")
		{
			return WeaponDraw(slot, "co");
		}
		double[] array = Range(slot.Item);
		double[] array2 = Range(slot.Item, "co");
		if (array[1] <= array[0])
		{
			return array2[1];
		}
		double num = (slot.Pips - array[0]) / (array[1] - array[0]);
		if (num < 0.0)
		{
			num = 0.0;
		}
		if (num > 1.0)
		{
			num = 1.0;
		}
		return array2[0] + (array2[1] - array2[0]) * num;
	}

	public static CoolingResult Cooling(LoadoutState state, LoadoutQualityIndex quality = null)
	{
		double num = PowerUsed(state);
		double num2 = 0.0;
		foreach (LoadoutSlot slot in state.Slots)
		{
			if (!slot.Item.HasValue)
			{
				continue;
			}
			if (slot.Type == "Cooler")
			{
				if (IsCategoryPoweredOff(state, "Coolers") || !slot.Enabled)
				{
					continue;
				}
				JsonElement jsonElement = J.Get(slot.Item.Value, "gc");
				if (jsonElement.ValueKind == JsonValueKind.Number)
				{
					double[] array = Range(slot.Item);
					double num3 = 1.0;
					if (array[1] > 0.0)
					{
						num3 = slot.Pips / array[1];
					}
					num2 += jsonElement.GetDouble() * num3 * StatMult(quality, slot, "Coolant Rating");
				}
			}
			else
			{
				if (NoCoolant.Contains(slot.Type))
				{
					continue;
				}
				if (slot.Type == "WeaponGun")
				{
					if (!IsCategoryPoweredOff(state, "Weapons"))
					{
						num += WeaponDraw(slot, "co");
					}
				}
				else if (SlotActive(state, slot))
				{
					num += SlotCoolant(slot);
				}
			}
		}
		return new CoolingResult
		{
			Used = num,
			Capacity = num2
		};
	}

	public static double StatMult(LoadoutQualityIndex quality, LoadoutSlot slot, string label)
	{
		if (quality == null || slot == null)
		{
			return 1.0;
		}
		if (!QualityMults(quality, slot).TryGetValue(label, out var value))
		{
			return 1.0;
		}
		return value;
	}

	public static Dictionary<string, double> QualityMults(LoadoutQualityIndex quality, LoadoutSlot slot)
	{
		Dictionary<string, double> dictionary = new Dictionary<string, double>();
		if (quality == null || slot == null)
		{
			return dictionary;
		}
		foreach (QualityRow row in QualityRowsFor(quality, slot).Rows)
		{
			foreach (QualityEffect effect in row.Effects)
			{
				if (effect.Mult.HasValue)
				{
					dictionary[effect.Label] = (dictionary.TryGetValue(effect.Label, out var value) ? (value * effect.Mult.Value) : effect.Mult.Value);
				}
			}
		}
		return dictionary;
	}

	public static List<JsonElement> ModuleList(LoadoutPlanDb db)
	{
		if (db == null)
		{
			return new List<JsonElement>();
		}
		List<JsonElement> list = new List<JsonElement>();
		foreach (string key in db.Fit.Keys)
		{
			if (key.StartsWith("MiningModifier|"))
			{
				list.AddRange(db.Fit[key]);
			}
		}
		return list.OrderBy<JsonElement, string>((JsonElement x) => J.Str(x, "n"), StringComparer.OrdinalIgnoreCase).ToList();
	}

	public static string ModuleName(JsonElement? item)
	{
		if (!item.HasValue)
		{
			return "(empty)";
		}
		JsonElement e = J.Get(item.Value, "x");
		string text = (J.IsObj(e) ? J.Str(e, "kind") : "");
		if (!(text != ""))
		{
			return J.Str(item.Value, "n");
		}
		return "[" + text + "] " + J.Str(item.Value, "n");
	}

	public static bool SetModule(LoadoutState state, int index, int which, JsonElement? item)
	{
		LoadoutSlot loadoutSlot = state.Slots[index];
		if (which < 0 || which >= loadoutSlot.Modules.Count)
		{
			return false;
		}
		loadoutSlot.Modules[which] = item;
		return true;
	}

	public static string MiningModName(string key)
	{
		string text = key.Replace('_', ' ');
		if (text.Length <= 0)
		{
			return text;
		}
		char reference = char.ToUpperInvariant(text[0]);
		return string.Concat(new ReadOnlySpan<char>(ref reference), text.Substring(1));
	}

	private static string ModText(JsonElement md)
	{
		return string.Join(", ", from p in md.EnumerateObject()
			select MiningModName(p.Name) + " " + Fmt.Signed(J.NumOf(p.Value)) + "%");
	}

	public static Dictionary<string, double> MiningPassiveTotals(LoadoutSlot slot)
	{
		Dictionary<string, double> tot = new Dictionary<string, double>();
		if (slot == null || slot.Type != "WeaponMining" || !slot.Item.HasValue)
		{
			return tot;
		}
		Action<JsonElement> action = delegate(JsonElement md)
		{
			if (J.IsObj(md))
			{
				foreach (JsonProperty item in md.EnumerateObject())
				{
					tot[item.Name] = (tot.TryGetValue(item.Name, out var value) ? value : 0.0) + J.NumOf(item.Value);
				}
			}
		};
		JsonElement e = J.Get(slot.Item.Value, "x");
		if (J.IsObj(e))
		{
			action(J.Get(e, "mod"));
		}
		foreach (JsonElement? module in slot.Modules)
		{
			if (module.HasValue)
			{
				JsonElement e2 = J.Get(module.Value, "x");
				if (J.IsObj(e2) && J.Str(e2, "kind") != "Active")
				{
					action(J.Get(e2, "mod"));
				}
			}
		}
		return tot;
	}

	public static List<string> MiningLines(LoadoutSlot slot)
	{
		List<string> list = new List<string>();
		if (slot == null || slot.Type != "WeaponMining")
		{
			return list;
		}
		if (!slot.Item.HasValue)
		{
			list.Add("No mining head: choose a head under Swap to.");
			return list;
		}
		int count = slot.Modules.Count;
		list.Add("Mining modules: " + slot.Modules.Count((JsonElement? m) => m.HasValue) + " of " + count + " slots used.");
		int num = 0;
		foreach (JsonElement? module in slot.Modules)
		{
			num++;
			if (!module.HasValue)
			{
				list.Add("  Module " + num + ": empty");
				continue;
			}
			JsonElement e = J.Get(module.Value, "x");
			string text = "  Module " + num + ": " + ModuleName(module);
			if (J.IsObj(e))
			{
				JsonElement jsonElement = J.Get(e, "mod");
				if (J.IsObj(jsonElement))
				{
					text = text + " - " + ModText(jsonElement);
				}
				JsonElement v = J.Get(e, "pm");
				if (v.ValueKind == JsonValueKind.Number)
				{
					text = text + "; power modifier " + J.NumOf(v).ToString("0.###", CultureInfo.InvariantCulture);
				}
				JsonElement v2 = J.Get(e, "ch");
				if (v2.ValueKind == JsonValueKind.Number && v2.GetDouble() > 0.0)
				{
					text = text + "; " + J.Text(v2) + " uses of " + J.Str(e, "du") + " s";
				}
			}
			list.Add(text);
		}
		Dictionary<string, double> dictionary = MiningPassiveTotals(slot);
		if (dictionary.Count > 0)
		{
			list.Add("Passive total (head + passive modules, added up): " + string.Join(", ", dictionary.Select((KeyValuePair<string, double> kv) => MiningModName(kv.Key) + " " + Fmt.Signed(kv.Value) + "%")));
		}
		return list;
	}

	public static LoadoutQualityIndex ReadQualityIndex(string root)
	{
		LoadoutQualityIndex loadoutQualityIndex = new LoadoutQualityIndex();
		string path = Path.Combine(root, "data", "quality-snapshot.json");
		if (!File.Exists(path))
		{
			loadoutQualityIndex.Error = "data\\quality-snapshot.json is missing";
			return loadoutQualityIndex;
		}
		try
		{
			loadoutQualityIndex.Doc = J.ParseFile(path);
		}
		catch (Exception ex)
		{
			loadoutQualityIndex.Error = "data\\quality-snapshot.json could not be read (" + ex.Message + ")";
			return loadoutQualityIndex;
		}
		JsonElement e = J.Get(loadoutQualityIndex.Doc.RootElement, "recipes");
		if (J.IsObj(e))
		{
			foreach (JsonProperty item in e.EnumerateObject())
			{
				loadoutQualityIndex.Recipes[item.Name] = item.Value;
				string text = J.Str(item.Value, "uuid");
				if (text != "" && !loadoutQualityIndex.ByBp.ContainsKey(text))
				{
					loadoutQualityIndex.ByBp[text] = item.Name;
				}
			}
		}
		loadoutQualityIndex.Ok = loadoutQualityIndex.Recipes.Count > 0;
		if (!loadoutQualityIndex.Ok)
		{
			loadoutQualityIndex.Error = "data\\quality-snapshot.json has no recipes";
		}
		return loadoutQualityIndex;
	}

	public static JsonElement? QualityInfo(LoadoutQualityIndex lq, JsonElement? item)
	{
		if (lq == null || !lq.Ok || !item.HasValue)
		{
			return null;
		}
		string text = J.Str(item.Value, "bp");
		if (text == "" || !lq.ByBp.TryGetValue(text, out var value))
		{
			return null;
		}
		return lq.Recipes[value];
	}

	public static bool QualityPlaceholder(JsonElement mod)
	{
		List<JsonElement> list = (from s in J.Arr(mod, "seg")
			where s.ValueKind == JsonValueKind.Array
			select s).ToList();
		if (list.Count > 0)
		{
			foreach (JsonElement item in list)
			{
				JsonElement[] array = item.EnumerateArray().ToArray();
				if (array.Length < 4 || array[2].ValueKind == JsonValueKind.Null || array[3].ValueKind == JsonValueKind.Null || J.NumOf(array[2]) != 1.0 || J.NumOf(array[3]) != 1.0)
				{
					return false;
				}
			}
			return true;
		}
		double[] array2 = J.Nums(mod, "m");
		if (array2.Length < 2 || double.IsNaN(array2[0]) || double.IsNaN(array2[1]))
		{
			return true;
		}
		if (array2[0] == 1.0)
		{
			return array2[1] == 1.0;
		}
		return false;
	}

	public static double? QualityCurveMult(JsonElement mod, double quality)
	{
		if (QualityPlaceholder(mod))
		{
			return null;
		}
		List<double[]> list = (from s in J.Arr(mod, "seg")
			where s.ValueKind == JsonValueKind.Array
			select (from x in s.EnumerateArray()
				select J.NumOf(x)).ToArray()).ToList();
		if (list.Count > 0)
		{
			double[] array = null;
			foreach (double[] item in list)
			{
				if (quality >= item[0] && quality <= item[1])
				{
					array = item;
					break;
				}
			}
			if (array == null)
			{
				double[] array2 = null;
				int num = 0;
				double num2 = double.MaxValue;
				foreach (double[] item2 in list)
				{
					for (int i = 0; i <= 1; i++)
					{
						double num3 = Math.Abs(quality - item2[i]);
						if (num3 < num2)
						{
							num2 = num3;
							array2 = item2;
							num = i;
						}
					}
				}
				return array2[2 + num];
			}
			if (array[1] <= array[0])
			{
				return array[2];
			}
			return array[2] + (array[3] - array[2]) * (quality - array[0]) / (array[1] - array[0]);
		}
		double[] array3 = J.Nums(mod, "q");
		double[] array4 = J.Nums(mod, "m");
		double num4 = array3[0];
		double num5 = array3[1];
		double num6 = Math.Min(Math.Max(quality, num4), num5);
		if (num5 <= num4)
		{
			return array4[0];
		}
		return array4[0] + (array4[1] - array4[0]) * (num6 - num4) / (num5 - num4);
	}

	public static QualityRows QualityRowsFor(LoadoutQualityIndex lq, LoadoutSlot slot)
	{
		QualityRows qualityRows = new QualityRows();
		if (slot == null || !slot.Item.HasValue)
		{
			return qualityRows;
		}
		JsonElement? jsonElement = QualityInfo(lq, slot.Item);
		if (!jsonElement.HasValue)
		{
			if (J.Int(slot.Item.Value, "cr") == 0)
			{
				qualityRows.Status = "not craftable";
			}
			return qualityRows;
		}
		qualityRows.Status = "ok";
		foreach (JsonElement item in J.Arr(jsonElement.Value, "slots"))
		{
			if (!J.IsObj(item))
			{
				continue;
			}
			string text = J.Str(item, "slot");
			int value;
			int num = (slot.Quality.TryGetValue(text, out value) ? value : 500);
			List<QualityEffect> list = new List<QualityEffect>();
			foreach (JsonElement item2 in J.Arr(item, "mods"))
			{
				if (J.IsObj(item2))
				{
					double? mult = QualityCurveMult(item2, num);
					string text2 = ((!mult.HasValue) ? (J.Str(item2, "label") + ": effect unknown (no data yet)") : (J.Str(item2, "label") + " x" + Fmt.Mult(mult.Value)));
					list.Add(new QualityEffect
					{
						Label = J.Str(item2, "label"),
						Mult = mult,
						Text = text2
					});
				}
			}
			qualityRows.Rows.Add(new QualityRow
			{
				Slot = text,
				Input = J.Str(item, "input"),
				Value = num,
				Effects = list
			});
		}
		return qualityRows;
	}

	public static string Level(double used, double avail)
	{
		if (avail <= 0.0)
		{
			if (!(used > 0.0))
			{
				return "green";
			}
			return "red";
		}
		double num = used / avail;
		if (num <= 0.90001)
		{
			return "green";
		}
		if (num <= 1.00001)
		{
			return "amber";
		}
		return "red";
	}

	public static Readouts GetReadouts(LoadoutState state, LoadoutQualityIndex quality = null)
	{
		double num = PowerAvailable(state);
		double num2 = PowerUsed(state);
		string text = "Power: " + Fmt.Pips(num2) + " of " + Fmt.Pips(num) + " pips in use";
		List<LoadoutSlot> list = state.Slots.Where((LoadoutSlot s) => s.Type == "WeaponGun").ToList();
		if (list.Count > 0)
		{
			text = text + " (" + Fmt.Pips(list.Sum((LoadoutSlot s) => WeaponDraw(s))) + " for " + list.Count((LoadoutSlot s) => s.Item.HasValue) + " fitted guns; swap weapons to change it)";
		}
		if (state.Fixed > 0.0)
		{
			text = text + " (" + Fmt.Pips(state.Fixed) + " for " + string.Join(", ", state.FixedNames.Select((string x) => x.Replace("WeaponGun", "guns").Replace("Beam", " beam"))) + ", not adjustable here)";
		}
		string text2 = Level(num2, num);
		text = ((text2 == "red") ? (text + ". More than the power plants make!") : ((!(num - num2 < 0.5)) ? (text + ". " + Fmt.Pips(num - num2) + " free.") : (text + ". No free pips.")));
		CoolingResult coolingResult = Cooling(state, quality);
		string text3 = Level(coolingResult.Used, coolingResult.Capacity);
		string text4 = "Cooling (estimate): " + Fmt.Pips(coolingResult.Used) + " heat of " + Fmt.Pips(coolingResult.Capacity) + " cooler capacity";
		if (coolingResult.Capacity > 0.0)
		{
			text4 = text4 + " (" + (int)Math.Round(100.0 * coolingResult.Used / coolingResult.Capacity, MidpointRounding.ToEven) + "%)";
		}
		if (text3 == "red")
		{
			text4 += ". Running hot.";
		}
		List<LoadoutSlot> list2 = state.Slots.Where((LoadoutSlot s) => s.Type == "LifeSupportGenerator" && s.Item.HasValue).ToList();
		string level;
		string text5;
		if (list2.Count == 0)
		{
			level = "red";
			text5 = "Life support: none fitted.";
		}
		else if (list2.Count((LoadoutSlot s) => s.Pips > 0.0) == 0)
		{
			level = "red";
			text5 = "Life support: no power.";
		}
		else if (text2 == "red")
		{
			level = "amber";
			text5 = "Life support: on, but the ship wants more power than it makes.";
		}
		else
		{
			level = "green";
			text5 = "Life support: on (" + J.Str(list2[0].Item.Value, "n") + ", " + Fmt.Pips(list2[0].Pips) + " of " + Fmt.Pips(Range(list2[0].Item)[1]) + " pips).";
		}
		return new Readouts
		{
			Power = new Readout
			{
				Level = text2,
				Text = text,
				Used = num2,
				Avail = num
			},
			Cooling = new Readout
			{
				Level = text3,
				Text = text4,
				Used = coolingResult.Used,
				Avail = coolingResult.Capacity
			},
			Life = new Readout
			{
				Level = level,
				Text = text5
			}
		};
	}

	public static List<JsonElement> SwapList(LoadoutPlanDb db, LoadoutSlot slot)
	{
		if (db == null || slot == null)
		{
			return new List<JsonElement>();
		}
		if (slot.Type == "FlightController")
		{
			if (!slot.Stock.HasValue)
			{
				return new List<JsonElement>();
			}
			return new List<JsonElement> { slot.Stock.Value };
		}
		string key = slot.Type + "|" + slot.Size;
		if (!db.Fit.TryGetValue(key, out var value))
		{
			return new List<JsonElement>();
		}
		string text = (slot.Stock.HasValue ? J.Str(slot.Stock.Value, "u") : "");
		Dictionary<string, JsonElement> byName = new Dictionary<string, JsonElement>();
		List<string> list = new List<string>();
		foreach (JsonElement item in value.OrderBy<JsonElement, string>((JsonElement x) => J.Str(x, "n"), StringComparer.OrdinalIgnoreCase))
		{
			string text2 = J.Str(item, "n");
			if (!Regex.IsMatch(text2, "^[a-z0-9_]+$") || !(J.Str(item, "u") != text))
			{
				if (!byName.ContainsKey(text2))
				{
					byName[text2] = item;
					list.Add(text2);
				}
				else if (J.Str(item, "u") == text)
				{
					byName[text2] = item;
				}
			}
		}
		return list.Select((string nm) => byName[nm]).ToList();
	}

	public static void SetItem(LoadoutState state, int index, JsonElement? item)
	{
		LoadoutSlot loadoutSlot = state.Slots[index];
		loadoutSlot.Item = item;
		loadoutSlot.Quality = new Dictionary<string, int>();
		int count = ((item.HasValue && loadoutSlot.Type == "WeaponMining") ? ModuleSlots(item) : 0);
		loadoutSlot.Modules = Enumerable.Repeat<JsonElement?>(null, count).ToList();
		loadoutSlot.Pips = (SlotActive(state, loadoutSlot) ? Range(item)[0] : 0.0);
	}

	public static void SetMode(LoadoutState state, string mode)
	{
		state.Mode = mode;
		PipsDefault(state);
	}

	public static string ItemName(JsonElement? item)
	{
		if (!item.HasValue)
		{
			return "(empty)";
		}
		string text = J.Str(item.Value, "n");
		string text2 = J.Str(item.Value, "g");
		string text3 = J.Str(item.Value, "cl");
		List<string> list = new List<string>();
		if (text3 != "")
		{
			list.Add(text3);
		}
		if (text2 != "")
		{
			list.Add("grade " + text2);
		}
		if (list.Count > 0)
		{
			text = text + " (" + string.Join(", ", list) + ")";
		}
		return text;
	}

	public static List<string> ItemLines(JsonElement? item, Dictionary<string, double> mults = null)
	{
		if (!item.HasValue)
		{
			return new List<string> { "Nothing fitted." };
		}
		JsonElement value = item.Value;
		List<string> list = new List<string> { ItemName(value) };
		string text = J.Str(value, "t");
		if (TypeLabel.ContainsKey(text))
		{
			text = TypeLabel[text];
		}
		string text2 = J.Str(value, "m");
		list.Add(text + ", size " + J.Str(value, "s") + ((text2 != "") ? (", " + text2) : ""));
		if (J.Str(value, "t") == "WeaponGun")
		{
			JsonElement e = J.Get(value, "x");
			if (J.IsObj(e))
			{
				string text3 = J.Str(e, "dt");
				string text4 = J.Str(e, "wt");
				if (text3 != "")
				{
					list.Add("Damage type: " + text3 + ((text4 != "") ? (" (" + text4 + ")") : ""));
				}
			}
			list.Add("Weapon power draw: " + Fmt.Pips(Math.Max(Range(value)[0], Range(value)[1])) + " pips; coolant use: " + Fmt.Pips(Math.Max(Range(value, "co")[0], Range(value, "co")[1])));
		}
		double[] array = Range(value);
		if (array[1] > 0.0 && J.Str(value, "t") != "PowerPlant" && J.Str(value, "t") != "WeaponGun")
		{
			list.Add("Power pips: " + Fmt.Pips(array[0]) + " minimum (locked), " + Fmt.Pips(array[1]) + " maximum");
		}
		double[] array2 = Range(value, "co");
		if (array2[1] > 0.0)
		{
			list.Add("Coolant use: " + Fmt.Pips(array2[0]) + " to " + Fmt.Pips(array2[1]));
		}
		double value3;
		Func<string, double> mul = (string lab) => (mults == null || !mults.TryGetValue(lab, out value3)) ? 1.0 : value3;
		Func<double, string, string> func = delegate(double v, string lab)
		{
			double num = mul(lab);
			string text6 = Fmt.Pips(v * num);
			if (Math.Abs(num - 1.0) > 1E-05)
			{
				text6 = text6 + " (quality x" + Fmt.Mult(num) + ", stock " + Fmt.Pips(v) + ")";
			}
			return text6;
		};
		JsonElement jsonElement = J.Get(value, "gp");
		if (jsonElement.ValueKind == JsonValueKind.Number)
		{
			list.Add("Makes " + Fmt.Pips(jsonElement.GetDouble()) + " power pips");
		}
		JsonElement jsonElement2 = J.Get(value, "gc");
		if (jsonElement2.ValueKind == JsonValueKind.Number)
		{
			list.Add("Coolant generation: " + func(jsonElement2.GetDouble(), "Coolant Rating"));
		}
		JsonElement e2 = J.Get(value, "x");
		if (J.IsObj(e2))
		{
			JsonElement jsonElement3 = J.Get(e2, "hp");
			if (jsonElement3.ValueKind == JsonValueKind.Number)
			{
				list.Add("Shield strength: " + func(jsonElement3.GetDouble(), "Max. Shield Strength"));
			}
			JsonElement jsonElement4 = J.Get(e2, "regen");
			if (jsonElement4.ValueKind == JsonValueKind.Number)
			{
				list.Add("Shield regen: " + Fmt.Pips(jsonElement4.GetDouble()) + " per second");
			}
			JsonElement jsonElement5 = J.Get(e2, "speed");
			if (jsonElement5.ValueKind == JsonValueKind.Number)
			{
				list.Add("Quantum speed: " + func(jsonElement5.GetDouble() / 1000.0, "Quantum Speed") + " km/s");
			}
			JsonElement jsonElement6 = J.Get(e2, "fuel");
			if (jsonElement6.ValueKind == JsonValueKind.Number)
			{
				list.Add("Quantum fuel use: " + func(jsonElement6.GetDouble(), "Quantum Fuel Burn"));
			}
			JsonElement jsonElement7 = J.Get(e2, "scm");
			if (jsonElement7.ValueKind == JsonValueKind.Number)
			{
				list.Add("SCM speed " + Fmt.Pips(jsonElement7.GetDouble()) + " m/s, max " + Fmt.Pips(J.Num(e2, "max")) + " m/s");
			}
			double[] array3 = J.Nums(e2, "lp");
			if (array3.Length >= 2 && !double.IsNaN(array3[1]))
			{
				list.Add("Laser power: " + Fmt.Pips(array3[0]) + " to " + func(array3[1], "Laser Power"));
			}
			JsonElement v2 = J.Get(e2, "ms");
			if (v2.ValueKind == JsonValueKind.Number && J.Str(value, "t") == "WeaponMining")
			{
				list.Add("Module slots: " + J.Text(v2));
			}
			JsonElement jsonElement8 = J.Get(e2, "mod");
			if (J.IsObj(jsonElement8) && jsonElement8.EnumerateObject().Any())
			{
				list.Add("Modifiers: " + ModText(jsonElement8));
			}
		}
		string[] array4 = new string[3] { "Integrity", "Min. Assist Distance", "Max. Assist Distance" };
		foreach (string text5 in array4)
		{
			if (mults != null && mults.TryGetValue(text5, out var value2) && Math.Abs(value2 - 1.0) > 1E-05)
			{
				list.Add(text5 + ": quality x" + Fmt.Mult(value2));
			}
		}
		return list;
	}

	public static List<ShipChoice> ShipChoices(LoadoutPlanDb db, List<HangarRow> hangarRows)
	{
		List<ShipChoice> list = new List<ShipChoice>();
		HashSet<string> seen = new HashSet<string>();
		if (db == null || !db.Ok)
		{
			return list;
		}
		foreach (HangarRow item in hangarRows ?? new List<HangarRow>())
		{
			if (item == null || !item.Ship.HasValue || item.Group == "concept")
			{
				continue;
			}
			foreach (JsonElement item2 in J.Arr(item.Ship.Value, "codes"))
			{
				string text = J.Text(item2);
				if (!(text == ""))
				{
					string text2 = text.ToLowerInvariant();
					if (db.Ships.ContainsKey(text2) && !seen.Contains(text2))
					{
						seen.Add(text2);
						list.Add(new ShipChoice
						{
							Label = "[Hangar] " + J.Str(db.Ships[text2], "name"),
							Key = text2,
							Owned = true
						});
						break;
					}
				}
			}
		}
		list = list.OrderBy<ShipChoice, string>((ShipChoice x) => x.Label, StringComparer.OrdinalIgnoreCase).ToList();
		List<ShipChoice> collection = (from k in db.Ships.Keys
			where !seen.Contains(k)
			select new ShipChoice
			{
				Label = J.Str(db.Ships[k], "name"),
				Key = k,
				Owned = false
			}).OrderBy<ShipChoice, string>((ShipChoice x) => x.Label, StringComparer.OrdinalIgnoreCase).ThenBy<ShipChoice, string>((ShipChoice x) => x.Key, StringComparer.Ordinal).ToList();
		list.AddRange(collection);
		return list;
	}

	private static string Q(string s)
	{
		return JsonSerializer.Serialize(s ?? "");
	}

	public static string ToPresetJson(LoadoutState state, string name)
	{
		List<string> list = new List<string>();
		foreach (LoadoutSlot s in state.Slots)
		{
			string s2 = (s.Item.HasValue ? J.Str(s.Item.Value, "u") : "");
			IEnumerable<string> values = s.Modules.Select((JsonElement? m) => Q(m.HasValue ? J.Str(m.Value, "u") : ""));
			IEnumerable<string> values2 = from k in s.Quality.Keys.OrderBy<string, string>((string x) => x, StringComparer.Ordinal)
				select Q(k) + ":" + s.Quality[k];
			list.Add("{\"u\":" + Q(s2) + ",\"p\":" + s.Pips.ToString(CultureInfo.InvariantCulture) + ",\"en\":" + (s.Enabled ? "1" : "0") + ",\"md\":[" + string.Join(",", values) + "],\"q\":{" + string.Join(",", values2) + "}}");
		}
		string text = ((state.PoweredOff.Count > 0) ? (",\"off\":[" + string.Join(",", state.PoweredOff.OrderBy<string, string>((string x) => x, StringComparer.OrdinalIgnoreCase).Select(Q)) + "]") : "");
		return "{\"name\":" + Q((name ?? "").Trim()) + ",\"ship\":" + Q(state.Key) + ",\"mode\":" + Q(state.Mode) + ",\"saved\":" + Q(DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) + text + ",\"slots\":[" + string.Join(",", list) + "]}";
	}

	public static List<JsonElement> ReadPresets(string path, out JsonDocument doc)
	{
		doc = null;
		if (!File.Exists(path))
		{
			return new List<JsonElement>();
		}
		try
		{
			doc = J.ParseFile(path);
		}
		catch
		{
			return new List<JsonElement>();
		}
		return (from p in J.Arr(doc.RootElement, "presets")
			where J.IsObj(p) && J.Str(p, "name") != "" && J.Str(p, "ship") != ""
			select p).ToList();
	}

	public static List<string> SetPresetList(IEnumerable<string> list, string presetJson)
	{
		using JsonDocument jsonDocument = J.ParseText(presetJson);
		string text = J.Str(jsonDocument.RootElement, "ship");
		string text2 = J.Str(jsonDocument.RootElement, "name").ToLowerInvariant();
		List<string> list2 = new List<string>();
		foreach (string item in list ?? Enumerable.Empty<string>())
		{
			using JsonDocument jsonDocument2 = J.ParseText(item);
			if (!(J.Str(jsonDocument2.RootElement, "ship") == text) || !(J.Str(jsonDocument2.RootElement, "name").ToLowerInvariant() == text2))
			{
				list2.Add(item);
			}
		}
		list2.Add(presetJson);
		return list2;
	}

	public static void SavePresets(string path, IEnumerable<string> presets)
	{
		string newLine = Environment.NewLine;
		List<string> list = presets.ToList();
		string text = ((list.Count > 0) ? (newLine + "    " + string.Join("," + newLine + "    ", list) + newLine + "  ") : "");
		SettingsStore.WriteTextSafe(path, "{" + newLine + "  \"_help\": " + Q("Your saved loadouts from the SC Tools Loadout window. Planner only, nothing here changes the game.") + "," + newLine + "  \"presets\": [" + text + "]" + newLine + "}" + newLine);
	}

	public static LoadoutState RestorePreset(LoadoutPlanDb db, JsonElement? preset)
	{
		if (!preset.HasValue || db == null)
		{
			return null;
		}
		JsonElement value = preset.Value;
		LoadoutState loadoutState = NewState(db, J.Str(value, "ship"));
		if (loadoutState == null)
		{
			return null;
		}
		if (J.Str(value, "mode") == "quantum")
		{
			loadoutState.Mode = "quantum";
		}
		foreach (JsonElement item in J.Arr(value, "off"))
		{
			string text = J.Text(item).Trim();
			if (text != "")
			{
				loadoutState.PoweredOff.Add(text);
			}
		}
		List<JsonElement> list = J.List(value, "slots");
		for (int i = 0; i < loadoutState.Slots.Count && i < list.Count; i++)
		{
			JsonElement e = list[i];
			string text2 = J.Str(e, "u");
			JsonElement value2;
			if (text2 == "")
			{
				SetItem(loadoutState, i, null);
			}
			else if (db.ByUuid.TryGetValue(text2, out value2) && J.Str(value2, "t") == loadoutState.Slots[i].Type && J.Int(value2, "s") == loadoutState.Slots[i].Size)
			{
				SetItem(loadoutState, i, value2);
			}
			if (J.Has(e, "en"))
			{
				loadoutState.Slots[i].Enabled = J.Int(e, "en") != 0;
			}
			List<JsonElement> list2 = J.List(e, "md");
			for (int j = 0; j < loadoutState.Slots[i].Modules.Count && j < list2.Count; j++)
			{
				string text3 = J.Text(list2[j]);
				loadoutState.Slots[i].Modules[j] = ((text3 != "" && db.ByUuid.TryGetValue(text3, out var value3)) ? new JsonElement?(value3) : null);
			}
			JsonElement e2 = J.Get(e, "q");
			if (!J.IsObj(e2))
			{
				continue;
			}
			foreach (JsonProperty item2 in e2.EnumerateObject())
			{
				int num = (int)J.NumOf(item2.Value);
				if (num >= 1 && num <= 1000)
				{
					loadoutState.Slots[i].Quality[item2.Name] = num;
				}
			}
		}
		foreach (LoadoutSlot slot in loadoutState.Slots)
		{
			slot.Pips = (SlotActive(loadoutState, slot) ? Range(slot.Item)[0] : 0.0);
		}
		Dictionary<int, double> dictionary = new Dictionary<int, double>();
		for (int k = 0; k < loadoutState.Slots.Count && k < list.Count; k++)
		{
			dictionary[k] = J.Num(list[k], "p");
		}
		bool flag = true;
		while (flag)
		{
			flag = false;
			for (int l = 0; l < loadoutState.Slots.Count; l++)
			{
				LoadoutSlot loadoutSlot = loadoutState.Slots[l];
				if (dictionary.ContainsKey(l) && SlotActive(loadoutState, loadoutSlot))
				{
					double[] array = Range(loadoutSlot.Item);
					if (loadoutSlot.Pips + 1.0 <= Math.Min(array[1], dictionary[l]) + 0.0001 && PowerUsed(loadoutState) + 1.0 <= PowerAvailable(loadoutState) + 0.0001)
					{
						loadoutSlot.Pips += 1.0;
						flag = true;
					}
				}
			}
		}
		return loadoutState;
	}

	public static StripSettings ReadStripSettings(string path)
	{
		StripSettings stripSettings = new StripSettings();
		if (!File.Exists(path))
		{
			return stripSettings;
		}
		try
		{
			stripSettings.Doc = J.ParseFile(path);
		}
		catch
		{
			return stripSettings;
		}
		JsonElement rootElement = stripSettings.Doc.RootElement;
		bool? flag = J.Bool(rootElement, "show");
		if (flag.HasValue)
		{
			bool valueOrDefault = flag.GetValueOrDefault();
			stripSettings.Show = valueOrDefault;
		}
		JsonElement v = J.Get(rootElement, "monitor");
		if (v.ValueKind != 0 && v.ValueKind != JsonValueKind.Null)
		{
			string text = J.Text(v).Trim();
			if (Regex.IsMatch(text, "^\\d+$"))
			{
				stripSettings.Monitor = text;
			}
			else if (Regex.IsMatch(text, "^\\s*game\\s*$"))
			{
				stripSettings.Monitor = "game";
			}
		}
		JsonElement jsonElement = J.Get(rootElement, "last");
		if (J.IsObj(jsonElement) && J.Str(jsonElement, "ship") != "")
		{
			stripSettings.Last = jsonElement;
		}
		return stripSettings;
	}

	public static void SaveStripSettings(string path, bool show, string monitor, string lastJson)
	{
		string text = ((monitor != null && Regex.IsMatch(monitor, "^\\d+$")) ? monitor : "\"game\"");
		string newLine = Environment.NewLine;
		SettingsStore.WriteTextSafe(path, "{" + newLine + "  \"_help\": " + Q("The top overlay strip of the SC Tools Loadout planner: Show overlay strip on or off, the monitor, and the last planned loadout it shows. Planner values only, nothing here changes the game.") + "," + newLine + "  \"show\": " + (show ? "true" : "false") + "," + newLine + "  \"monitor\": " + text + "," + newLine + "  \"last\": " + (string.IsNullOrEmpty(lastJson) ? "null" : lastJson) + newLine + "}" + newLine);
	}

	public static StripData GetStripData(LoadoutState state, LoadoutQualityIndex quality, string presetName)
	{
		if (state == null)
		{
			return null;
		}
		Readouts readouts = GetReadouts(state, quality);
		int num = ((readouts.Cooling.Avail > 0.0) ? ((int)Math.Round(100.0 * readouts.Cooling.Used / readouts.Cooling.Avail, MidpointRounding.ToEven)) : (-1));
		int lifePct = -1;
		List<LoadoutSlot> list = state.Slots.Where((LoadoutSlot s) => s.Type == "LifeSupportGenerator" && s.Item.HasValue).ToList();
		if (list.Count > 0)
		{
			double num2 = Range(list[0].Item)[1];
			lifePct = ((!(num2 > 0.0)) ? ((list[0].Pips > 0.0) ? 100 : 0) : ((int)Math.Round(100.0 * Math.Min(1.0, list[0].Pips / num2), MidpointRounding.ToEven)));
		}
		string lifeText = "NONE";
		string level = readouts.Life.Level;
		if (list.Count > 0)
		{
			lifeText = ((level == "red") ? "OFF" : ((level == "amber") ? "LOW" : "OK"));
		}
		return new StripData
		{
			Ship = state.Name,
			Preset = (presetName ?? "").Trim(),
			CoolPct = num,
			CoolLevel = readouts.Cooling.Level,
			CoolText = ((num >= 0) ? (num + "%") : "-"),
			LifePct = lifePct,
			LifeLevel = level,
			LifeText = lifeText
		};
	}

	public static double StripBar(int pct)
	{
		if (pct > 0)
		{
			if (pct < 100)
			{
				return (double)pct / 100.0;
			}
			return 1.0;
		}
		return 0.0;
	}
}
