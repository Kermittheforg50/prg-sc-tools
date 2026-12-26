using System;
using System.Collections.Generic;
using System.Text.Json;

namespace ScTools.Core;

// Hidden dedication ship Easter egg.
public static class HiddenHangarShip
{
	public const string Name = "DAT-0211";

	public const string CustomName = "Salvages Menace";

	public const string PledgeDate = "2/11/2026";

	public const string Notes = "Commissioned 2/9/2026. Built for exploring the vastness of space as a team. Thanks for flying with me";

	public const string StatusLabel = "Always Flight Ready";

	private static readonly JsonDocument Doc = JsonDocument.Parse("""
	{
	  "name": "DAT-0211",
	  "full": "DAT-0211",
	  "codes": ["PRG_DAT-0211"],
	  "mfr": "Promethean Recovery Group",
	  "mfrCode": "PRG",
	  "matrixName": "DAT-0211",
	  "size": "Command Cruiser",
	  "status": "flight-ready",
	  "statusLabel": "Always Flight Ready",
	  "scm": 211,
	  "nav": 2026,
	  "cargo": 2026,
	  "crewMin": 2,
	  "crewMax": 2,
	  "career": "Pathfinder",
	  "role": "Memory-Maker",
	  "guns": [
	    "2x \u0022Got Your Six\u0022 Escort Turrets (S10)",
	    "2x \u0022No One Flies Alone\u0022 Defense Cannons (S10)",
	    "2x \u0022Bad Joke\u0022 Repeaters (S10)",
	    "1x Endless Coffee Dispenser (S4)",
	    "2x \u0022Stargazer\u0022 Beacon Arrays (S10)"
	  ],
	  "missiles": 2,
	  "shield": "∞",
	  "vehicle": false,
	  "src": "hidden"
	}
	""");

	public static JsonElement Ship => Doc.RootElement;

	public static bool IsShipName(string name)
	{
		return string.Equals((name ?? "").Trim(), Name, StringComparison.OrdinalIgnoreCase);
	}

	public static bool IsUnlockQuery(string query)
	{
		string text = (query ?? "").Trim();
		return text.Equals("2/11/2026", StringComparison.OrdinalIgnoreCase)
			|| text.Equals("02/11/2026", StringComparison.OrdinalIgnoreCase)
			|| text.Equals("02112026", StringComparison.OrdinalIgnoreCase);
	}

	public static bool IsAddName(string name)
	{
		return IsShipName(name) || IsUnlockQuery(name);
	}

	public static List<string> DetailLines()
	{
		return new List<string>
		{
			"Maker: Promethean Recovery Group (PRG)",
			"Size: Command Cruiser",
			"Status: Always Flight Ready",
			"Career: Pathfinder",
			"Role: Memory-Maker",
			"Crew: 2–2",
			"Cargo: 2026 SCU",
			"Speed: SCM 211 m/s, nav 2026 m/s",
			"Shield: ∞",
			"Missiles: 2",
			"Weapons:",
			"  2x \"Got Your Six\" Escort Turrets (S10)",
			"  2x \"No One Flies Alone\" Defense Cannons (S10)",
			"  2x \"Bad Joke\" Repeaters (S10)",
			"  1x Endless Coffee Dispenser (S4)",
			"  2x \"Stargazer\" Beacon Arrays (S10)"
		};
	}
}
