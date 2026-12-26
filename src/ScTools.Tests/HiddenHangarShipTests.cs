using System;
using System.IO;
using System.Linq;
using ScTools.Core;
using Xunit;

namespace ScTools.Tests;

public class HiddenHangarShipTests
{
	[Theory]
	[InlineData("2/11/2026")]
	[InlineData("02/11/2026")]
	[InlineData("02112026")]
	[InlineData(" 2/11/2026 ")]
	public void UnlockQueriesMatch(string query)
	{
		Assert.True(HiddenHangarShip.IsUnlockQuery(query));
	}

	[Theory]
	[InlineData("")]
	[InlineData("DAT-0211")]
	[InlineData("Salvages Menace")]
	[InlineData("2/11/2025")]
	public void OrdinaryQueriesStayHidden(string query)
	{
		Assert.False(HiddenHangarShip.IsUnlockQuery(query));
	}

	[Theory]
	[InlineData("ingame")]
	[InlineData("wikelo")]
	[InlineData("exec")]
	public void HiddenShipIsSavedAsPledgedAndSurvivesWipes(string chosenGroup)
	{
		HangarData data = new HangarData();
		Assert.True(Hangar.AddManual(data, chosenGroup, "02/11/2026", out string error, "ignored"));
		Assert.Equal("", error);
		Assert.Empty(data.Manual[chosenGroup]);
		HangarManual saved = data.Manual["pledged"].Single();
		Assert.Equal("DAT-0211", saved.Name);
		Assert.Equal("Salvages Menace", saved.CustomName);
		Assert.Equal("2/11/2026", saved.PledgeDate);
		Assert.True(saved.Lti);
		Assert.Equal(HiddenHangarShip.Notes, saved.Notes);

		data.Manual["ingame"].Add(new HangarManual { Id = "a", Name = "Cutlass Black" });
		data.Manual["wikelo"].Add(new HangarManual { Id = "b", Name = "Cutlass Black" });
		data.Manual["exec"].Add(new HangarManual { Id = "c", Name = "Cutlass Black" });
		data.Import = new HangarImport();
		data.Import.Items.Add(new HangarItem { Name = "Aurora Mk I" });

		data.Manual["ingame"].Clear();
		data.Manual["wikelo"].Clear();
		data.Manual["exec"].Clear();
		data.Import = null;

		string path = Path.Combine(Path.GetTempPath(), "hangar-hidden-" + Guid.NewGuid().ToString("N") + ".json");
		try
		{
			File.WriteAllText(path, Hangar.ToJson(data));
			HangarData loaded = Hangar.ReadHangar(path, out string readError);
			Assert.Equal("", readError);
			HangarManual again = loaded.Manual["pledged"].Single();
			Assert.Equal("DAT-0211", again.Name);
			Assert.Equal("Salvages Menace", again.CustomName);
			Assert.Equal("2/11/2026", again.PledgeDate);
			Assert.True(again.Lti);
			Assert.Equal(HiddenHangarShip.Notes, again.Notes);

			var rows = Hangar.Rows(null, null, null, loaded);
			HangarRow row = rows.Single(r => r.Name == "DAT-0211");
			Assert.Equal("pledged", row.Group);
			Assert.Equal("Pledged", row.GroupLabel);
			Assert.Contains("Salvages Menace", row.Title);
			Assert.True(row.Ship.HasValue);
			Assert.Equal("∞", J.Str(row.Ship.Value, "shield"));
			Assert.Contains("2/11/2026", row.PledgeDates);
			Assert.Equal(1, row.LtiYes);
			Assert.Contains(HiddenHangarShip.Notes, row.Notes);
			Assert.Contains(HiddenHangarShip.DetailLines(), line => line.Contains("Shield: ∞"));
		}
		finally
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
	}

	[Fact]
	public void ExistingHiddenShipUnderBoughtInGameMovesToPledgedOnLoad()
	{
		string path = Path.Combine(Path.GetTempPath(), "hangar-old-" + Guid.NewGuid().ToString("N") + ".json");
		try
		{
			File.WriteAllText(path, "{\"manual\":{\"ingame\":[{\"id\":\"abc\",\"name\":\"DAT-0211\",\"customName\":\"Salvages Menace\"}],\"wikelo\":[],\"exec\":[]}}");
			HangarData loaded = Hangar.ReadHangar(path, out string error);
			Assert.Equal("", error);
			Assert.Empty(loaded.Manual["ingame"]);
			HangarManual moved = loaded.Manual["pledged"].Single();
			Assert.Equal("DAT-0211", moved.Name);
			Assert.Equal("2/11/2026", moved.PledgeDate);
			Assert.True(moved.Lti);
		}
		finally
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
	}
}
