using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ScTools.Core;

public sealed class RepLogMatch
{
    public RepContract Contract { get; set; }
    public string RawLine { get; set; } = "";
    public DateTime DetectedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Watches Star Citizen Game.log for contract completions and maps them to Rep contracts.
///
/// Primary completion signal (4.x and 5.0):
///   &lt;EndMission&gt; ... MissionId[guid] ... CompletionType[Complete] ...
/// Also tracks &lt;MissionEnded&gt; ... mission_id guid - mission_state MISSION_STATE_COMPLETED.
/// Titles come from earlier "Contract Accepted: &lt;title&gt;" (preferred) or "Contract Shared: &lt;title&gt;"
/// (fallback) notifications with the same MissionId, or from "Contract Complete: &lt;title&gt;" (4.x)
/// and bare-title notifications (5.0) when confirmed by EndMission / MissionEnded for the same MissionId.
/// Failed, abandoned, accepted, shared, available, blueprint, and objective lines never count.
/// </summary>
public sealed class RepLogWatcher
{
    private string lastFile = "";
    private long lastOffset = -1;
    private string pendingPartial = "";
    private readonly HashSet<string> recentDedup = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> completedMissionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> confirmedCompletedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> acceptedTitles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> sharedTitles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public string CurrentLogPath { get; private set; } = "";
    /// <summary>Last complete log line read by the watcher.</summary>
    public string LastLineRead { get; private set; } = "";
    /// <summary>Last error while finding or reading Game.log. Empty when the last poll worked.</summary>
    public string LastError { get; private set; } = "";
    /// <summary>Short status for the UI.</summary>
    public string StatusText { get; private set; } = "Live log tracking off";
    public DateTime LastPollUtc { get; private set; }
    public int CompletionsDetected { get; private set; }

