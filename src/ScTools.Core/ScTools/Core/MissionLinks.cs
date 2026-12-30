using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ScTools.Core;

/// <summary>Result of matching a blueprint's contract name to the Rep tracker Missions list.</summary>
public sealed class MissionLinkResult
{
    /// <summary>All contracts that match, best first.</summary>
    public List<RepContract> Matches = new List<RepContract>();
    /// <summary>The contract to select (first of Matches), or null.</summary>
    public RepContract Best => Matches.Count > 0 ? Matches[0] : null;
    /// <summary>How the match was made: "linked ids", "exact title", "loose title", or "none".</summary>
    public string How = "none";
}

/// <summary>
/// Links between blueprints and Rep contracts: blueprint -> contract (for the Blueprints tab jump),
/// contract -> blueprint pool (for the mission details), and aUEC payout range text.
/// </summary>
public static class MissionLinks
{
    /// <summary>
    /// Finds the Rep contracts behind one contract name listed under a blueprint.
    /// Uses the stored missionContractIds for that mission index when present; otherwise matches by
    /// title (exact, then loose). Same-title contracts from different factions are all returned;
    /// when a faction hint is given, contracts of that faction (board, giver, or reward) come first.
    /// </summary>
    public static MissionLinkResult FindContracts(RepContractsDb db, Recipe recipe, int missionIndex, string factionHint = null)
    {
        var res = new MissionLinkResult();
        if (db == null || db.Contracts == null || recipe == null || missionIndex < 0 || missionIndex >= recipe.Missions.Count)
            return res;
        string title = recipe.Missions[missionIndex];

        if (recipe.MissionContractIds != null && missionIndex < recipe.MissionContractIds.Count)
        {
            var ids = recipe.MissionContractIds[missionIndex];
            if (ids != null)
            {
                foreach (string id in ids)
                {
                    var c = db.Contracts.FirstOrDefault(x => x != null && string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
                    if (c != null && !res.Matches.Contains(c)) res.Matches.Add(c);
                }
            }
            if (res.Matches.Count > 0) res.How = "linked ids";
        }

        if (res.Matches.Count == 0 && !string.IsNullOrWhiteSpace(title))
        {
            string t = title.Trim();
            res.Matches = db.Contracts.Where(c => c != null && string.Equals((c.Name ?? "").Trim(), t, StringComparison.OrdinalIgnoreCase)).ToList();
            if (res.Matches.Count > 0) res.How = "exact title";
            if (res.Matches.Count == 0)
            {
                string loose = LooseTitle(t);
                if (loose.Length > 0)
                {
                    res.Matches = db.Contracts.Where(c => c != null && LooseTitle(c.Name) == loose).ToList();
                    if (res.Matches.Count == 0)
                        res.Matches = db.Contracts.Where(c => c != null && LooseTitle(c.GetBaseTitle()) == loose).ToList();
                    if (res.Matches.Count > 0) res.How = "loose title";
                }
            }
        }

        if (res.Matches.Count > 1)
        {
            // Same title on several boards: prefer the contract whose own blueprint pool lists this blueprint,
            // then a faction hint, then faction name so the choice is stable.
            string bpName = recipe.Name ?? "";
            res.Matches = res.Matches
                .OrderByDescending(c => c.BlueprintPool != null && c.BlueprintPool.Any(b => string.Equals(b, bpName, StringComparison.OrdinalIgnoreCase)) ? 1 : 0)
                .ThenByDescending(c => FactionMatches(db, c, factionHint) ? 1 : 0)
                .ThenBy(c => FactionName(db, c.BoardFactionId), StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.Id, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        return res;
    }

    /// <summary>Index of a mission title inside a recipe's Missions list, or -1.</summary>
    public static int IndexOfMission(Recipe recipe, string title)
    {
        if (recipe == null || title == null) return -1;
        for (int i = 0; i < recipe.Missions.Count; i++)
            if (string.Equals(recipe.Missions[i], title, StringComparison.Ordinal)) return i;
        for (int i = 0; i < recipe.Missions.Count; i++)
            if (string.Equals((recipe.Missions[i] ?? "").Trim(), title.Trim(), StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    private static bool FactionMatches(RepContractsDb db, RepContract c, string hint)
    {
        if (string.IsNullOrWhiteSpace(hint)) return false;
        string h = LooseTitle(hint);
        if (h.Length == 0) return false;
        if (LooseTitle(c.BoardFactionId) == h || LooseTitle(FactionName(db, c.BoardFactionId)) == h) return true;
        if (LooseTitle(c.MissionGiver) == h) return true;
        if (c.Rewards != null)
            foreach (var rw in c.Rewards)
                if (rw != null && (LooseTitle(rw.FactionId) == h || LooseTitle(FactionName(db, rw.FactionId)) == h)) return true;
        return false;
    }

    private static string FactionName(RepContractsDb db, string id)
    {
        var f = db?.FindFaction(id ?? "");
        return f?.Name ?? id ?? "";
    }

    /// <summary>Lower-case letters and digits only, curly quotes straightened, placeholders kept as words.</summary>
    public static string LooseTitle(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var sb = new StringBuilder();
        foreach (char ch in s.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' ');
        }
        return sb.ToString().Trim();
    }

    /// <summary>
    /// Blueprint pool of a contract: the stored pool from the Wiki API when present, otherwise every
    /// blueprint whose mission list links to this contract (by id, or by title when no ids are stored).
    /// Returns blueprint names, sorted.
    /// </summary>
    public static List<string> BlueprintPoolFor(RepContract c, IEnumerable<Recipe> recipes)
    {
        var names = new List<string>();
        if (c == null) return names;
        if (c.BlueprintPool != null && c.BlueprintPool.Count > 0)
        {
            names.AddRange(c.BlueprintPool.Where(x => !string.IsNullOrWhiteSpace(x)));
        }
        else if (recipes != null)
        {
            string ct = LooseTitle(c.Name);
            foreach (var r in recipes)
            {
                if (r == null || r.IsWikelo) continue;
                bool hit = false;
                for (int i = 0; i < r.Missions.Count && !hit; i++)
                {
                    if (r.MissionContractIds != null && i < r.MissionContractIds.Count && r.MissionContractIds[i] != null && r.MissionContractIds[i].Count > 0)
                        hit = r.MissionContractIds[i].Any(id => string.Equals(id, c.Id, StringComparison.OrdinalIgnoreCase));
                    else
                        hit = ct.Length > 0 && LooseTitle(r.Missions[i]) == ct;
                }
                if (hit) names.Add(r.Name);
            }
        }
        return names.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Drop chance text for pool entry i, or empty when the chance is 100% / not listed.</summary>
    public static string PoolChanceText(RepContract c, string blueprintName)
    {
        if (c?.BlueprintPool == null || c.BlueprintChance == null || c.BlueprintChance.Count == 0) return "";
        int i = c.BlueprintPool.FindIndex(x => string.Equals(x, blueprintName, StringComparison.OrdinalIgnoreCase));
        if (i < 0 || i >= c.BlueprintChance.Count) return "";
        double ch = c.BlueprintChance[i];
        if (ch >= 100 || ch <= 0) return "";
        return ch.ToString("0.#", CultureInfo.InvariantCulture) + "% chance";
    }

    /// <summary>
    /// aUEC payout as a range: "45,000–52,000 aUEC", a single value when min equals max,
    /// and "—" when the payout is unknown. Non-aUEC currencies keep their own name.
    /// </summary>
    public static string PayoutRangeText(RepContract c)
    {
        if (c == null) return "—";
        int lo = c.RewardMin, hi = c.RewardMax;
        if (lo <= 0 && hi <= 0) return "—";
        if (lo <= 0) lo = hi;
        if (hi <= 0) hi = lo;
        if (lo > hi) { int t = lo; lo = hi; hi = t; }
        string cur = string.IsNullOrWhiteSpace(c.RewardCurrency) ? "aUEC" : c.RewardCurrency.Trim();
        if (lo == hi) return lo.ToString("N0", CultureInfo.InvariantCulture) + " " + cur;
        return lo.ToString("N0", CultureInfo.InvariantCulture) + "–" + hi.ToString("N0", CultureInfo.InvariantCulture) + " " + cur;
    }

    /// <summary>Sort key for the payout column: the upper end of the range, -1 when unknown (sorts last when descending).</summary>
    public static int PayoutSortKey(RepContract c)
    {
        if (c == null) return -1;
        int v = Math.Max(c.RewardMin, c.RewardMax);
        return v > 0 ? v : -1;
    }
}
