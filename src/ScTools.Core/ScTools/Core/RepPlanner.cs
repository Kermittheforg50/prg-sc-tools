using System;
using System.Collections.Generic;
using System.Linq;

namespace ScTools.Core;

public static class RepPlanner
{
    public static RepPlanResult PlanPreset(RepContractsDb db, RepStandingStore store, string presetId, string routeId)
    {
        var preset = db.GoalPresets.FirstOrDefault(p => string.Equals(p.Id, presetId, StringComparison.OrdinalIgnoreCase))
            ?? db.GoalPresets.FirstOrDefault();
        if (preset == null)
            return new RepPlanResult { Title = "No Goal Presets Found", AllMet = true };

        var route = preset.Routes.FirstOrDefault(r => string.Equals(r.Id, routeId, StringComparison.OrdinalIgnoreCase))
            ?? preset.Routes.FirstOrDefault();

        var allowed = route != null && route.AllowedContractIds != null && route.AllowedContractIds.Count > 0
            ? new HashSet<string>(route.AllowedContractIds, StringComparer.OrdinalIgnoreCase)
            : null;

        var targets = preset.Requirements.Select(r => (r.FactionId, r.TargetRankIndex, r.TargetRep, r.Label)).ToList();
        var result = BuildPlan(db, store, preset.Name, preset.Description, targets, allowed);
        if (route != null && !string.IsNullOrEmpty(route.Description))
            result.Note = route.Name + ": " + route.Description;
        return result;
    }

    public static RepPlanResult PlanCustomTarget(RepContractsDb db, RepStandingStore store, string factionId, int targetRankIndex)
    {
        var faction = db.FindFaction(factionId);
        if (faction == null)
            return new RepPlanResult { Title = "Select a Faction", AllMet = true };

        int targetRep = db.GetThreshold(faction, targetRankIndex);
        string targetRankName = db.GetRankName(faction, targetRankIndex);
        string label = faction.Name + " — " + targetRankName + " (" + targetRep.ToString("N0") + " rep)";
        var targets = new List<(string, int, int, string)> { (faction.Id, targetRankIndex, targetRep, label) };

        string note = faction.ThresholdsVerified
            ? "Using verified Alpha 5.0 rep thresholds."
            : "Note: " + (string.IsNullOrEmpty(faction.ThresholdNote) ? "Estimated thresholds." : faction.ThresholdNote);

        var res = BuildPlan(db, store, "Custom Goal: " + faction.Name + " → " + targetRankName, note, targets, null);
        return res;
    }

    private static RepPlanResult BuildPlan(
        RepContractsDb db,
        RepStandingStore store,
        string title,
        string description,
        List<(string FactionId, int TargetRankIndex, int TargetRep, string Label)> targets,
        HashSet<string> allowedContractIds)
    {
        var result = new RepPlanResult
        {
            Title = title,
            Description = description
        };

        var simRep = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in db.Factions)
        {
            var st = RepDb.GetStanding(db, store, f.Id);
            simRep[f.Id] = st.EstimatedRep;
        }

        foreach (var t in targets)
        {
            var f = db.FindFaction(t.FactionId);
            var st = RepDb.GetStanding(db, store, t.FactionId);
            result.Requirements.Add(new RepPlanRequirementStatus
            {
                FactionId = t.FactionId,
                FactionName = f?.Name ?? t.FactionId,
                Label = string.IsNullOrEmpty(t.Label) ? (f?.Name ?? t.FactionId) : t.Label,
                CurrentRep = st.EstimatedRep,
                TargetRep = t.TargetRep,
                CurrentRankIndex = st.RankIndex,
                CurrentRankName = db.GetRankName(f, st.RankIndex),
                TargetRankIndex = t.TargetRankIndex,
                TargetRankName = db.GetRankName(f, t.TargetRankIndex)
            });
        }

        // Gather eligible contracts
        var pool = db.Contracts
            .Where(c => allowedContractIds == null || allowedContractIds.Contains(c.Id))
            .Where(c => c.Rewards != null && c.Rewards.Count > 0)
            .ToList();

