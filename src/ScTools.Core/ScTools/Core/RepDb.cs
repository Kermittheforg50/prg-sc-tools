using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace ScTools.Core;

public static class RepDb
{
    private static readonly JsonSerializerOptions ReadOpts = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly JsonSerializerOptions WriteOpts = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static RepContractsDb Load(string root)
    {
        string path = SettingsStore.DataFile(root, "rep-contracts.json");
        if (!File.Exists(path))
            return new RepContractsDb();
        try
        {
            string json = File.ReadAllText(path);
            var db = JsonSerializer.Deserialize<RepContractsDb>(json, ReadOpts);
            return db ?? new RepContractsDb();
        }
        catch
        {
            return new RepContractsDb();
        }
    }

    public static RepStandingStore LoadStandings(string root)
    {
        string path = SettingsStore.SettingsFile(root, "rep-standing.json");
        if (!File.Exists(path))
            return new RepStandingStore();
        try
        {
            string json = File.ReadAllText(path);
            var store = JsonSerializer.Deserialize<RepStandingStore>(json, ReadOpts);
            if (store == null) return new RepStandingStore();
            if (store.Standings == null)
                store.Standings = new Dictionary<string, FactionStanding>(StringComparer.OrdinalIgnoreCase);
            else
                store.Standings = new Dictionary<string, FactionStanding>(store.Standings, StringComparer.OrdinalIgnoreCase);
            return store;
        }
        catch
        {
            return new RepStandingStore();
        }
    }

    public static void SaveStandings(string root, RepStandingStore store)
    {
        string path = SettingsStore.SettingsFile(root, "rep-standing.json");
        string json = JsonSerializer.Serialize(store ?? new RepStandingStore(), WriteOpts);
        SettingsStore.WriteTextSafe(path, json);
    }

    public static FactionStanding GetStanding(RepContractsDb db, RepStandingStore store, string factionId)
    {
        if (store != null && store.Standings.TryGetValue(factionId, out var existing) && existing != null)
            return existing;
        return new FactionStanding
        {
            FactionId = factionId,
            RankIndex = 0,
            ProgressPct = 0.0,
            EstimatedRep = 0,
            Source = "default"
        };
    }

    public static FactionStanding SetFromRankAndPct(RepContractsDb db, RepStandingStore store, string factionId, int rankIndex, double progressPct, string source)
    {
        var faction = db.FindFaction(factionId);
        var ranks = db.GetRanks(faction);
        int maxIdx = Math.Max(0, ranks.Count - 1);
        int clampedRank = Math.Max(0, Math.Min(maxIdx, rankIndex));
        double clampedPct = Math.Max(0.0, Math.Min(100.0, Math.Round(progressPct, 1)));

        int estRep = ComputeRepFromRankAndPct(db, faction, clampedRank, clampedPct);
        var st = new FactionStanding
        {
            FactionId = factionId,
            RankIndex = clampedRank,
            ProgressPct = clampedPct,
            EstimatedRep = estRep,
            Source = source ?? "manual",
            UpdatedUtc = DateTime.UtcNow.ToString("o")
        };
        store.Standings[factionId] = st;
        return st;
    }

    public static FactionStanding AddRep(RepContractsDb db, RepStandingStore store, string factionId, int deltaRep, string source)
    {
        var faction = db.FindFaction(factionId);
        var cur = GetStanding(db, store, factionId);
        int newRep = Math.Max(0, cur.EstimatedRep + deltaRep);
        ComputeRankAndPctFromRep(db, faction, newRep, out int newRank, out double newPct);

        var st = new FactionStanding
        {
            FactionId = factionId,
            RankIndex = newRank,
            ProgressPct = Math.Round(newPct, 1),
            EstimatedRep = newRep,
            Source = source ?? "manual-run",
            UpdatedUtc = DateTime.UtcNow.ToString("o")
        };
        store.Standings[factionId] = st;
        return st;
    }

    public static int ComputeRepFromRankAndPct(RepContractsDb db, RepFaction faction, int rankIndex, double pct)
    {
        if (faction == null || faction.RankThresholds == null || faction.RankThresholds.Count == 0)
            return 0;
        int maxIdx = faction.RankThresholds.Count - 1;
        int idx = Math.Max(0, Math.Min(maxIdx, rankIndex));
        int baseRep = faction.RankThresholds[idx];
        if (idx >= maxIdx)
            return baseRep;
        int nextRep = faction.RankThresholds[idx + 1];
        int span = Math.Max(0, nextRep - baseRep);
        return baseRep + (int)Math.Round(span * (Math.Max(0.0, Math.Min(100.0, pct)) / 100.0));
    }

