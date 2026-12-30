using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using ScTools.Core;
using Xunit;
using Xunit.Abstractions;

namespace ScTools.Tests;

public sealed class RepTrackerTests
{
    private readonly ITestOutputHelper output;

    public RepTrackerTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    private static string RepoRoot()
    {
        string dir = AppContext.BaseDirectory;
        for (int i = 0; i < 8; i++)
        {
            if (File.Exists(Path.Combine(dir, "SC-Tools.sln")))
                return dir;
            dir = Directory.GetParent(dir)?.FullName ?? dir;
        }
        return "/workspace/prg-sc-tools-local";
    }

    [Fact]
    public void RepContractsJson_LoadsAllFactionsLaddersContractsAndPresets()
    {
        var db = RepDb.Load(RepoRoot());
        Assert.NotNull(db);
        Assert.True(db.Factions.Count >= 17, "Expected at least 17 factions");
        Assert.True(db.Ladders.Count >= 6, "Expected all 6 ladder definitions");
        Assert.True(db.Contracts.Count >= 15, "Expected bundled contracts");
        Assert.Contains(db.GoalPresets, p => p.Id == "misc-pelican");

        var hockrow = db.FindFaction("hockrow-agency");
        Assert.NotNull(hockrow);
        Assert.Equal(4800, db.GetThreshold(hockrow, 4)); // Veteran Contractor
        Assert.Equal("Veteran Contractor", db.GetRankName(hockrow, 4));

        var merc = db.FindFaction("mercenary-guild");
        Assert.NotNull(merc);
        Assert.Equal(5050, db.GetThreshold(merc, 5)); // Head Contractor
    }

    [Fact]
    public void RepDb_RankAndPctMath_AndFuzzyOcrMatching()
    {
        var db = RepDb.Load(RepoRoot());
        var store = new RepStandingStore();

        var st = RepDb.SetFromRankAndPct(db, store, "hockrow-agency", 0, 58.0, "scan");
        Assert.Equal(0, st.RankIndex);
        Assert.InRange(st.EstimatedRep, 200, 206); // ~203 out of 350

        var after = RepDb.AddRep(db, store, "hockrow-agency", 175, "manual");
        Assert.Equal(1, after.RankIndex); // Crossed 350 into Jr. Contractor!
        Assert.InRange(after.EstimatedRep, 375, 381);

        Assert.Equal("hockrow-agency", RepDb.MatchFactionByText(db, "HOCKROW AGENCY")?.Id);
        Assert.Equal("bounty-hunters-guild", RepDb.MatchFactionByText(db, "BOUNTY HUNTERS GUILD")?.Id);
        Assert.Equal("intersec-defense-solutions", RepDb.MatchFactionByText(db, "INTERSEC DEFENSE SOLUT1ONS")?.Id);
        Assert.Equal("recco-battaglia", RepDb.MatchFactionByText(db, "RECCO BATTAGLIA")?.Id);
    }

    [Fact]
    public void RepPlanner_MiscPelican_SmallShipAndLargeShipRoutes_ExactRunCounts()
    {
        var db = RepDb.Load(RepoRoot());
        var baseZero = new RepStandingStore();

        var smallPlan = RepPlanner.PlanPreset(db, baseZero, "misc-pelican", "small-ship");
        Assert.False(smallPlan.AllMet);
        Assert.Equal(53, smallPlan.TotalRuns); // 25 Merc/Hockrow + 28 Red Wind

        var largePlan = RepPlanner.PlanPreset(db, baseZero, "misc-pelican", "large-ship");
        Assert.False(largePlan.AllMet);
        Assert.Equal(49, largePlan.TotalRuns); // 25 Merc/Hockrow + 24 Covalex

        // Verify custom single-faction target
        var custom = RepPlanner.PlanCustomTarget(db, baseZero, "hockrow-agency", 1); // 350 rep
        Assert.Equal(2, custom.TotalRuns); // 2 x 175 = 350
    }

