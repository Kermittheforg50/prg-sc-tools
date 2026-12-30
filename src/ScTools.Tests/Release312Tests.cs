using System.Text;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ScTools.Core;
using Xunit;
using Xunit.Abstractions;

namespace ScTools.Tests;

/// <summary>
/// 3.1.2 tests. The faction-name tests use OCR text that tesseract read from the real header crops
/// (fixtures/faction-header-ocr.json, made by cropping the 35 training screenshots with the same
/// variant rectangles and styles as the app). They do not use file names as the OCR text.
/// </summary>
public sealed class Release312Tests
{
    private readonly ITestOutputHelper output;
    public Release312Tests(ITestOutputHelper output) { this.output = output; }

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

    private static string FixturePath()
    {
        string dir = AppContext.BaseDirectory;
        for (int i = 0; i < 8; i++)
        {
            string p = Path.Combine(dir, "fixtures", "faction-header-ocr.json");
            if (File.Exists(p)) return p;
            string q = Path.Combine(dir, "src", "ScTools.Tests", "fixtures", "faction-header-ocr.json");
            if (File.Exists(q)) return q;
            dir = Directory.GetParent(dir)?.FullName ?? dir;
        }
        return "/workspace/prg-sc-tools-local/src/ScTools.Tests/fixtures/faction-header-ocr.json";
    }

    private sealed class FixtureRow
    {
        public string File;
        public int W, H;
        public string Sub;
        public List<string> Names = new List<string>();
        public List<string> Texts = new List<string>();
    }

    private static List<FixtureRow> LoadFixture()
    {
        var rows = new List<FixtureRow>();
        using var doc = JsonDocument.Parse(File.ReadAllText(FixturePath()));
        foreach (var e in doc.RootElement.EnumerateArray())
        {
            var r = new FixtureRow
            {
                File = e.GetProperty("file").GetString(),
                W = e.GetProperty("w").GetInt32(),
                H = e.GetProperty("h").GetInt32(),
                Sub = e.GetProperty("sub").GetString()
            };
            foreach (var v in e.GetProperty("variants").EnumerateArray())
            {
                r.Names.Add(v.GetProperty("name").GetString());
                r.Texts.Add(v.GetProperty("text").GetString());
            }
            rows.Add(r);
        }
        return rows;
    }

