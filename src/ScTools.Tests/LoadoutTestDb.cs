using System;
using System.IO;
using ScTools.Core;
using Xunit;

namespace ScTools.Tests;

internal static class LoadoutTestDb
{
	public static LoadoutPlanDb Load()
	{
		LoadoutPlanDb db = Loadout.ReadPlanDb(FindPlanPath());
		Assert.True(db.Ok, db.Error);
		return db;
	}

	private static string FindPlanPath()
	{
		string localPath = "/workspace/prg-sc-tools-local/data/loadout-planner.json";
		if (File.Exists(localPath))
		{
			return localPath;
		}

		DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
		while (dir != null)
		{
			string candidate = Path.Combine(dir.FullName, "data", "loadout-planner.json");
			if (File.Exists(candidate))
			{
				return candidate;
			}
			dir = dir.Parent;
		}

		return Path.Combine("data", "loadout-planner.json");
	}
}