        var usedOneTime = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // If user already has rep past a one-time opener's unlock threshold, treat it as already done
        foreach (var c in pool)
        {
            if (!c.Repeatable && !string.IsNullOrEmpty(c.UnlockFactionId))
            {
                int cur = simRep.TryGetValue(c.UnlockFactionId, out var r) ? r : 0;
                int primaryGain = c.RepFor(c.UnlockFactionId);
                if (primaryGain > 0 && cur >= c.UnlockMinRep + primaryGain)
                    usedOneTime.Add(c.Id);
            }
        }

        var stepList = new List<RepPlanStep>();
        const int maxSafetyIterations = 500;
        int iter = 0;

        while (iter < maxSafetyIterations)
        {
            iter++;
            // Check which targets still need rep
            var unmet = targets.Where(t => (simRep.TryGetValue(t.FactionId, out var r) ? r : 0) < t.TargetRep).ToList();
            if (unmet.Count == 0)
                break;

            // Pick best unlocked contract that advances unmet target(s) most efficiently
            RepContract best = null;
            double bestScore = -1.0;

            foreach (var c in pool)
            {
                if (!c.Repeatable && usedOneTime.Contains(c.Id))
                    continue;

                int unlockCur = string.IsNullOrEmpty(c.UnlockFactionId)
                    ? int.MaxValue
                    : (simRep.TryGetValue(c.UnlockFactionId, out var ur) ? ur : 0);
                if (unlockCur < c.UnlockMinRep)
                    continue;

                // Score = sum of useful rep toward unmet targets, with slight bonus for unlocking next tier
                double score = 0;
                foreach (var u in unmet)
                {
                    int gain = c.RepFor(u.FactionId);
                    if (gain > 0)
                    {
                        int cur = simRep.TryGetValue(u.FactionId, out var cr) ? cr : 0;
                        int needed = Math.Max(0, u.TargetRep - cur);
                        // Give full weight to useful rep, small tiebreak for total payout
                        score += Math.Min(gain, needed) + gain * 0.05;
                    }
                }
                // Special case: one-time opener that unlocks higher-tier contracts (e.g. Covalex intro 6 SCU)
                if (!c.Repeatable && score > 0)
                {
                    bool unlocksHigher = pool.Any(other =>
                        other.Repeatable &&
                        string.Equals(other.UnlockFactionId, c.UnlockFactionId, StringComparison.OrdinalIgnoreCase) &&
                        other.UnlockMinRep > unlockCur &&
                        other.UnlockMinRep <= unlockCur + c.RepFor(c.UnlockFactionId));
                    if (unlocksHigher)
                        score += 1000.0;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = c;
                }
            }

            if (best == null || bestScore <= 0)
                break;

            if (!best.Repeatable)
                usedOneTime.Add(best.Id);

            // Apply contract rewards
            foreach (var rw in best.Rewards)
            {
                simRep[rw.FactionId] = (simRep.TryGetValue(rw.FactionId, out var cr) ? cr : 0) + rw.Rep;
            }

            // Merge into last step if same contract
            if (stepList.Count > 0 && string.Equals(stepList[stepList.Count - 1].Contract.Id, best.Id, StringComparison.OrdinalIgnoreCase))
            {
                var last = stepList[stepList.Count - 1];
                last.Runs++;
                foreach (var rw in best.Rewards)
                {
                    last.RepGained[rw.FactionId] = (last.RepGained.TryGetValue(rw.FactionId, out var g) ? g : 0) + rw.Rep;
                }
            }
            else
            {
                var gained = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var rw in best.Rewards)
                    gained[rw.FactionId] = rw.Rep;
                stepList.Add(new RepPlanStep
                {
                    Contract = best,
                    Runs = 1,
                    Reason = best.BoardTab + (string.IsNullOrEmpty(best.UnlockRankName) ? "" : " • Unlocks at " + best.UnlockRankName),
                    RepGained = gained
                });
            }
        }

        result.Steps = stepList;
        result.TotalRuns = stepList.Sum(s => s.Runs);
        result.AllMet = result.Requirements.All(r => r.IsMet);
        return result;
    }
}
