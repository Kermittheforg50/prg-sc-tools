using System;
using System.Collections.Generic;
using System.Linq;

namespace ScTools.Core;

/// <summary>Columns of the Rep tab Missions grid that can be sorted by clicking their header.</summary>
public enum MissionSortColumn
{
    None = -1,
    Contract = 0,
    Faction = 1,
    RepGain = 2,
    Unlock = 3,
    BoardType = 4,
    Payout = 5
}

/// <summary>
/// Sorting for the virtualized Missions grid on the Rep tab.
/// Text columns start A-&gt;Z, Rep Gain starts with the highest total rep first,
/// and Unlock starts with the lowest required rep (unlocked) first.
/// </summary>
public static class MissionSort
{
    public const int SortableColumnCount = 6;

    /// <summary>Direction used on the first click of a column. True = descending.</summary>
    public static bool FirstClickDescending(MissionSortColumn column)
    {
        return column == MissionSortColumn.RepGain || column == MissionSortColumn.Payout;
    }

    /// <summary>
    /// Works out the next sort state when a header is clicked: first click uses the
    /// column's default direction, clicking the same column again flips it.
    /// </summary>
    public static (MissionSortColumn Column, bool Descending) NextState(MissionSortColumn current, bool currentDescending, int clickedColumn)
    {
        if (clickedColumn < 0 || clickedColumn >= SortableColumnCount)
            return (current, currentDescending);
        var clicked = (MissionSortColumn)clickedColumn;
        if (clicked == current)
            return (clicked, !currentDescending);
        return (clicked, FirstClickDescending(clicked));
    }

    /// <summary>Arrow shown on the active column header.</summary>
    public static string Arrow(bool descending)
    {
        return descending ? "▼" : "▲";
    }

    public static int TotalRep(RepContract c)
    {
        if (c?.Rewards == null) return 0;
        int sum = 0;
        for (int i = 0; i < c.Rewards.Count; i++)
            sum += c.Rewards[i].Rep;
        return sum;
    }

    /// <summary>Required rep for the Unlock column; contracts with no requirement count as 0 (unlocked).</summary>
    public static int UnlockRequirement(RepContract c)
    {
        if (c == null || string.IsNullOrEmpty(c.UnlockFactionId)) return 0;
        return Math.Max(0, c.UnlockMinRep);
    }

    public static string BoardTypeText(RepContract c)
    {
        if (c == null) return "";
        return $"[{c.BoardTab}] [{c.ShipClass}]" + (c.IsDualRep ? " [DUAL-REP]" : "");
    }

    /// <summary>Returns a new list sorted by the given column. Ties fall back to contract name (A-&gt;Z).</summary>
    public static List<RepContract> Sort(IEnumerable<RepContract> rows, MissionSortColumn column, bool descending, Func<string, string> factionName)
    {
        var list = (rows ?? Enumerable.Empty<RepContract>()).Where(c => c != null).ToList();
        if (column == MissionSortColumn.None || list.Count < 2)
            return list;
        factionName ??= (id => id ?? "");
        var byName = StringComparer.OrdinalIgnoreCase;

        IOrderedEnumerable<RepContract> ordered;
        switch (column)
        {
            case MissionSortColumn.Contract:
                ordered = descending
                    ? list.OrderByDescending(c => c.Name ?? "", byName)
                    : list.OrderBy(c => c.Name ?? "", byName);
                break;
            case MissionSortColumn.Faction:
                ordered = descending
                    ? list.OrderByDescending(c => factionName(c.BoardFactionId) ?? "", byName)
                    : list.OrderBy(c => factionName(c.BoardFactionId) ?? "", byName);
                break;
            case MissionSortColumn.RepGain:
                ordered = descending
                    ? list.OrderByDescending(TotalRep)
                    : list.OrderBy(TotalRep);
                break;
            case MissionSortColumn.Unlock:
                ordered = descending
                    ? list.OrderByDescending(UnlockRequirement)
                    : list.OrderBy(UnlockRequirement);
                break;
            case MissionSortColumn.BoardType:
                ordered = descending
                    ? list.OrderByDescending(BoardTypeText, byName)
                    : list.OrderBy(BoardTypeText, byName);
                break;
            case MissionSortColumn.Payout:
                // Unknown payouts (-1) always go last, whichever direction is chosen.
                ordered = descending
                    ? list.OrderBy(c => MissionLinks.PayoutSortKey(c) < 0 ? 1 : 0).ThenByDescending(MissionLinks.PayoutSortKey).ThenByDescending(c => Math.Max(0, c.RewardMin))
                    : list.OrderBy(c => MissionLinks.PayoutSortKey(c) < 0 ? 1 : 0).ThenBy(MissionLinks.PayoutSortKey).ThenBy(c => Math.Max(0, c.RewardMin));
                break;
            default:
                return list;
        }
        if (column != MissionSortColumn.Contract)
            ordered = ordered.ThenBy(c => c.Name ?? "", byName);
        return ordered.ToList();
    }
}
