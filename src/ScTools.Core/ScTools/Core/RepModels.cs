using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ScTools.Core;

public sealed class RepContractsDb
{
    public int SchemaVersion { get; set; } = 1;
    public string GameVersion { get; set; } = "";
    public string Updated { get; set; } = "";
    public Dictionary<string, List<string>> Ladders { get; set; } = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
    public List<RepFaction> Factions { get; set; } = new List<RepFaction>();
    public List<RepContract> Contracts { get; set; } = new List<RepContract>();
    public List<RepGoalPreset> GoalPresets { get; set; } = new List<RepGoalPreset>();

    public RepFaction FindFaction(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        for (int i = 0; i < Factions.Count; i++)
        {
            if (string.Equals(Factions[i].Id, id, StringComparison.OrdinalIgnoreCase))
                return Factions[i];
        }
        return null;
    }

    public List<string> GetRanks(RepFaction faction)
    {
        if (faction != null && !string.IsNullOrEmpty(faction.Ladder) && Ladders.TryGetValue(faction.Ladder, out var ranks))
            return ranks;
        return new List<string>();
    }

    public string GetRankName(RepFaction faction, int rankIndex)
    {
        var ranks = GetRanks(faction);
        if (ranks.Count == 0) return "Rank " + rankIndex;
        int clamped = Math.Max(0, Math.Min(ranks.Count - 1, rankIndex));
        return ranks[clamped];
    }

    public int GetThreshold(RepFaction faction, int rankIndex)
    {
        if (faction == null || faction.RankThresholds == null || faction.RankThresholds.Count == 0)
            return 0;
        int clamped = Math.Max(0, Math.Min(faction.RankThresholds.Count - 1, rankIndex));
        return faction.RankThresholds[clamped];
    }
}

public sealed class RepFaction
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Track { get; set; } = "";
    public List<string> OcrAliases { get; set; } = new List<string>();
    public string Category { get; set; } = "";
    public string Ladder { get; set; } = "";
    public bool ThresholdsVerified { get; set; }
    public string ThresholdNote { get; set; } = "";
    public List<int> RankThresholds { get; set; } = new List<int>();
}

public sealed class RepContract
{
    private static readonly Regex SuffixRegex = new Regex(@"s*(?:([^)]*)|#d+)s*$", RegexOptions.Compiled);

    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string BoardFactionId { get; set; } = "";
    public string BoardTab { get; set; } = "";
    public string Location { get; set; } = "";
    public string ShipClass { get; set; } = "Any";
    public string CargoNote { get; set; } = "";
    public string Warning { get; set; } = "";
    public string UnlockFactionId { get; set; } = "";
    public int UnlockMinRep { get; set; }
    public string UnlockRankName { get; set; } = "";
    public bool Repeatable { get; set; } = true;
    public List<RepReward> Rewards { get; set; } = new List<RepReward>();
    public List<string> LogPatterns { get; set; } = new List<string>();

    // Extended mission info (v3.1.1)
    public string MissionGiver { get; set; } = "";
    public string MissionType { get; set; } = "";
    public string Description { get; set; } = "";
    public int RewardMin { get; set; }
    public int RewardMax { get; set; }
    public string RewardCurrency { get; set; } = "";
    public string Legality { get; set; } = "";
    public bool HasCombat { get; set; }
    public bool Shareable { get; set; } = true;
    public int TimeLimitMinutes { get; set; }
    public string Cooldown { get; set; } = "";
    public string ChainInfo { get; set; } = "";
    public string WikiUrl { get; set; } = "";

    /// <summary>Blueprint names this contract can drop (Star Citizen Wiki API mission blueprint pool). Empty when the contract has no blueprint reward.</summary>
    public List<string> BlueprintPool { get; set; } = new List<string>();
    /// <summary>Drop chance (%) per blueprint in BlueprintPool, same order. Empty when every blueprint is 100%.</summary>
    public List<double> BlueprintChance { get; set; } = new List<double>();

    public bool IsDualRep => Rewards != null && Rewards.Count > 1;

    public int RepFor(string factionId)
    {
        if (Rewards == null || string.IsNullOrEmpty(factionId)) return 0;
        for (int i = 0; i < Rewards.Count; i++)
        {
            if (string.Equals(Rewards[i].FactionId, factionId, StringComparison.OrdinalIgnoreCase))
                return Rewards[i].Rep;
        }
        return 0;
    }

    public string GetBaseTitle()
    {
        string s = (Name ?? "").Trim();
        while (!string.IsNullOrEmpty(s))
        {
            string next = SuffixRegex.Replace(s, "").Trim();
            if (next == s || string.IsNullOrEmpty(next)) break;
            s = next;
        }
        return s;
    }