    public static void ComputeRankAndPctFromRep(RepContractsDb db, RepFaction faction, int rep, out int rankIndex, out double pct)
    {
        rankIndex = 0;
        pct = 0.0;
        if (faction == null || faction.RankThresholds == null || faction.RankThresholds.Count == 0)
            return;

        int maxIdx = faction.RankThresholds.Count - 1;
        // Find highest threshold <= rep (preferring active non-Not-Eligible rank when threshold ties at 0)
        int best = 0;
        for (int i = 0; i <= maxIdx; i++)
        {
            if (rep >= faction.RankThresholds[i])
                best = i;
        }
        rankIndex = best;
        if (best >= maxIdx)
        {
            pct = 100.0;
            return;
        }
        int baseRep = faction.RankThresholds[best];
        int nextRep = faction.RankThresholds[best + 1];
        int span = nextRep - baseRep;
        if (span <= 0)
        {
            pct = 0.0;
            return;
        }
        pct = Math.Max(0.0, Math.Min(100.0, ((rep - baseRep) * 100.0) / span));
    }

    public static RepFaction MatchFactionByText(RepContractsDb db, string rawText)
    {
        return MatchFactionByText(db, rawText, null);
    }

    public static RepFaction MatchFactionByText(RepContractsDb db, string rawText, string subHeaderText)
    {
        if (db == null || string.IsNullOrWhiteSpace(rawText))
            return null;

        string norm = NormalizeAlphaNum(rawText);
        if (string.IsNullOrEmpty(norm))
            return null;

        // 1. Exact normalized match on name, id, or OCR alias (collect all matching tracks)
        var exactMatches = new List<RepFaction>();
        foreach (var f in db.Factions)
        {
            if (FactionMatchesExact(f, norm))
                exactMatches.Add(f);
        }
        if (exactMatches.Count > 0)
            return DisambiguateTrack(exactMatches, subHeaderText);

        // 2. Substring / contains match (collect all candidates at best match length)
        var subMatches = new List<RepFaction>();
        int bestLen = 0;
        foreach (var f in db.Factions)
        {
            int fBest = 0;
            var candidates = GetMatchCandidates(f);
            foreach (var c in candidates)
            {
                string cn = NormalizeAlphaNum(c);
                if (cn.Length >= 5 && (norm.Contains(cn) || cn.Contains(norm)))
                {
                    if (cn.Length > fBest) fBest = cn.Length;
                }
            }
            if (fBest > 0)
            {
                if (fBest > bestLen)
                {
                    bestLen = fBest;
                    subMatches.Clear();
                    subMatches.Add(f);
                }
                else if (fBest == bestLen)
                {
                    subMatches.Add(f);
                }
            }
        }
        if (subMatches.Count > 0)
            return DisambiguateTrack(subMatches, subHeaderText);

        // 3. Fuzzy edit distance fallback for noisy OCR
        var fuzzyMatches = new List<RepFaction>();
        int bestScore = 0;
        foreach (var f in db.Factions)
        {
            int fSim = 0;
            foreach (var c in GetMatchCandidates(f))
            {
                string fn = NormalizeAlphaNum(c);
                int maxLen = Math.Max(norm.Length, fn.Length);
                if (maxLen <= 0) continue;
                int dist = Levenshtein(norm, fn);
                int sim = (int)Math.Round((1.0 - (double)dist / maxLen) * 100.0);
                if (sim > fSim) fSim = sim;
            }
            if (fSim >= 70)
            {
                if (fSim > bestScore)
                {
                    bestScore = fSim;
                    fuzzyMatches.Clear();
                    fuzzyMatches.Add(f);
                }
                else if (fSim == bestScore)
                {
                    fuzzyMatches.Add(f);
                }
            }
        }
        if (fuzzyMatches.Count > 0)
            return DisambiguateTrack(fuzzyMatches, subHeaderText);

        return null;
    }