    [Fact]
    public void RepLogWatcher_ParsesContractCompletions()
    {
        var db = RepDb.Load(RepoRoot());
        string sample = "<2026-12-28T18:10:00.000Z> [Notice] <MissionCompleted> Contract 'Stolen Item Recovery' completed\n" +
                        "<2026-12-28T18:22:00.000Z> [Notice] <EndMission> 'Lost Shipment Recovery' status=Success\n" +
                        "<2026-12-28T18:23:00.000Z> [Notice] Unrelated log line";
        var matches = RepLogWatcher.ParseCompletionLines(sample, db);
        Assert.Equal(2, matches.Count);
        Assert.Equal("hockrow-stolen-item-recovery", matches[0].Contract.Id);
        Assert.Equal("redwind-lost-shipment-recovery", matches[1].Contract.Id);
    }

    [Fact]
    public void RepContractsJson_FullCatalog_Has50Factions5GuildsAnd1270Contracts()
    {
        var db = RepDb.Load(RepoRoot());
        Assert.Equal(53, db.Factions.Count);
        Assert.Equal(5, db.Factions.Count(f => string.Equals(f.Category, "Guild", StringComparison.OrdinalIgnoreCase)));
        Assert.Equal(1270, db.Contracts.Count);

        // Every faction, including ones with zero contracts, can be planned without throwing.
        var store = new RepStandingStore();
        foreach (var f in db.Factions)
        {
            var ranks = db.GetRanks(f);
            int target = Math.Max(0, ranks.Count - 1);
            var plan = RepPlanner.PlanCustomTarget(db, store, f.Id, target);
            Assert.NotNull(plan);
            Assert.NotNull(plan.Steps);
        }
    }

    [Fact]
    public void RepLogWatcher_PrefersLongestMostSpecificContractMatch()
    {
        var db = RepDb.Load(RepoRoot());
        int wrong = 0;
        var misses = new List<string>();
        foreach (var c in db.Contracts)
        {
            string line = $"<2026-12-28T18:10:00.000Z> [Notice] <MissionCompleted> Contract '{c.Name}' completed";
            var matches = RepLogWatcher.ParseCompletionLines(line, db);
            if (matches.Count != 1 || matches[0].Contract.Id != c.Id)
            {
                // Two contracts share the placeholder title "[title]"/"[Title]"; either is acceptable there.
                if (string.Equals(c.Name, "[title]", StringComparison.OrdinalIgnoreCase) && matches.Count == 1 &&
                    string.Equals(matches[0].Contract.Name, "[title]", StringComparison.OrdinalIgnoreCase))
                    continue;
                wrong++;
                misses.Add($"{c.Id} '{c.Name}' -> {(matches.Count == 1 ? matches[0].Contract.Id : matches.Count.ToString())}");
            }
        }
        output.WriteLine(string.Join("\n", misses));
        Assert.Equal(0, wrong);

        // Short legacy tokens still match when they stand alone as whole tokens...
        var ert = RepLogWatcher.ParseCompletionLines("[Notice] <MissionCompleted> ERT bounty completed", db);
        Assert.Single(ert);
        Assert.Equal("bhg-vhrt-ert-bounty", ert[0].Contract.Id);

        // ...but not when buried inside another word such as "Certification".
        var cert = RepLogWatcher.ParseCompletionLines("[Notice] <MissionCompleted> Certification paperwork filed", db);
        Assert.Empty(cert);

        // A specific longer title beats the short bounty token it contains.
        var specific = RepLogWatcher.ParseCompletionLines("[Notice] <MissionCompleted> Contract 'Wanted by ArcCorp: [TargetName] (ERT)' completed", db);
        Assert.Single(specific);
        Assert.Equal("wiki-pu-bounty-pve-stanton3-blacjac-super", specific[0].Contract.Id);
    }