    public string GetPayText()
    {
        if (RewardMin <= 0 && RewardMax <= 0) return "";
        string cur = string.IsNullOrWhiteSpace(RewardCurrency) ? "aUEC" : RewardCurrency;
        if (RewardMax > RewardMin && RewardMin > 0)
            return $"{RewardMin:N0}–{RewardMax:N0} {cur}";
        int val = Math.Max(RewardMin, RewardMax);
        return $"{val:N0} {cur}";
    }

    public string GetScmdbUrl()
    {
        string q = GetBaseTitle();
        if (string.IsNullOrWhiteSpace(q))
            return "https://scmdb.net/?page=missions";
        return "https://scmdb.net/?page=missions&search=" + Uri.EscapeDataString(q);
    }
}

public sealed class RepReward
{
    public string FactionId { get; set; } = "";
    public int Rep { get; set; }
}

public sealed class RepGoalPreset
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public List<RepGoalRequirement> Requirements { get; set; } = new List<RepGoalRequirement>();
    public List<RepGoalRoute> Routes { get; set; } = new List<RepGoalRoute>();
}

public sealed class RepGoalRequirement
{
    public string FactionId { get; set; } = "";
    public int TargetRankIndex { get; set; }
    public int TargetRep { get; set; }
    public string Label { get; set; } = "";
}

public sealed class RepGoalRoute
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public List<string> AllowedContractIds { get; set; } = new List<string>();
}

public sealed class FactionStanding
{
    public string FactionId { get; set; } = "";
    public int RankIndex { get; set; }
    public double ProgressPct { get; set; }
    public int EstimatedRep { get; set; }
    public string Source { get; set; } = "default";
    public string UpdatedUtc { get; set; } = "";
}

public sealed class RepStandingStore
{
    public int SchemaVersion { get; set; } = 1;
    public Dictionary<string, FactionStanding> Standings { get; set; } = new Dictionary<string, FactionStanding>(StringComparer.OrdinalIgnoreCase);
    public int ManualRunsLogged { get; set; }
    public int AutoLogRunsLogged { get; set; }
}

public sealed class RepPlanStep
{
    public RepContract Contract { get; set; }
    public int Runs { get; set; }
    public string Reason { get; set; } = "";
    public Dictionary<string, int> RepGained { get; set; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
}

public sealed class RepPlanRequirementStatus
{
    public string FactionId { get; set; } = "";
    public string FactionName { get; set; } = "";
    public string Label { get; set; } = "";
    public int CurrentRep { get; set; }
    public int TargetRep { get; set; }
    public int CurrentRankIndex { get; set; }
    public string CurrentRankName { get; set; } = "";
    public int TargetRankIndex { get; set; }
    public string TargetRankName { get; set; } = "";
    public bool IsMet => CurrentRep >= TargetRep;
    public double CompletionPct => TargetRep <= 0 ? 100.0 : Math.Max(0.0, Math.Min(100.0, (CurrentRep * 100.0) / TargetRep));
}

public sealed class RepPlanResult
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public List<RepPlanRequirementStatus> Requirements { get; set; } = new List<RepPlanRequirementStatus>();
    public List<RepPlanStep> Steps { get; set; } = new List<RepPlanStep>();
    public int TotalRuns { get; set; }
    public bool AllMet { get; set; }
    public string Note { get; set; } = "";
}

public sealed class DelphiScanResult
{
    public bool Success { get; set; }
    public string ScanState { get; set; } = "None"; // Active, Maxed, Unstarted, None
    public string Error { get; set; } = "";
    public string SourceFile { get; set; } = "";
    public string RawOcrHeader { get; set; } = "";
    public string RawOcrSubHeader { get; set; } = "";
    /// <summary>Raw OCR text of every header crop variant tried, for the scan log.</summary>
    public string OcrVariants { get; set; } = "";
    /// <summary>Which header variant (or "file name") produced the faction match.</summary>
    public string OcrVariantUsed { get; set; } = "";
    /// <summary>OCR engine / PowerShell failure text, empty when OCR ran.</summary>
    public string OcrError { get; set; } = "";
    public string MatchedFactionId { get; set; } = "";
    public string MatchedFactionName { get; set; } = "";
    public int ActiveTileIndex { get; set; } = -1;
    public int ActiveTileRow { get; set; } = -1;
    public int ActiveTileCol { get; set; } = -1;
    public int BorderSidesDetected { get; set; }
    public int BorderPixelCount { get; set; }
    public double ProgressPct { get; set; }
    public int CompletedTilesDetected { get; set; }
    public int TileX0 { get; set; }
    public int TileY0 { get; set; }
    public int TileX1 { get; set; }
    public int TileY1 { get; set; }
}