    private static readonly Regex NotificationRx = new Regex(
        "Added notification\\s+\"(?<text>.*?)\"\\s*\\[[^\\]]*\\](?<rest>.*)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex MissionIdRx = new Regex(
        "MissionId\\s*:?\\s*\\[?\\s*(?<id>[0-9a-fA-F-]{8,})",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex EndMissionRx = new Regex(
        "<EndMission>.*?MissionId\\s*\\[\\s*(?<id>[^\\]\\s]+)\\s*\\].*?CompletionType\\s*\\[\\s*(?<type>[A-Za-z]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex MissionEndedRx = new Regex(
        "<MissionEnded>.*?mission_id\\s+\\[?(?<id>[0-9a-fA-F-]{8,})\\]?\\s*-\\s*mission_state\\s+(?<state>[A-Za-z0-9_]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex EmTagBlockRx = new Regex(
        "<EM\\d+>.*?</EM\\d+>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex StrayEmTagRx = new Regex(
        "</?EM\\d+>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex MultiSpaceRx = new Regex(
        "[\\s\\u00A0]+",
        RegexOptions.Compiled);
    private static readonly Regex PlaceholderRx = new Regex(
        "\\[[^\\]]+\\]",
        RegexOptions.Compiled);
    private static readonly Regex TrailingParenRx = new Regex(
        "\\s*\\([^()]+\\)\\s*$",
        RegexOptions.Compiled);
    private static readonly Regex RegionalSuffixRx = new Regex(
        "\\s*\\((?:Regional,\\s*Nyx|Stanton/Pyro/Nyx|Stanton|Pyro|Nyx)(?:,\\s*[^)]+)?\\)\\s*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly string[] NonCompletionPrefixes = new[]
    {
        "Contract Accepted:",
        "Contract Shared:",
        "Contract Failed:",
        "Contract Available:",
        "Contract Withdrawn:",
        "Contract Abandoned:",
        "New Objective:",
        "Objective Complete:",
        "Objective Failed:",
        "Objective Withdrawn:",
        "Received Blueprint:"
    };

    private sealed class CompiledTemplate
    {
        public RepContract Contract;
        public Regex Pattern;
        public int LiteralChars;
        public int PlaceholderCount;
    }

    private sealed class MatchIndex
    {
        public RepContractsDb Db;
        public Dictionary<string, RepContract> ExactByName = new Dictionary<string, RepContract>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, RepContract> ExactByPattern = new Dictionary<string, RepContract>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, RepContract> CertAliases = new Dictionary<string, RepContract>(StringComparer.OrdinalIgnoreCase);
        public List<CompiledTemplate> Templates = new List<CompiledTemplate>();
    }

    private static readonly object IndexLock = new object();
    private static MatchIndex CachedIndex;

    private static MatchIndex GetIndex(RepContractsDb db)
    {
        lock (IndexLock)
        {
            if (CachedIndex != null && ReferenceEquals(CachedIndex.Db, db))
                return CachedIndex;
            var idx = BuildIndex(db);
            CachedIndex = idx;
            return idx;
        }
    }

    private static MatchIndex BuildIndex(RepContractsDb db)
    {
        var idx = new MatchIndex { Db = db };
        if (db?.Contracts == null) return idx;

        foreach (var c in db.Contracts)
        {
            if (c == null) continue;
            string normName = NormalizeTitle(c.Name);
            if (normName.Length > 0)
            {
                if (!idx.ExactByName.ContainsKey(normName))
                    idx.ExactByName[normName] = c;

                string stripped = RegionalSuffixRx.Replace(normName, "").Trim();
                if (stripped.Length > 0 && !string.Equals(stripped, normName, StringComparison.OrdinalIgnoreCase))
                {
                    if (!idx.CertAliases.TryGetValue(stripped, out var existing) ||
                        IsPreferredRegionalVariant(normName, NormalizeTitle(existing.Name)))
                    {
                        idx.CertAliases[stripped] = c;
                    }
                }

                if (PlaceholderRx.IsMatch(normName))
                {
                    var tpl = CompileTemplate(c, normName);
                    if (tpl != null) idx.Templates.Add(tpl);
                }
            }

            if (c.LogPatterns != null)
            {
                foreach (var pat in c.LogPatterns)
                {
                    string np = NormalizeTitle(pat);
                    if (np.Length > 0 && !idx.ExactByPattern.ContainsKey(np))
                        idx.ExactByPattern[np] = c;
                }
            }
        }

        idx.Templates.Sort((a, b) =>
        {
            int lit = b.LiteralChars.CompareTo(a.LiteralChars);
            if (lit != 0) return lit;
            return a.PlaceholderCount.CompareTo(b.PlaceholderCount);
        });
        return idx;
    }

    private static bool IsPreferredRegionalVariant(string candidate, string existing)
    {
        bool candMulti = candidate.IndexOf("Stanton/Pyro/Nyx", StringComparison.OrdinalIgnoreCase) >= 0;
        bool existMulti = existing.IndexOf("Stanton/Pyro/Nyx", StringComparison.OrdinalIgnoreCase) >= 0;
        return candMulti && !existMulti;
    }

    private static CompiledTemplate CompileTemplate(RepContract c, string normName)
    {
        var matches = PlaceholderRx.Matches(normName);
        if (matches.Count == 0) return null;
        var sb = new StringBuilder("^");
        int pos = 0;
        int literalChars = 0;
        foreach (Match m in matches)
        {
            if (m.Index > pos)
            {
                string lit = normName.Substring(pos, m.Index - pos);
                literalChars += lit.Trim().Length;
                sb.Append(Regex.Escape(lit));
            }
            sb.Append(".+?");
            pos = m.Index + m.Length;
        }
        if (pos < normName.Length)
        {
            string tail = normName.Substring(pos);
            literalChars += tail.Trim().Length;
            sb.Append(Regex.Escape(tail));
        }
        sb.Append("$");
        if (literalChars < 6) return null;
        return new CompiledTemplate
        {
            Contract = c,
            Pattern = new Regex(sb.ToString(), RegexOptions.Compiled | RegexOptions.IgnoreCase),
            LiteralChars = literalChars,
            PlaceholderCount = matches.Count
        };
    }

    public void Reset()
    {
        lastFile = "";
        lastOffset = -1;
        pendingPartial = "";
        recentDedup.Clear();
        completedMissionIds.Clear();
        confirmedCompletedIds.Clear();
        acceptedTitles.Clear();
        sharedTitles.Clear();
        LastError = "";
        LastLineRead = "";
    }

    public List<RepLogMatch> PollNewCompletions(string gameFolder, RepContractsDb db)
    {
        var matches = new List<RepLogMatch>();
        LastPollUtc = DateTime.UtcNow;
        if (db == null || db.Contracts == null || db.Contracts.Count == 0)
        {
            LastError = "Rep contract data is not loaded.";
            StatusText = "Game.log tracker: " + LastError;
            return matches;
        }

        string folder;
        try
        {
            folder = RepDb.DetectStarCitizenLiveFolder(gameFolder);
        }
        catch (Exception ex)
        {
            LastError = "Could not look for the Star Citizen folder: " + ex.Message;
            StatusText = "Game.log tracker error: " + LastError;
            return matches;
        }
        if (string.IsNullOrEmpty(folder))
        {
            CurrentLogPath = "";
            LastError = "Star Citizen LIVE folder not found" + (string.IsNullOrWhiteSpace(gameFolder) ? " (set Game Folder in Settings)" : " under " + gameFolder);
            StatusText = LastError;
            return matches;
        }

        string logPath = Path.Combine(folder, "Game.log");
        CurrentLogPath = logPath;
        if (!File.Exists(logPath))
        {
            LastError = "Game.log not found at " + logPath;
            StatusText = LastError;
            return matches;
        }

        try
        {
            using var fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            long len = fs.Length;

            // First poll or rotated log: scan the entire current session to recover accepted & shared
            // contract titles, while only reporting completions written from now on.
            if (!string.Equals(lastFile, logPath, StringComparison.OrdinalIgnoreCase) || lastOffset < 0 || len < lastOffset)
            {
                lastFile = logPath;
                pendingPartial = "";
                acceptedTitles.Clear();
                sharedTitles.Clear();
                completedMissionIds.Clear();
                confirmedCompletedIds.Clear();
                fs.Seek(0, SeekOrigin.Begin);
                using (var sr0 = new StreamReader(fs, Encoding.UTF8, true, 16384, leaveOpen: true))
                {
                    string oldLine;
                    while ((oldLine = sr0.ReadLine()) != null)
                        RememberTitle(oldLine);
                }
                lastOffset = fs.Position;
                LastError = "";
                StatusText = "Watching " + logPath;
                return matches;
            }

            if (len == lastOffset)
            {
                LastError = "";
                StatusText = "Watching " + logPath;
                return matches;
            }

            fs.Seek(lastOffset, SeekOrigin.Begin);
            using var sr = new StreamReader(fs, Encoding.UTF8, true, 4096, leaveOpen: true);
            string chunk = sr.ReadToEnd();
            lastOffset = fs.Position;

            var lines = SplitCompleteLines(chunk, ref pendingPartial, false);
            foreach (string line in lines)
            {
                LastLineRead = line.Trim();
                foreach (var match in ParseLine(line, db))
                {
                    string dedupKey = match.Contract.Id + "|" + match.RawLine.Trim();
                    if (recentDedup.Add(dedupKey))
                    {
                        matches.Add(match);
                        CompletionsDetected++;
                        if (recentDedup.Count > 400)
                            recentDedup.Clear();
                    }
                }
            }
            LastError = "";
            StatusText = "Watching " + logPath;
        }
        catch (Exception ex)
        {
            LastError = ex.GetType().Name + ": " + ex.Message;
            StatusText = "Game.log read error: " + LastError;
        }

        return matches;
    }

    private static List<string> SplitCompleteLines(string chunk, ref string pending, bool dropFirstPartial)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(chunk)) return result;
        string all = pending + chunk;
        pending = "";
        int start = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == '\n')
            {
                string line = all.Substring(start, i - start).TrimEnd('\r');
                start = i + 1;
                if (dropFirstPartial) { dropFirstPartial = false; continue; }
                if (line.Length > 0) result.Add(line);
            }
        }
        if (start < all.Length)
            pending = all.Substring(start);
        return result;
    }

    private void RememberTitle(string line)
    {
        if (string.IsNullOrEmpty(line) || line.IndexOf("Added notification", StringComparison.OrdinalIgnoreCase) < 0)
            return;
        var m = NotificationRx.Match(line);
        if (!m.Success) return;
        string text = m.Groups["text"].Value.Trim();
        string id = MissionIdOf(m.Groups["rest"].Value);
        if (id.Length == 0) return;
        if (text.StartsWith("Contract Accepted:", StringComparison.OrdinalIgnoreCase))
            acceptedTitles[id] = CleanTitle(text.Substring("Contract Accepted:".Length));
        else if (text.StartsWith("Contract Shared:", StringComparison.OrdinalIgnoreCase))
            sharedTitles[id] = CleanTitle(text.Substring("Contract Shared:".Length));
    }

    private static string MissionIdOf(string s)
    {
        var m = MissionIdRx.Match(s ?? "");
        return m.Success ? m.Groups["id"].Value : "";
    }

    private static string CleanTitle(string t)
    {
        t = (t ?? "").Replace('\u00A0', ' ').Trim();
        while (t.EndsWith(":", StringComparison.Ordinal)) t = t.Substring(0, t.Length - 1).TrimEnd();
        return t;
    }

    /// <summary>Normalizes a logged or stored contract title: strips EM reward tags, NBSPs, extra spaces, and trailing colons.</summary>
    public static string NormalizeTitle(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string t = EmTagBlockRx.Replace(raw, " ");
        t = StrayEmTagRx.Replace(t, " ");
        t = MultiSpaceRx.Replace(t, " ").Trim();
        while (t.EndsWith(":", StringComparison.Ordinal)) t = t.Substring(0, t.Length - 1).TrimEnd();
        return t;
    }

    public static List<RepLogMatch> ParseCompletionLines(string logChunk, RepContractsDb db)
    {
        var result = new List<RepLogMatch>();
        if (string.IsNullOrEmpty(logChunk) || db == null || db.Contracts == null)
            return result;
        string[] lines = logChunk.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var parser = new RepLogWatcher();
        foreach (string line in lines)
            result.AddRange(parser.ParseLine(line, db));
        return result;
    }

    private List<RepLogMatch> ParseLine(string line, RepContractsDb db)
    {
        var result = new List<RepLogMatch>();
        if (string.IsNullOrWhiteSpace(line)) return result;

        // 1. Primary signal: <EndMission> ... MissionId[id] ... CompletionType[Complete]
        var end = EndMissionRx.Match(line);
        if (end.Success)
        {
            string type = end.Groups["type"].Value;
            if (!type.StartsWith("Complete", StringComparison.OrdinalIgnoreCase)) return result;
            string id = end.Groups["id"].Value;
            confirmedCompletedIds.Add(id);
            if (completedMissionIds.Contains(id)) return result;

            RepContract c = null;
            if (acceptedTitles.TryGetValue(id, out string accTitle))
                c = MatchContractByTitle(accTitle, db);
            if (c == null && sharedTitles.TryGetValue(id, out string sharedTitle))
                c = MatchContractByTitle(sharedTitle, db);
            if (c != null)
            {
                completedMissionIds.Add(id);
                result.Add(new RepLogMatch { Contract = c, RawLine = line, DetectedUtc = DateTime.UtcNow });
            }
            return result;
        }

        // 2. Secondary confirmation: <MissionEnded> ... mission_id <id> - mission_state MISSION_STATE_COMPLETED
        var ended = MissionEndedRx.Match(line);
        if (ended.Success)
        {
            string state = ended.Groups["state"].Value;
            if (string.Equals(state, "MISSION_STATE_COMPLETED", StringComparison.OrdinalIgnoreCase))
                confirmedCompletedIds.Add(ended.Groups["id"].Value);
            return result;
        }

        // 3. Notifications (Accepted, Shared, 4.x Contract Complete, 5.0 confirmed bare-title)
        var note = NotificationRx.Match(line);
        if (note.Success)
        {
            string text = note.Groups["text"].Value.Trim();
            string missionId = MissionIdOf(note.Groups["rest"].Value);
            if (text.StartsWith("Contract Accepted:", StringComparison.OrdinalIgnoreCase))
            {
                if (missionId.Length > 0)
                    acceptedTitles[missionId] = CleanTitle(text.Substring("Contract Accepted:".Length));
                return result;
            }
            if (text.StartsWith("Contract Shared:", StringComparison.OrdinalIgnoreCase))
            {
                if (missionId.Length > 0)
                    sharedTitles[missionId] = CleanTitle(text.Substring("Contract Shared:".Length));
                return result;
            }
            if (text.StartsWith("Contract Complete:", StringComparison.OrdinalIgnoreCase))
            {
                if (missionId.Length > 0 && completedMissionIds.Contains(missionId)) return result;
                string title = CleanTitle(text.Substring("Contract Complete:".Length));
                var c = MatchContractByTitle(title, db);
                if (c == null && missionId.Length > 0 && acceptedTitles.TryGetValue(missionId, out string acc))
                    c = MatchContractByTitle(acc, db);
                if (c == null && missionId.Length > 0 && sharedTitles.TryGetValue(missionId, out string sh))
                    c = MatchContractByTitle(sh, db);
                if (c != null)
                {
                    if (missionId.Length > 0) completedMissionIds.Add(missionId);
                    result.Add(new RepLogMatch { Contract = c, RawLine = line, DetectedUtc = DateTime.UtcNow });
                }
                return result;
            }

            // 5.0 bare-title completion notification: only counts if EndMission or MissionEnded
            // confirmed completion for this exact MissionId and it hasn't been matched yet.
            if (missionId.Length > 0 && confirmedCompletedIds.Contains(missionId) && !completedMissionIds.Contains(missionId))
            {
                bool hasKnownPrefix = false;
                foreach (string pfx in NonCompletionPrefixes)
                {
                    if (text.StartsWith(pfx, StringComparison.OrdinalIgnoreCase))
                    {
                        hasKnownPrefix = true;
                        break;
                    }
                }
                if (!hasKnownPrefix)
                {
                    string title = CleanTitle(text);
                    var c = MatchContractByTitle(title, db);
                    if (c != null)
                    {
                        completedMissionIds.Add(missionId);
                        result.Add(new RepLogMatch { Contract = c, RawLine = line, DetectedUtc = DateTime.UtcNow });
                    }
                }
            }
            return result;
        }

        // 4. Legacy explicit markers (older test format)
        if (LooksLikeLegacyCompletion(line))
        {
            var matched = MatchContractInLine(line, db);
            if (matched != null)
                result.Add(new RepLogMatch { Contract = matched, RawLine = line, DetectedUtc = DateTime.UtcNow });
        }
        return result;
    }

    private static bool LooksLikeLegacyCompletion(string line)
    {
        if (line.IndexOf("Contract Accepted", StringComparison.OrdinalIgnoreCase) >= 0 ||
            line.IndexOf("Contract Failed", StringComparison.OrdinalIgnoreCase) >= 0 ||
            line.IndexOf("Objective Complete", StringComparison.OrdinalIgnoreCase) >= 0)
            return false;
        return line.IndexOf("MissionCompleted", StringComparison.OrdinalIgnoreCase) >= 0 ||
            line.IndexOf("Contract Completed", StringComparison.OrdinalIgnoreCase) >= 0 ||
            line.IndexOf("Mission Complete", StringComparison.OrdinalIgnoreCase) >= 0 ||
            (line.IndexOf("EndMission", StringComparison.OrdinalIgnoreCase) >= 0 &&
             line.IndexOf("Success", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    public static RepContract MatchContractByTitle(string title, RepContractsDb db)
    {
        if (string.IsNullOrWhiteSpace(title) || db == null || db.Contracts == null) return null;
        string norm = NormalizeTitle(title);
        if (norm.Length == 0) return null;

        var idx = GetIndex(db);

        // 1. Exact normalized contract name
        if (idx.ExactByName.TryGetValue(norm, out var exact))
            return exact;

        // 2. Exact normalized log pattern
        if (idx.ExactByPattern.TryGetValue(norm, out var exactPat))
            return exactPat;

        // 3. Certification / regional-suffix alias
        if (idx.CertAliases.TryGetValue(norm, out var cert))
            return cert;
        string normNoRegional = RegionalSuffixRx.Replace(norm, "").Trim();
        if (normNoRegional.Length > 0 && idx.CertAliases.TryGetValue(normNoRegional, out var cert2))
            return cert2;

        // 4. Anchored placeholder template match (full normalized title first, then without trailing parenthetical qualifier)
        var tplMatch = MatchTemplate(idx, norm);
        if (tplMatch != null) return tplMatch;

        string withoutParen = TrailingParenRx.Replace(norm, "").Trim();
        if (withoutParen.Length > 0 && !string.Equals(withoutParen, norm, StringComparison.Ordinal))
        {
            if (idx.ExactByName.TryGetValue(withoutParen, out var exactNoParen))
                return exactNoParen;
            tplMatch = MatchTemplate(idx, withoutParen);
            if (tplMatch != null) return tplMatch;
        }

        return null;
    }

    private static RepContract MatchTemplate(MatchIndex idx, string norm)
    {
        foreach (var tpl in idx.Templates)
        {
            if (tpl.Pattern.IsMatch(norm))
                return tpl.Contract;
        }
        return null;
    }

    private static RepContract MatchContractInLine(string line, RepContractsDb db)
    {
        RepContract best = null;
        int bestLen = 0;
        foreach (var c in db.Contracts)
        {
            if (c == null) continue;
            if (c.LogPatterns != null)
            {
                foreach (var pat in c.LogPatterns)
                {
                    if (string.IsNullOrWhiteSpace(pat)) continue;
                    string p = pat.Trim();
                    if (p.Length > bestLen && ContainsToken(line, p))
                    {
                        best = c;
                        bestLen = p.Length;
                    }
                }
            }
            if (!string.IsNullOrWhiteSpace(c.Name))
            {
                string n = c.Name.Trim();
                if (n.Length > bestLen && ContainsToken(line, n))
                {
                    best = c;
                    bestLen = n.Length;
                }
            }
        }
        return best;
    }

    private static bool ContainsToken(string line, string pattern)
    {
        int start = 0;
        while (start <= line.Length - pattern.Length)
        {
            int idx = line.IndexOf(pattern, start, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return false;
            bool leftOk = idx == 0 || !IsWordChar(line[idx - 1]) || !IsWordChar(pattern[0]);
            int end = idx + pattern.Length;
            bool rightOk = end >= line.Length || !IsWordChar(line[end]) || !IsWordChar(pattern[pattern.Length - 1]);
            if (leftOk && rightOk) return true;
            start = idx + 1;
        }
        return false;
    }

    private static bool IsWordChar(char ch)
    {
        return char.IsLetterOrDigit(ch);
    }
}