    [Fact]
    public void DelphiScreenshotScanner_CalibratedOnAll14TrainingScreenshots()
    {
        const string trainingDir = "/workspace/sc-tools-rep-training";
        if (!Directory.Exists(trainingDir))
            return; // External calibration folder not present on CI

        var db = RepDb.Load(RepoRoot());
        var expected = new Dictionary<string, (string FactionId, int ExpectedTile, double MinPct, double MaxPct)>
        {
            ["adagio-holdings.jpg"]            = ("adagio-holdings", 1, 32, 46),
            ["bounty-hunters-guild.jpg"]       = ("bounty-hunters-guild", 4, 62, 76),
            ["citizens-for-prosperity.jpg"]    = ("citizens-for-prosperity", 0, 44, 58),
            ["covalex.jpg"]                    = ("covalex", 1, 44, 58),
            ["eckhart-security.jpg"]           = ("eckhart-security", 2, 8, 22),
            ["headhunters.jpg"]                = ("headhunters", 0, 2, 14),
            ["hockrow-agency.jpg"]             = ("hockrow-agency", 0, 50, 65),
            ["intersec-defense-solutions.jpg"] = ("intersec-defense-solutions", 3, 76, 90),
            ["ling-family-hauling.jpg"]        = ("ling-family-hauling", 1, 44, 58),
            ["northrock-service-group.jpg"]    = ("northrock-service-group", 3, 3, 15),
            ["recco-battaglia.jpg"]            = ("recco-battaglia", 0, 3, 15),
            ["shubin-interstellar.jpg"]        = ("shubin-interstellar", 3, 2, 14),
            ["united-wayfarers-club.jpg"]      = ("united-wayfarers-club", 1, 56, 70),
            ["vaughn.jpg"]                     = ("vaughn", 0, 22, 36)
        };

        var files = Directory.GetFiles(trainingDir, "*.jpg").OrderBy(f => f).ToList();
        Assert.Equal(14, files.Count);

        foreach (string file in files)
        {
            string name = Path.GetFileName(file);
            var exp = expected[name];
            var (rgb, w, h) = DecodeJpegViaPython(file);
            var scan = DelphiScreenshotScanner.AnalyzeRgb24(rgb, w, h);

            var faction = RepDb.MatchFactionByText(db, Path.GetFileNameWithoutExtension(name));
            Assert.NotNull(faction);
            Assert.Equal(exp.FactionId, faction.Id);

            Assert.True(scan.Success, $"{name}: {scan.Error}");
            Assert.Equal(exp.ExpectedTile, scan.ActiveTileIndex);
            Assert.Equal(4, scan.BorderSidesDetected);
            Assert.InRange(scan.ProgressPct, exp.MinPct, exp.MaxPct);

            string rankName = db.GetRankName(faction, scan.ActiveTileIndex);
            int estRep = RepDb.ComputeRepFromRankAndPct(db, faction, scan.ActiveTileIndex, scan.ProgressPct);
            output.WriteLine($"OK {name,-34} -> {faction.Name,-28} tile={scan.ActiveTileIndex} ({rankName,-24}) bar={scan.ProgressPct,5:F1}%  estRep={estRep}");
        }
    }