    private static List<string> GetMatchCandidates(RepFaction f)
    {
        var list = new List<string> { f.Name, f.Id };
        if (f.OcrAliases != null)
            list.AddRange(f.OcrAliases);
        return list;
    }

    private static bool FactionMatchesExact(RepFaction f, string norm)
    {
        if (NormalizeAlphaNum(f.Name) == norm || NormalizeAlphaNum(f.Id) == norm)
            return true;
        if (f.OcrAliases != null)
        {
            foreach (var a in f.OcrAliases)
            {
                if (NormalizeAlphaNum(a) == norm)
                    return true;
            }
        }
        return false;
    }

    private static RepFaction DisambiguateTrack(List<RepFaction> matches, string subHeaderText)
    {
        if (matches.Count == 1) return matches[0];

        string subNorm = NormalizeAlphaNum(subHeaderText);
        if (!string.IsNullOrEmpty(subNorm))
        {
            foreach (var f in matches)
            {
                string trk = NormalizeAlphaNum(string.IsNullOrWhiteSpace(f.Track) ? f.Category : f.Track);
                if (!string.IsNullOrEmpty(trk) && (subNorm.Contains(trk) || trk.Contains(subNorm)))
                    return f;
            }
            if (subNorm.Contains("STAND"))
            {
                foreach (var f in matches)
                    if (f.Id.EndsWith("-standing", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(f.Track, "Standing", StringComparison.OrdinalIgnoreCase))
                        return f;
            }
            else if (subNorm.Contains("HAUL"))
            {
                foreach (var f in matches)
                    if (string.Equals(f.Track, "Hauling", StringComparison.OrdinalIgnoreCase))
                        return f;
            }
            else if (subNorm.Contains("SECUR"))
            {
                foreach (var f in matches)
                    if (string.Equals(f.Track, "Security", StringComparison.OrdinalIgnoreCase))
                        return f;
            }
            else if (subNorm.Contains("BOUNTY"))
            {
                foreach (var f in matches)
                    if (string.Equals(f.Track, "Bounty Hunting", StringComparison.OrdinalIgnoreCase))
                        return f;
            }
        }

        // Default to primary track (non -standing) when sub-header is empty/unreadable
        foreach (var f in matches)
        {
            if (!f.Id.EndsWith("-standing", StringComparison.OrdinalIgnoreCase))
                return f;
        }
        return matches[0];
    }

    public static string NormalizeAlphaNum(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (char ch in s.ToUpperInvariant())
        {
            if (char.IsLetterOrDigit(ch))
                sb.Append(ch);
        }
        return sb.ToString();
    }

    private static int Levenshtein(string a, string b)
    {
        int n = a.Length, m = b.Length;
        if (n == 0) return m;
        if (m == 0) return n;
        int[] prev = new int[m + 1];
        int[] curr = new int[m + 1];
        for (int j = 0; j <= m; j++) prev[j] = j;
        for (int i = 1; i <= n; i++)
        {
            curr[0] = i;
            for (int j = 1; j <= m; j++)
            {
                int cost = (a[i - 1] == b[j - 1]) ? 0 : 1;
                curr[j] = Math.Min(Math.Min(curr[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
            }
            (prev, curr) = (curr, prev);
        }
        return prev[m];
    }

    public static string DetectStarCitizenLiveFolder(string configuredGameFolder)
    {
        if (!string.IsNullOrWhiteSpace(configuredGameFolder) && Directory.Exists(configuredGameFolder))
            return configuredGameFolder;

        string[] candidates = new[]
        {
            @"C:Program FilesRoberts Space IndustriesStarCitizenLIVE",
            @"D:Program FilesRoberts Space IndustriesStarCitizenLIVE",
            @"D:StarCitizenLIVE",
            @"E:StarCitizenLIVE",
            @"C:Roberts Space IndustriesStarCitizenLIVE"
        };
        foreach (string c in candidates)
        {
            if (Directory.Exists(c))
                return c;
        }
        return "";
    }

    public static string DetectScreenshotsFolder(string configuredGameFolder)
    {
        string live = DetectStarCitizenLiveFolder(configuredGameFolder);
        if (!string.IsNullOrEmpty(live))
        {
            string ss = Path.Combine(live, "ScreenShots");
            if (Directory.Exists(ss)) return ss;
        }
        return "";
    }
}