    private static readonly Dictionary<string, string> ExpectedFaction = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["adagio-holdings.jpg"] = "adagio-holdings",
        ["bounty-hunters-guild.jpg"] = "bounty-hunters-guild",
        ["citizens-for-prosperity.jpg"] = "citizens-for-prosperity",
        ["covalex.jpg"] = "covalex",
        ["eckhart-security.jpg"] = "eckhart-security",
        ["headhunters.jpg"] = "headhunters",
        ["hockrow-agency.jpg"] = "hockrow-agency",
        ["intersec-defense-solutions.jpg"] = "intersec-defense-solutions",
        ["ling-family-hauling.jpg"] = "ling-family-hauling",
        ["northrock-service-group.jpg"] = "northrock-service-group",
        ["recco-battaglia.jpg"] = "recco-battaglia",
        ["shubin-interstellar.jpg"] = "shubin-interstellar",
        ["united-wayfarers-club.jpg"] = "united-wayfarers-club",
        ["vaughn.jpg"] = "vaughn",
        ["ultrawide/uw_01_f3fe7a0c.jpg"] = "eckhart-security-standing",
        ["ultrawide/uw_02_24f9d114.jpg"] = "shubin-interstellar",
        ["ultrawide/uw_03_8ddb9c3e.jpg"] = "red-wind-linehaul",
        ["ultrawide/uw_04_2aea6b53.jpg"] = "red-wind-linehaul",
        ["ultrawide/uw_05_7792d71d.jpg"] = "ling-family-standing",
        ["ultrawide/uw_06_e6fde342.jpg"] = "northrock-service-group",
        ["ultrawide/uw_07_cd1870b7.jpg"] = "rayari-incorporated",
        ["ultrawide/uw_08_d68207ff.jpg"] = "intersec-defense-solutions",
        ["ultrawide/uw_09_152749d9.jpg"] = "headhunters",
        ["ultrawide/uw_10_f233e0de.jpg"] = "headhunters",
        ["ultrawide/uw_11_39521ac6.jpg"] = "covalex-standing",
        ["ultrawide/uw_12_56e0ef78.jpg"] = "wikelo-emporium",
        ["ultrawide/uw_13_2d0230b0.jpg"] = "vaughn",
        ["ultrawide/uw_14_d53b8604.jpg"] = "eckhart-security-standing",
        ["ultrawide/uw_15_ba1a65e3.jpg"] = "covalex",
        ["ultrawide/uw_16_df225cda.jpg"] = "citizens-for-prosperity",
        ["ultrawide/uw_17_4a1e9db2.jpg"] = "bit-zeros",
        ["ultrawide/uw_18_12382192.jpg"] = "bounty-hunters-guild",
        ["ultrawide/uw_19_07c41381.jpg"] = "bounty-hunters-guild",
        ["ultrawide/uw_20_c4b3c763.jpg"] = "hockrow-agency",
        ["ultrawide/uw_21_141b19da.jpg"] = "hockrow-agency"
    };

    [Fact]
    public void FactionName_HeaderCropOcrText_MatchesFaction_OnAll35Screenshots()
    {
        var db = RepDb.Load(RepoRoot());
        var rows = LoadFixture();
        Assert.Equal(35, rows.Count);
        int ok = 0;
        var misses = new List<string>();
        foreach (var r in rows)
        {
            Assert.True(ExpectedFaction.ContainsKey(r.File), "unexpected fixture " + r.File);
            // The variant list in the fixture must be the app's variant list.
            var appVariants = FactionOcrVariants.HeaderVariants(r.W, r.H);
            Assert.Equal(appVariants.Select(v => v.Name).ToList(), r.Names);

            var f = FactionOcrVariants.PickMatch(db, r.Texts, r.Sub, out int vi);
            string got = f?.Id ?? "(none)";
            output.WriteLine($"{r.File,-36} header='{r.Texts[0]}' sub='{r.Sub}' -> {got} via {(vi >= 0 ? r.Names[vi] : "-")}");
            if (got == ExpectedFaction[r.File]) ok++;
            else misses.Add($"{r.File}: expected {ExpectedFaction[r.File]}, got {got}, texts: {string.Join(" | ", r.Texts)}");
        }
        output.WriteLine($"name matches: {ok}/{rows.Count}");
        Assert.True(misses.Count == 0, string.Join("\n", misses));
    }

    [Fact]
    public void FactionName_FallsBackToLaterVariant_WhenEarlierHeaderCropsReadEmpty()
    {
        var db = RepDb.Load(RepoRoot());
        var rows = LoadFixture();
        var vaughn = rows.First(r => r.File == "vaughn.jpg");

        // Windows OCR returned '' for the 3.1.1 header crop (variant 0) but read the sub-header.
        var texts = new List<string>(vaughn.Texts);
        texts[0] = "";
        var f = FactionOcrVariants.PickMatch(db, texts, "STANDING", out int vi);
        Assert.NotNull(f);
        Assert.Equal("vaughn", f.Id);
        Assert.Equal(1, vi);

        // First crop empty, second crop garbage, a later crop readable.
        texts = new List<string>(vaughn.Texts);
        texts[0] = "";
        texts[1] = "~~~";
        f = FactionOcrVariants.PickMatch(db, texts, "STANDING", out vi);
        Assert.NotNull(f);
        Assert.Equal("vaughn", f.Id);
        Assert.True(vi >= 2);

        // Every header crop empty: no match, and the sub-header alone must not pick a faction.
        texts = vaughn.Texts.Select(_ => "").ToList();
        f = FactionOcrVariants.PickMatch(db, texts, "STANDING", out vi);
        Assert.Null(f);
        Assert.Equal(-1, vi);

        // Multi-track: header COVALEX plus sub-header STANDING picks the Standing track,
        // even when the first variants are empty.
        var cov = rows.First(r => r.File == "ultrawide/uw_11_39521ac6.jpg");
        texts = new List<string>(cov.Texts);
        texts[0] = "";
        f = FactionOcrVariants.PickMatch(db, texts, cov.Sub, out vi);
        Assert.NotNull(f);
        Assert.Equal("covalex-standing", f.Id);
        Assert.True(vi >= 1);

        string desc = FactionOcrVariants.DescribeTexts(cov.Names, texts);
        Assert.Contains("2x black-on-white=''", desc);
        Assert.Contains("native grayscale='COVALEX'", desc);
    }

    [Fact]
    public void HeaderVariants_StayInsideImage_AndIncludeScaleAndInversionOptions()
    {
        foreach (var (w, h) in new[] { (1920, 1080), (2560, 1440), (3440, 1440), (5120, 1440) })
        {
            var vs = FactionOcrVariants.HeaderVariants(w, h);
            Assert.Equal(9, vs.Count);
            foreach (var v in vs)
            {
                Assert.True(v.Rect.X >= 0 && v.Rect.Y >= 0 && v.Rect.W > 0 && v.Rect.H > 0, $"{w}x{h} {v.Name}");
                Assert.True(v.Rect.X + v.Rect.W <= w && v.Rect.Y + v.Rect.H <= h, $"{w}x{h} {v.Name}");
            }
            var styles = vs.Select(v => v.Style).ToHashSet();
            Assert.Contains(OcrCropStyle.NativeGray, styles);
            Assert.Contains(OcrCropStyle.NativeGrayInverted, styles);
            Assert.Contains(OcrCropStyle.Downscale050Gray, styles);
            Assert.Contains(OcrCropStyle.Downscale075Gray, styles);
            Assert.Contains(OcrCropStyle.Upscale2xWhiteOnBlack, styles);
        }
    }

    private static string Notice(string text, string missionId = "11111111-2222-3333-4444-555555555555")
    {
        return $"<2026-12-29T12:00:00.000Z> [Notice] <SHUDEvent_OnNotification> Added notification \"{text}\" [6] to queue. New queue size: 1, MissionId: [{missionId}], ObjectiveId: [] [Team_CoreGameplayFeatures][Missions][Comms]";
    }

    [Fact]
    public void RepLogWatcher_ContractCompleteNotification_Counts_ButAcceptedAndFailedDoNot()
    {
        var db = RepDb.Load(RepoRoot());
        var w = new RepLogWatcher();

        var done = RepLogWatcher.ParseCompletionLines(Notice("Contract Complete: Stolen Item Recovery: "), db);
        Assert.Single(done);
        Assert.Equal("hockrow-stolen-item-recovery", done[0].Contract.Id);

        // Contracts whose names contain "complete" must not be logged on accept or fail.
        foreach (string title in new[] { "Cargo Shipment Must Be Completed", "Complete Stranded Ling Shipment", "Rescue Incomplete Ling Delivery" })
        {
            Assert.Empty(RepLogWatcher.ParseCompletionLines(Notice("Contract Accepted: " + title + ": "), db));
            Assert.Empty(RepLogWatcher.ParseCompletionLines(Notice("Contract Failed: " + title + ": "), db));
            Assert.Empty(RepLogWatcher.ParseCompletionLines(Notice("Objective Complete: " + title + ": "), db));
            var ok = RepLogWatcher.ParseCompletionLines(Notice("Contract Complete: " + title + ": "), db);
            Assert.Single(ok);
            Assert.Equal(title, ok[0].Contract.Name, ignoreCase: true);
        }
    }

    [Fact]
    public void RepLogWatcher_EndMissionComplete_UsesAcceptedTitleForSameMissionId()
    {
        var db = RepDb.Load(RepoRoot());
        var w = new RepLogWatcher();
        string id = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";
        string chunk = Notice("Contract Accepted: Stolen Item Recovery: ", id) + "\n" +
            $"<2026-12-29T12:05:00.000Z> [Notice] <EndMission> MissionId[{id}] Player[someone] CompletionType[Complete] Reason[Success]";
        var m = RepLogWatcher.ParseCompletionLines(chunk, db);
        Assert.Single(m);
        Assert.Equal("hockrow-stolen-item-recovery", m[0].Contract.Id);

        var failed = new RepLogWatcher();
        string chunk2 = Notice("Contract Accepted: Stolen Item Recovery: ", id) + "\n" +
            $"<2026-12-29T12:05:00.000Z> [Notice] <EndMission> MissionId[{id}] Player[someone] CompletionType[Failed] Reason[Failure]";
        Assert.Empty(RepLogWatcher.ParseCompletionLines(chunk2, db));

        // The same mission reported by both the notification and EndMission counts once.
        var both = new RepLogWatcher();
        string chunk3 = Notice("Contract Accepted: Stolen Item Recovery: ", id) + "\n" +
            Notice("Contract Complete: Stolen Item Recovery: ", id) + "\n" +
            $"<2026-12-29T12:05:00.000Z> [Notice] <EndMission> MissionId[{id}] Player[someone] CompletionType[Complete] Reason[Success]";
        Assert.Single(RepLogWatcher.ParseCompletionLines(chunk3, db));
    }

    [Fact]
    public void RepLogWatcher_Poll_ReportsMissingLogAndReadsNewLines()
    {
        var db = RepDb.Load(RepoRoot());
        string dir = Path.Combine(Path.GetTempPath(), "sct-logtest-" + Guid.NewGuid().ToString("N"), "StarCitizen", "LIVE");
        Directory.CreateDirectory(dir);
        string gameFolder = dir;
        try
        {
            var w = new RepLogWatcher();
            var none = w.PollNewCompletions(gameFolder, db);
            Assert.Empty(none);
            Assert.False(string.IsNullOrEmpty(w.LastError));
            Assert.Contains("Game.log", w.LastError);

            string log = Path.Combine(dir, "Game.log");
            File.WriteAllText(log, "<2026-12-29T11:00:00.000Z> [Notice] <Legacy login> started\n");
            Assert.Empty(w.PollNewCompletions(gameFolder, db)); // first poll starts at the end
            Assert.Equal("", w.LastError);
            Assert.Contains(log, w.CurrentLogPath);

            File.AppendAllText(log, Notice("Contract Accepted: Stolen Item Recovery: ") + "\n");
            Assert.Empty(w.PollNewCompletions(gameFolder, db));
            Assert.Contains("Contract Accepted", w.LastLineRead);

            // A line split across two polls is held until it is complete.
            string complete = Notice("Contract Complete: Stolen Item Recovery: ");
            File.AppendAllText(log, complete.Substring(0, 40));
            Assert.Empty(w.PollNewCompletions(gameFolder, db));
            File.AppendAllText(log, complete.Substring(40) + "\n");
            var got = w.PollNewCompletions(gameFolder, db);
            Assert.Single(got);
            Assert.Equal("hockrow-stolen-item-recovery", got[0].Contract.Id);
            Assert.Equal(1, w.CompletionsDetected);
            Assert.Contains("Contract Complete", w.LastLineRead);
        }
        finally
        {
            try { Directory.Delete(Directory.GetParent(Directory.GetParent(gameFolder).FullName).FullName, true); } catch { }
        }
    }

    [Fact]
    public void PayoutRange_FormatsRangeSingleAndUnknown()
    {
        Assert.Equal("45,000–52,000 aUEC", MissionLinks.PayoutRangeText(new RepContract { RewardMin = 45000, RewardMax = 52000, RewardCurrency = "aUEC" }));
        Assert.Equal("12,500 aUEC", MissionLinks.PayoutRangeText(new RepContract { RewardMin = 12500, RewardMax = 12500 }));
        Assert.Equal("8,000 aUEC", MissionLinks.PayoutRangeText(new RepContract { RewardMin = 0, RewardMax = 8000 }));
        Assert.Equal("—", MissionLinks.PayoutRangeText(new RepContract()));
        Assert.Equal("—", MissionLinks.PayoutRangeText(null));
        Assert.Equal("3 MER", MissionLinks.PayoutRangeText(new RepContract { RewardMin = 3, RewardMax = 3, RewardCurrency = "MER" }));

        var db = RepDb.Load(RepoRoot());
        int withPay = db.Contracts.Count(c => MissionLinks.PayoutSortKey(c) >= 0);
        Assert.True(withPay > 300, "expected payout data on the catalog, got " + withPay);
        foreach (var c in db.Contracts)
        {
            string t = MissionLinks.PayoutRangeText(c);
            Assert.False(string.IsNullOrWhiteSpace(t));
            if (c.RewardMin > 0 && c.RewardMax > c.RewardMin)
                Assert.Contains("–", t);
        }

        var sorted = MissionSort.Sort(db.Contracts, MissionSortColumn.Payout, true, id => id);
        Assert.Equal(db.Contracts.Count, sorted.Count);
        // Descending: known payouts first, highest first, unknown last.
        int lastKnown = -1;
        bool seenUnknown = false;
        int prev = int.MaxValue;
        for (int i = 0; i < sorted.Count; i++)
        {
            int k = MissionLinks.PayoutSortKey(sorted[i]);
            if (k < 0) { seenUnknown = true; continue; }
            Assert.False(seenUnknown, "known payout after unknown at " + i);
            Assert.True(k <= prev, "payout order broken at " + i);
            prev = k;
            lastKnown = i;
        }
        Assert.True(lastKnown >= 0);
        Assert.True(MissionSort.FirstClickDescending(MissionSortColumn.Payout));
        var next = MissionSort.NextState(MissionSortColumn.None, false, 5);
        Assert.Equal(MissionSortColumn.Payout, next.Column);
    }

    [Fact]
    public void BlueprintContractLink_FindsRepContract_AndDisambiguatesSharedTitles()
    {
        string root = RepoRoot();
        var db = RepDb.Load(root);
        var recipes = Blueprints.LoadRecipes(root);
        var crafting = recipes.All.Where(r => !r.IsWikelo && r.Missions.Count > 0).ToList();
        Assert.True(crafting.Count > 500, "crafting recipes with missions: " + crafting.Count);

        int linked = 0, unlinked = 0, total = 0;
        foreach (var r in crafting)
        {
            for (int i = 0; i < r.Missions.Count; i++)
            {
                total++;
                var link = MissionLinks.FindContracts(db, r, i);
                if (link.Best != null) linked++; else unlinked++;
            }
        }
        output.WriteLine($"blueprint mission titles: {total}, linked: {linked}, unlinked: {unlinked}");
        Assert.True(linked > total * 0.8, $"only {linked}/{total} blueprint missions link to a Rep contract");

        // Stored ids point at real contracts.
        var ids = new HashSet<string>(db.Contracts.Select(c => c.Id), StringComparer.OrdinalIgnoreCase);
        foreach (var r in crafting)
            foreach (var list in r.MissionContractIds)
                foreach (var id in list)
                    Assert.Contains(id, ids);

        // A title shared by several contracts returns all of them, and the one whose pool has this blueprint comes first.
        var shared = crafting.SelectMany(r => Enumerable.Range(0, r.Missions.Count).Select(i => (r, i)))
            .Select(x => (x.r, x.i, link: MissionLinks.FindContracts(db, x.r, x.i)))
            .FirstOrDefault(x => x.link.Matches.Count > 1 && x.link.Matches.Select(c => c.BoardFactionId).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1);
        Assert.NotNull(shared.r);
        output.WriteLine($"shared title example: {shared.r.Name} / {shared.r.Missions[shared.i]} -> " + string.Join(", ", shared.link.Matches.Select(c => c.Id + " (" + c.BoardFactionId + ")")));
        var factions = shared.link.Matches.Select(c => c.BoardFactionId).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var withBp = shared.link.Matches.Where(c => c.BlueprintPool.Contains(shared.r.Name, StringComparer.OrdinalIgnoreCase)).ToList();
        if (withBp.Count > 0)
            Assert.Contains(shared.link.Best, withBp);

        // Faction hint moves that faction's contract first when pools do not decide.
        var byHint = MissionLinks.FindContracts(db, shared.r, shared.i, factions[factions.Count - 1]);
        Assert.Equal(shared.link.Matches.Count, byHint.Matches.Count);

        // Name fallback when no ids are stored.
        var sample = db.Contracts.First(c => c.Name == "Stolen Item Recovery");
        var fake = new Recipe { Name = "Test", Missions = new List<string> { "stolen item recovery" } };
        var fb = MissionLinks.FindContracts(db, fake, 0);
        Assert.NotNull(fb.Best);
        Assert.Equal("Stolen Item Recovery", fb.Best.Name);
        Assert.Equal("exact title", fb.How);
    }

    [Fact]
    public void MissionBlueprintPool_ListsEveryBlueprintTheContractCanDrop()
    {
        string root = RepoRoot();
        var db = RepDb.Load(root);
        var recipes = Blueprints.LoadRecipes(root);
        int withPool = db.Contracts.Count(c => c.BlueprintPool.Count > 0);
        output.WriteLine("contracts with a stored blueprint pool: " + withPool);
        Assert.True(withPool > 300);

        var clear = db.Contracts.FirstOrDefault(c => c.Name == "Clear the Board");
        Assert.NotNull(clear);
        var pool = MissionLinks.BlueprintPoolFor(clear, recipes.All);
        output.WriteLine("Clear the Board pool: " + string.Join(", ", pool));
        Assert.Contains(pool, p => p.IndexOf("Model-K2", StringComparison.OrdinalIgnoreCase) >= 0 || p.IndexOf("Model K2", StringComparison.OrdinalIgnoreCase) >= 0);

        // Every stored pool name is a known blueprint, and the pool agrees with the blueprint side links.
        var names = new HashSet<string>(recipes.All.Select(r => r.Name), StringComparer.OrdinalIgnoreCase);
        int checkedLinks = 0, agree = 0;
        foreach (var c in db.Contracts.Where(c => c.BlueprintPool.Count > 0))
        {
            foreach (var bp in c.BlueprintPool)
                Assert.Contains(bp, names);
            if (c.BlueprintChance.Count > 0)
                Assert.Equal(c.BlueprintPool.Count, c.BlueprintChance.Count);
        }
        foreach (var r in recipes.All.Where(r => !r.IsWikelo))
        {
            for (int i = 0; i < r.Missions.Count && i < r.MissionContractIds.Count; i++)
            {
                foreach (var id in r.MissionContractIds[i])
                {
                    var c = db.Contracts.First(x => x.Id == id);
                    if (c.BlueprintPool.Count == 0) continue;
                    checkedLinks++;
                    if (MissionLinks.BlueprintPoolFor(c, recipes.All).Contains(r.Name, StringComparer.OrdinalIgnoreCase)) agree++;
                }
            }
        }
        output.WriteLine($"blueprint-side links checked against mission pools: {agree}/{checkedLinks}");
        Assert.True(checkedLinks > 0);
        Assert.True(agree >= checkedLinks * 0.95, $"pool agreement {agree}/{checkedLinks}");

        // Fallback pool from recipe links when a contract has no stored pool.
        var noPool = db.Contracts.FirstOrDefault(c => c.BlueprintPool.Count == 0);
        Assert.NotNull(noPool);
        Assert.NotNull(MissionLinks.BlueprintPoolFor(noPool, recipes.All));

        var rayari = db.Contracts.FirstOrDefault(c => c.BlueprintChance.Any(x => x > 0 && x < 100));
        Assert.NotNull(rayari);
        string bpName = rayari.BlueprintPool[rayari.BlueprintChance.FindIndex(x => x > 0 && x < 100)];
        Assert.Contains("chance", MissionLinks.PoolChanceText(rayari, bpName));
    }

    [Fact]
    public void Data_5Point0_RecipesIncludeNewBlueprints_AndManifestHashesMatch()
    {
        string root = RepoRoot();
        var recipes = Blueprints.LoadRecipes(root);
        Assert.True(recipes.All.Count(r => !r.IsWikelo) >= 1713);
        foreach (string n in new[] { "Stalwart", "Okunis" })
            Assert.Contains(recipes.All, r => r.Name.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0);
        Assert.Contains(recipes.All, r => r.Name.IndexOf("Model-K2", StringComparison.OrdinalIgnoreCase) >= 0);

        using var man = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "data", "data-manifest.json")));
        foreach (var f in man.RootElement.GetProperty("files").EnumerateObject())
        {
            byte[] bytes = File.ReadAllBytes(Path.Combine(root, "data", f.Name));
            string sha = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
            Assert.Equal(f.Value.GetProperty("sha256").GetString(), sha);
            Assert.Equal(bytes.Length, f.Value.GetProperty("bytes").GetInt32());
        }
    }

    private static string FindPwsh()
    {
        foreach (string candidate in new[]
        {
            "/workspace/sc-build-env/pwsh/pwsh",
            "/usr/bin/pwsh",
            "/usr/local/bin/pwsh",
            "pwsh"
        })
        {
            if (candidate.Contains('/') && File.Exists(candidate))
                return candidate;
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = candidate,
                    Arguments = "-NoProfile -NonInteractive -Command \"$PSVersionTable.PSVersion.ToString()\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var p = System.Diagnostics.Process.Start(psi);
                if (p != null && p.WaitForExit(5000) && p.ExitCode == 0)
                    return candidate;
            }
            catch { }
        }
        return null;
    }

    [Fact]
    public void OcrPowerShellScript_ParsesWithZeroErrors_AndSmokeRunsWithoutWinRt()
    {
        string script = WindowsOcrScript.Build();
        Assert.DoesNotContain("__TAB__", script);
        Assert.DoesNotContain("__G1__", script);
        Assert.Contains("\"`t\"", script);
        Assert.Contains("'IAsyncOperation`1'", script);

        string pwsh = FindPwsh();
        if (string.IsNullOrEmpty(pwsh))
        {
            output.WriteLine("SKIP: pwsh not available in this environment.");
            return;
        }

        string tmpDir = Path.Combine(Path.GetTempPath(), "sct-ps-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmpDir);
        try
        {
            string scriptPath = Path.Combine(tmpDir, "ocr.ps1");
            string listPath = Path.Combine(tmpDir, "list.txt");
            File.WriteAllText(scriptPath, script, new UTF8Encoding(true));
            File.WriteAllText(listPath, "", Encoding.UTF8);

            // 1. ParseInput syntax check
            var parsePsi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = pwsh,
                Arguments = "-NoProfile -NonInteractive -Command \"$code = Get-Content -LiteralPath '" + scriptPath.Replace("'", "''") + "' -Raw; $t = $null; $e = $null; [void][System.Management.Automation.Language.Parser]::ParseInput($code, [ref]$t, [ref]$e); if ($e.Count -gt 0) { $e | ForEach-Object { Write-Error $_.ToString() }; exit 2 }; Write-Output ('PARSE_OK tokens=' + $t.Count)\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var p = System.Diagnostics.Process.Start(parsePsi))
            {
                Assert.NotNull(p);
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                Assert.True(p.WaitForExit(15000), "pwsh ParseInput timed out");
                output.WriteLine("ParseInput stdout: " + stdout.Trim());
                Assert.Equal(0, p.ExitCode);
                Assert.Contains("PARSE_OK", stdout);
                Assert.True(string.IsNullOrWhiteSpace(stderr), "Unexpected stderr: " + stderr);
            }

            // 2. Smoke-run under pwsh on Linux (no WinRT): must reach Report and emit #SCT-OCR-ERROR<TAB>...
            if (!OperatingSystem.IsWindows())
            {
                var runPsi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = pwsh,
                    Arguments = "-NoProfile -NonInteractive -File \"" + scriptPath + "\" -ListPath \"" + listPath + "\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var p = System.Diagnostics.Process.Start(runPsi))
                {
                    Assert.NotNull(p);
                    string stdout = p.StandardOutput.ReadToEnd();
                    string stderr = p.StandardError.ReadToEnd();
                    Assert.True(p.WaitForExit(15000), "pwsh smoke run timed out");
                    output.WriteLine("Smoke stdout: " + stdout.Trim());
                    Assert.Equal(3, p.ExitCode);
                    Assert.StartsWith("#SCT-OCR-ERROR\t", stdout.Trim());
                    Assert.True(string.IsNullOrWhiteSpace(stderr), "Unexpected stderr on smoke run: " + stderr);
                }
            }
        }
        finally
        {
            try { Directory.Delete(tmpDir, true); } catch { }
        }
    }

    [Fact]
    public void DataUpdater_NeverDowngradesNewerLocalData()
    {
        Assert.False(Updater.IsRemoteEntryNewer("4.10.3-live.13165946", "2026-12-22", "5.0.0-LIVE.13486822", "2026-12-29"));
        Assert.False(Updater.IsRemoteEntryNewer("4.10.3-live.13165946", "2026-12-30", "5.0.0-LIVE.13486822", "2026-12-29"));
        Assert.True(Updater.IsRemoteEntryNewer("5.0.0-LIVE.13486822", "2026-12-29", "4.10.3-live.13165946", "2026-12-22"));
        Assert.False(Updater.IsRemoteEntryNewer("5.0.0-LIVE.13486822", "2026-12-29", "5.0.0-LIVE.13486822", "2026-12-29"));
        Assert.False(Updater.IsRemoteEntryNewer("5.0.0-LIVE.13486822", "2026-12-28", "5.0.0-LIVE.13486822", "2026-12-29"));
        Assert.True(Updater.IsRemoteEntryNewer("5.0.0-LIVE.13486822", "2026-12-30", "5.0.0-LIVE.13486822", "2026-12-29"));
        Assert.False(Updater.IsRemoteEntryNewer("", "", "5.0.0-LIVE.13486822", "2026-12-29"));

        string tmp = Path.Combine(Path.GetTempPath(), "sct-upd-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            string localJson = "{\"gameVersion\":\"5.0.0-LIVE.13486822\",\"updated\":\"2026-12-29\",\"items\":[]}";
            File.WriteAllText(Path.Combine(tmp, "recipes-snapshot.json"), localJson, Encoding.UTF8);
            string localSha = Updater.ComputeSha256Hex(Encoding.UTF8.GetBytes(localJson));
            File.WriteAllText(Path.Combine(tmp, "data-manifest.json"),
                "{\"updated\":\"2026-12-29\",\"gameVersion\":\"5.0.0-LIVE.13486822\",\"files\":{\"recipes-snapshot.json\":{\"sha256\":\"" + localSha + "\",\"updated\":\"2026-12-29\"}}}",
                Encoding.UTF8);

            var olderRemote = Updater.ParseDataManifest("{\"updated\":\"2026-12-22\",\"gameVersion\":\"4.10.3-live.13165946\",\"files\":{\"recipes-snapshot.json\":{\"sha256\":\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\",\"updated\":\"2026-12-22\"}}}");
            Assert.Empty(Updater.DiffDataManifest(tmp, olderRemote));

            var olderNoGv = Updater.ParseDataManifest("{\"updated\":\"2026-12-22\",\"files\":{\"recipes-snapshot.json\":{\"sha256\":\"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb\",\"updated\":\"2026-12-22\"}}}");
            Assert.Empty(Updater.DiffDataManifest(tmp, olderNoGv));

            var newerRemote = Updater.ParseDataManifest("{\"updated\":\"2026-12-30\",\"gameVersion\":\"5.0.0-LIVE.13486822\",\"files\":{\"recipes-snapshot.json\":{\"sha256\":\"cccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccc\",\"updated\":\"2026-12-30\"}}}");
            var diff = Updater.DiffDataManifest(tmp, newerRemote);
            Assert.Single(diff);
            Assert.Equal("recipes-snapshot.json", diff[0].File);
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch { }
        }
    }

    [Fact]
    public void FuzzySearch_K2QueryRanksModelK2AboveG2Helmets()
    {
        var candidates = new[]
        {
            "G-2 Helmet",
            "G-2 Helmet Black",
            "G-2 Helmet Khaki",
            "G-2 Helmet Desert",
            "Model-K2 Rifle",
            "Model-K2 \"Red and Black\" Rifle",
            "Model-K2 \"Urban Camo\" Rifle"
        };

        foreach (string q in new[] { "k-2", "k 2", "k2" })
        {
            var ranked = FuzzySearch.Match(q, candidates, 10);
            output.WriteLine($"Query '{q}' => {string.Join(" | ", ranked)}");
            Assert.True(ranked.Count >= 3);
            Assert.All(ranked.Take(3), item => Assert.Contains("Model-K2", item));
            int lastK2 = ranked.FindLastIndex(x => x.Contains("Model-K2"));
            int firstG2 = ranked.FindIndex(x => x.Contains("G-2"));
            if (firstG2 >= 0)
                Assert.True(lastK2 < firstG2, $"Expected all Model-K2 above G-2 for query '{q}'");
        }
    }

    [Fact]
    public void RepLogWatcher_Real5Point0And4xSequences_MatchAccuratelyWithoutFalsePositives()
    {
        var db = RepDb.Load(RepoRoot());
        string fixturePath = Path.Combine(RepoRoot(), "src", "ScTools.Tests", "fixtures", "real-log-sequences.txt");
        string chunk = File.ReadAllText(fixturePath, Encoding.UTF8);
        var matches = RepLogWatcher.ParseCompletionLines(chunk, db);
        output.WriteLine("Fixture matches (" + matches.Count + "): " + string.Join(" | ", matches.Select(m => m.Contract.Name)));

        Assert.Equal(5, matches.Count);
        Assert.Contains(matches, m => m.Contract.Name.StartsWith("Tracker Beginner's Permit Certification", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(matches, m => m.Contract.Id == "wiki-bountyhuntersguild-bounty-stanton-medium");
        Assert.Contains(matches, m => m.Contract.Name == "Salvage Job: Large");
        Assert.Contains(matches, m => m.Contract.Name == "SEEK AND DESTROY ASD DATA");
        Assert.Contains(matches, m => m.Contract.Id == "wiki-bountyhuntersguild-bounty-stanton-veryeasy");
        Assert.DoesNotContain(matches, m => m.Contract.Name.Contains("Ship In Distress", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(matches, m => m.Contract.Name.Contains("Junior Medium Cargo Haul", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void RepLogWatcher_BareTitleWithoutConfirmationIgnored_AndFailedMatchRecovers()
    {
        var db = RepDb.Load(RepoRoot());

        string unconfirmed = "<2026-12-22T01:41:34.275Z> [Notice] <SHUDEvent_OnNotification> Added notification \"Salvage Job: Large <EM4>[BP]</EM4>: \" [45] to queue. New queue size: 1, MissionId: [22222222-2222-2222-2222-222222222201], ObjectiveId: []";
        Assert.Empty(RepLogWatcher.ParseCompletionLines(unconfirmed, db));

        string recover = string.Join("\n", new[]
        {
            "<2026-12-22T01:18:05.803Z> [Notice] <SHUDEvent_OnNotification> Added notification \"Contract Accepted:  Unrecognized Placeholder Title: \" [28] to queue. New queue size: 1, MissionId: [22222222-2222-2222-2222-222222222202], ObjectiveId: []",
            "<2026-12-22T01:30:10.000Z> [Notice] <EndMission> Ending mission for player. MissionId[22222222-2222-2222-2222-222222222202] Player[Pilot01] PlayerId[100000000001] CompletionType[Complete] Reason[Mission Ended]",
            "<2026-12-22T01:30:10.010Z> [Notice] <SHUDEvent_OnNotification> Added notification \"Salvage Job: Large <EM4>[BP]</EM4>: \" [33] to queue. New queue size: 1, MissionId: [22222222-2222-2222-2222-222222222202], ObjectiveId: []"
        });
        var recovered = RepLogWatcher.ParseCompletionLines(recover, db);
        Assert.Single(recovered);
        Assert.Equal("Salvage Job: Large", recovered[0].Contract.Name);
    }

    [Fact]
    public void RepLogWatcher_StartupReadsFullSessionBeyond4MiB()
    {
        var db = RepDb.Load(RepoRoot());
        string tmp = Path.Combine(Path.GetTempPath(), "sct-log4mb-" + Guid.NewGuid().ToString("N"));
        string live = Path.Combine(tmp, "LIVE");
        Directory.CreateDirectory(live);
        try
        {
            string logPath = Path.Combine(live, "Game.log");
            using (var sw = new StreamWriter(logPath, false, Encoding.UTF8))
            {
                sw.WriteLine("<2026-12-22T01:00:00.000Z> [Notice] <SHUDEvent_OnNotification> Added notification \"Contract Accepted:  Salvage Job: Large <EM4>[BP]</EM4>: \" [1] to queue. New queue size: 1, MissionId: [33333333-3333-3333-3333-333333333301], ObjectiveId: []");
                string filler = "<2026-12-22T01:05:00.000Z> [Notice] <Frame> " + new string('x', 200);
                for (int i = 0; i < 20000; i++)
                    sw.WriteLine(filler);
            }
            Assert.True(new FileInfo(logPath).Length > 4_500_000);

            var watcher = new RepLogWatcher();
            Assert.Empty(watcher.PollNewCompletions(live, db));

            File.AppendAllText(logPath,
                "<2026-12-22T02:00:00.000Z> [Notice] <EndMission> Ending mission for player. MissionId[33333333-3333-3333-3333-333333333301] Player[Pilot01] PlayerId[100000000001] CompletionType[Complete] Reason[Mission Ended]\n",
                Encoding.UTF8);

            var found = watcher.PollNewCompletions(live, db);
            Assert.Single(found);
            Assert.Equal("Salvage Job: Large", found[0].Contract.Name);
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch { }
        }
    }
}