    private static (byte[] Rgb, int W, int H) DecodeJpegViaPython(string path)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "python3",
            Arguments = $"-c \"import sys; from PIL import Image; im=Image.open(sys.argv[1]).convert('RGB'); sys.stdout.buffer.write(im.width.to_bytes(4,'little')+im.height.to_bytes(4,'little')+im.tobytes())\" \"{path}\"",
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var proc = Process.Start(psi);
        using var ms = new MemoryStream();
        proc.StandardOutput.BaseStream.CopyTo(ms);
        proc.WaitForExit();
        byte[] all = ms.ToArray();
        int w = BitConverter.ToInt32(all, 0);
        int h = BitConverter.ToInt32(all, 4);
        byte[] rgb = new byte[all.Length - 8];
        Buffer.BlockCopy(all, 8, rgb, 0, rgb.Length);
        return (rgb, w, h);
    }

    [Fact]
    public void RepContractsJson_IncludesStoryAndPermanentSandboxChains_WithValidFactions()
    {
        var db = RepDb.Load(RepoRoot());
        var factionIds = new HashSet<string>(db.Factions.Select(f => f.Id), StringComparer.OrdinalIgnoreCase);

        // Every contract points at factions that exist.
        foreach (var c in db.Contracts)
        {
            Assert.False(string.IsNullOrEmpty(c.BoardFactionId), c.Id + " has no board faction");
            Assert.Contains(c.BoardFactionId, factionIds);
            if (!string.IsNullOrEmpty(c.UnlockFactionId))
                Assert.Contains(c.UnlockFactionId, factionIds);
            foreach (var rw in c.Rewards ?? new List<RepReward>())
                Assert.Contains(rw.FactionId, factionIds);
        }

        var story = db.Contracts.Where(c => (c.CargoNote ?? "").StartsWith("Story:", StringComparison.Ordinal)).ToList();
        var sandbox = db.Contracts.Where(c => (c.CargoNote ?? "").StartsWith("Sandbox:", StringComparison.Ordinal)).ToList();
        Assert.Equal(40, story.Count);
        Assert.Equal(8, sandbox.Count);

        int Count(string label) => db.Contracts.Count(c => (c.CargoNote ?? "").StartsWith(label, StringComparison.Ordinal));
        Assert.Equal(13, Count("Story: Jorrit Dossier"));
        Assert.Equal(8, Count("Story: Gilly's Combat Gauntlet"));
        Assert.Equal(3, Count("Story: InterSec Vanduul chain"));
        Assert.Equal(6, Count("Story: Covalex personal delivery"));
        Assert.Equal(6, Count("Sandbox: Hathor PAF / OLP"));
        Assert.Equal(2, Count("Sandbox: QV Breaker Station"));

        Assert.Contains(db.Contracts, c => c.Name == "Jorrit Dossier: Project Hyperion");
        Assert.Contains(db.Contracts, c => c.Name == "Combat Gauntlet - Scenario #8" && c.BoardFactionId == "gillys-flight-school");
        Assert.Contains(db.Contracts, c => c.Name == "QV Breaker Station Mining Rights (Exclusive)" && c.BoardFactionId == "shubin-interstellar");
        Assert.NotNull(db.FindFaction("gillys-flight-school"));
        Assert.NotNull(db.FindFaction("independent-story"));

        // The hand-checked Pelican-route contracts are still first and intact.
        Assert.Equal("hockrow-stolen-item-recovery", db.Contracts[0].Id);

        // Story / sandbox contracts carry no reputation, so the planner never depends on them.
        foreach (var c in story.Concat(sandbox))
            Assert.All(c.Rewards, rw => Assert.Equal(0, rw.Rep));

        // Excluded content stays out.
        Assert.DoesNotContain(db.Contracts, c => (c.Name ?? "").StartsWith("Alliance Aid", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(db.Contracts, c => (c.Name ?? "").Contains("Open Track", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(db.Contracts, c => (c.Name ?? "").StartsWith("Tutorial", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void MissionSort_HeaderClicksToggleDirection_AndSortCatalog()
    {
        // First click directions.
        Assert.Equal((MissionSortColumn.Contract, false), MissionSort.NextState(MissionSortColumn.None, false, 0));
        Assert.Equal((MissionSortColumn.Faction, false), MissionSort.NextState(MissionSortColumn.None, false, 1));
        Assert.Equal((MissionSortColumn.RepGain, true), MissionSort.NextState(MissionSortColumn.None, false, 2));
        Assert.Equal((MissionSortColumn.Unlock, false), MissionSort.NextState(MissionSortColumn.None, false, 3));
        Assert.Equal((MissionSortColumn.BoardType, false), MissionSort.NextState(MissionSortColumn.None, false, 4));
        // Second click on the same header reverses.
        Assert.Equal((MissionSortColumn.RepGain, false), MissionSort.NextState(MissionSortColumn.RepGain, true, 2));
        Assert.Equal((MissionSortColumn.Contract, true), MissionSort.NextState(MissionSortColumn.Contract, false, 0));
        // Clicking a different header starts that column at its default direction.
        Assert.Equal((MissionSortColumn.RepGain, true), MissionSort.NextState(MissionSortColumn.Contract, true, 2));
        Assert.Equal((MissionSortColumn.Unlock, false), MissionSort.NextState(MissionSortColumn.RepGain, true, 3));
        // The +1 Run button column is not sortable.
        // Column 5 is the new aUEC Payout column (sortable); the +1 Run button is now column 6.
        Assert.Equal((MissionSortColumn.Payout, true), MissionSort.NextState(MissionSortColumn.Unlock, false, 5));
        Assert.Equal((MissionSortColumn.Payout, false), MissionSort.NextState(MissionSortColumn.Payout, false, 6));
        Assert.Equal("▲", MissionSort.Arrow(false));
        Assert.Equal("▼", MissionSort.Arrow(true));

        var db = RepDb.Load(RepoRoot());
        string Name(string id) => db.FindFaction(id)?.Name ?? id ?? "";

        var byRepDesc = MissionSort.Sort(db.Contracts, MissionSortColumn.RepGain, true, Name);
        var byRepAsc = MissionSort.Sort(db.Contracts, MissionSortColumn.RepGain, false, Name);
        Assert.Equal(db.Contracts.Count, byRepDesc.Count);
        for (int i = 1; i < byRepDesc.Count; i++)
            Assert.True(MissionSort.TotalRep(byRepDesc[i - 1]) >= MissionSort.TotalRep(byRepDesc[i]));
        for (int i = 1; i < byRepAsc.Count; i++)
            Assert.True(MissionSort.TotalRep(byRepAsc[i - 1]) <= MissionSort.TotalRep(byRepAsc[i]));
        Assert.Equal(db.Contracts.Max(MissionSort.TotalRep), MissionSort.TotalRep(byRepDesc[0]));

        var byUnlock = MissionSort.Sort(db.Contracts, MissionSortColumn.Unlock, false, Name);
        for (int i = 1; i < byUnlock.Count; i++)
            Assert.True(MissionSort.UnlockRequirement(byUnlock[i - 1]) <= MissionSort.UnlockRequirement(byUnlock[i]));
        var byUnlockDesc = MissionSort.Sort(db.Contracts, MissionSortColumn.Unlock, true, Name);
        Assert.Equal(db.Contracts.Max(MissionSort.UnlockRequirement), MissionSort.UnlockRequirement(byUnlockDesc[0]));

        var byName = MissionSort.Sort(db.Contracts, MissionSortColumn.Contract, false, Name);
        var byNameDesc = MissionSort.Sort(db.Contracts, MissionSortColumn.Contract, true, Name);
        for (int i = 1; i < byName.Count; i++)
            Assert.True(string.Compare(byName[i - 1].Name, byName[i].Name, StringComparison.OrdinalIgnoreCase) <= 0);
        for (int i = 1; i < byNameDesc.Count; i++)
            Assert.True(string.Compare(byNameDesc[i - 1].Name, byNameDesc[i].Name, StringComparison.OrdinalIgnoreCase) >= 0);

        var byFaction = MissionSort.Sort(db.Contracts, MissionSortColumn.Faction, false, Name);
        for (int i = 1; i < byFaction.Count; i++)
            Assert.True(string.Compare(Name(byFaction[i - 1].BoardFactionId), Name(byFaction[i].BoardFactionId), StringComparison.OrdinalIgnoreCase) <= 0);

        var byBoard = MissionSort.Sort(db.Contracts, MissionSortColumn.BoardType, true, Name);
        for (int i = 1; i < byBoard.Count; i++)
            Assert.True(string.Compare(MissionSort.BoardTypeText(byBoard[i - 1]), MissionSort.BoardTypeText(byBoard[i]), StringComparison.OrdinalIgnoreCase) >= 0);

        // No sort selected keeps the catalog order.
        var unsorted = MissionSort.Sort(db.Contracts, MissionSortColumn.None, false, Name);
        Assert.Equal(db.Contracts.Select(c => c.Id), unsorted.Select(c => c.Id));
    }


    [Fact]
    public void DelphiScreenshotScanner_CalibratedOnAll21UltrawideScreenshots()
    {
        const string uwDir = "/workspace/sc-tools-rep-training/ultrawide";
        if (!Directory.Exists(uwDir))
            return;

        var db = RepDb.Load(RepoRoot());
        var expected = new Dictionary<string, (string State, int Tile, double MinPct, double MaxPct, string FactionId)>
        {
            ["uw_01_f3fe7a0c.jpg"] = ("Active", 2, 10, 22, "eckhart-security-standing"),
            ["uw_02_24f9d114.jpg"] = ("Active", 5, 0, 5, "shubin-interstellar"),
            ["uw_03_8ddb9c3e.jpg"] = ("Active", 2, 5, 15, "red-wind-linehaul"),
            ["uw_04_2aea6b53.jpg"] = ("Active", 2, 5, 15, "red-wind-linehaul"),
            ["uw_05_7792d71d.jpg"] = ("Active", 0, 32, 44, "ling-family-standing"),
            ["uw_06_e6fde342.jpg"] = ("Active", 3, 12, 25, "northrock-service-group"),
            ["uw_07_cd1870b7.jpg"] = ("Active", 3, 39, 52, "rayari-incorporated"),
            ["uw_08_d68207ff.jpg"] = ("Active", 4, 0, 5, "intersec-defense-solutions"),
            ["uw_09_152749d9.jpg"] = ("Unstarted", 0, 0, 0.1, "headhunters"),
            ["uw_10_f233e0de.jpg"] = ("Unstarted", 0, 0, 0.1, "headhunters"),
            ["uw_11_39521ac6.jpg"] = ("Active", 4, 16, 28, "covalex-standing"),
            ["uw_12_56e0ef78.jpg"] = ("Active", 0, 1, 10, "wikelo-emporium"),
            ["uw_13_2d0230b0.jpg"] = ("Active", 2, 21, 33, "vaughn"),
            ["uw_14_d53b8604.jpg"] = ("Active", 2, 10, 22, "eckhart-security-standing"),
            ["uw_15_ba1a65e3.jpg"] = ("Maxed", 7, 99.9, 100.0, "covalex"),
            ["uw_16_df225cda.jpg"] = ("Active", 2, 64, 77, "citizens-for-prosperity"),
            ["uw_17_4a1e9db2.jpg"] = ("Active", 1, 6, 18, "bit-zeros"),
            ["uw_18_12382192.jpg"] = ("Active", 5, 0, 8, "bounty-hunters-guild"),
            ["uw_19_07c41381.jpg"] = ("Active", 5, 0, 8, "bounty-hunters-guild"),
            ["uw_20_c4b3c763.jpg"] = ("Active", 2, 34, 46, "hockrow-agency"),
            ["uw_21_141b19da.jpg"] = ("Active", 2, 34, 46, "hockrow-agency")
        };

        var files = Directory.GetFiles(uwDir, "*.jpg").OrderBy(f => f).ToList();
        Assert.Equal(21, files.Count);

        var store = new RepStandingStore();
        foreach (string file in files)
        {
            string name = Path.GetFileName(file);
            var exp = expected[name];
            var (rgb, w, h) = DecodeJpegViaPython(file);
            Assert.Equal(3440, w);
            Assert.Equal(1440, h);

            var scan = DelphiScreenshotScanner.AnalyzeRgb24(rgb, w, h);
            Assert.True(scan.Success, $"{name}: {scan.Error}");
            Assert.Equal(exp.State, scan.ScanState);
            Assert.Equal(exp.Tile, scan.ActiveTileIndex);
            Assert.InRange(scan.ProgressPct, exp.MinPct, exp.MaxPct);

            // Verify saving to RepStandingStore works cleanly (including Vaughn, Maxed Covalex, Unstarted Headhunters, 3-tile Wikelo)
            var st = RepDb.SetFromRankAndPct(db, store, exp.FactionId, scan.ActiveTileIndex, scan.ProgressPct, "scan");
            Assert.Equal(exp.FactionId, st.FactionId);
            output.WriteLine($"UW OK {name,-24} state={scan.ScanState,-9} tile={scan.ActiveTileIndex} bar={scan.ProgressPct,5:F1}% comp={scan.CompletedTilesDetected} -> {exp.FactionId} ({st.EstimatedRep} rep)");
        }

        // Verify Vaughn ultrawide saved cleanly with expected rank & positive rep
        var vaughnSt = RepDb.GetStanding(db, store, "vaughn");
        Assert.Equal(2, vaughnSt.RankIndex);
        Assert.True(vaughnSt.EstimatedRep > 750);

        // Verify maxed Covalex Hauling saved at max rank (30,000 rep)
        var covMax = RepDb.GetStanding(db, store, "covalex");
        Assert.Equal(7, covMax.RankIndex);
        Assert.Equal(30000, covMax.EstimatedRep);

        // Verify unstarted Headhunters saved at rank 0 / 0 rep
        var hh = RepDb.GetStanding(db, store, "headhunters");
        Assert.Equal(0, hh.RankIndex);
        Assert.Equal(0, hh.EstimatedRep);

        // Negative test: blank non-Delphi image must NOT falsely match as Unstarted
        byte[] blank = new byte[1920 * 1080 * 3];
        var blankScan = DelphiScreenshotScanner.AnalyzeRgb24(blank, 1920, 1080);
        Assert.False(blankScan.Success);
        Assert.Equal("None", blankScan.ScanState);
    }

    [Fact]
    public void MultiTrackFactions_DisambiguateBySubHeader_AndCropRectsStayInBounds()
    {
        var db = RepDb.Load(RepoRoot());
        Assert.NotNull(db.FindFaction("covalex"));
        Assert.NotNull(db.FindFaction("covalex-standing"));
        Assert.NotNull(db.FindFaction("ling-family-hauling"));
        Assert.NotNull(db.FindFaction("ling-family-standing"));
        Assert.NotNull(db.FindFaction("eckhart-security"));
        Assert.NotNull(db.FindFaction("eckhart-security-standing"));
        Assert.NotNull(db.FindFaction("dead-saints"));

        // Sub-header disambiguation
        Assert.Equal("covalex", RepDb.MatchFactionByText(db, "COVALEX", "HAULING")?.Id);
        Assert.Equal("covalex-standing", RepDb.MatchFactionByText(db, "COVALEX", "STANDING")?.Id);
        Assert.Equal("covalex", RepDb.MatchFactionByText(db, "COVALEX", "")?.Id);

        Assert.Equal("ling-family-hauling", RepDb.MatchFactionByText(db, "LING FAMILY HAULING", "HAULING")?.Id);
        Assert.Equal("ling-family-standing", RepDb.MatchFactionByText(db, "LING FAMILY HAULING", "STANDING")?.Id);

        Assert.Equal("eckhart-security", RepDb.MatchFactionByText(db, "ECKHART SECURITY", "SECURITY")?.Id);
        Assert.Equal("eckhart-security-standing", RepDb.MatchFactionByText(db, "ECKHART SECURITY", "STANDING")?.Id);

        // Header & sub-header crop rects valid for both 16:9 and 3440x1440
        foreach (var (w, h) in new[] { (1920, 1080), (3440, 1440) })
        {
            var hdr = DelphiScreenshotScanner.GetFactionHeaderCropRect(w, h);
            var sub = DelphiScreenshotScanner.GetSubHeaderCropRect(w, h);
            Assert.True(hdr.W > 100 && hdr.H > 20 && hdr.X + hdr.W <= w && hdr.Y + hdr.H <= h);
            Assert.True(sub.W > 100 && sub.H > 20 && sub.X + sub.W <= w && sub.Y + sub.H <= h);
            Assert.True(sub.Y > hdr.Y);
        }
    }

    [Fact]
    public void MissionInfoPanelData_HasDetailsAndValidScmdbUrls()
    {
        var db = RepDb.Load(RepoRoot());
        int withDesc = db.Contracts.Count(c => !string.IsNullOrWhiteSpace(c.Description));
        int withType = db.Contracts.Count(c => !string.IsNullOrWhiteSpace(c.MissionType));
        int withPay = db.Contracts.Count(c => !string.IsNullOrWhiteSpace(c.GetPayText()));

        Assert.True(withDesc > 1000, $"Expected >1000 contracts with description, got {withDesc}");
        Assert.True(withType > 1000, $"Expected >1000 contracts with mission type, got {withType}");
        Assert.True(withPay >= 300, $"Expected >=300 contracts with pay range, got {withPay}");

        foreach (var c in db.Contracts)
        {
            string url = c.GetScmdbUrl();
            Assert.StartsWith("https://scmdb.net/?page=missions", url);
            Assert.DoesNotContain("<EM", c.Description ?? "", StringComparison.OrdinalIgnoreCase);
        }
    }
}
