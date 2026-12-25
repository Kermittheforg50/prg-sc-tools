# timer-logic.ps1 - pure logic for the refinery timer (no Windows APIs, no clock reads).
# Dot-sourced by sc-refinery-timer.ps1 and by tests\test-logic.ps1. Works in Windows PowerShell 5.1 and PowerShell 7.
# Keep this file ASCII only (Windows PowerShell reads BOM-less scripts as ANSI).
#
# OCR "lines" are objects with Text, X, Y, Width, Height (pixels, any consistent coordinate system).
# Jobs are objects with: id, station, short, key, finishUnix (UTC seconds since 1970), addedUnix, notified.

$script:Dot = [string][char]0x00B7   # middle dot used in panel lines

function Import-JsonFile {
    param([Parameter(Mandatory = $true)][string]$Path)
    $raw = [System.IO.File]::ReadAllText($Path)
    return ($raw | ConvertFrom-Json)
}

# ------------------------------------------------------------------ config: shipped defaults + your settings
# The shipped defaults file is read-only. Your own settings file only needs the keys you changed; anything
# missing falls back to the defaults, so settings added in a later version just work.
function Test-IsJsonObject {
    param($Value)
    return ($Value -ne $null -and $Value.GetType().FullName -eq 'System.Management.Automation.PSCustomObject')
}

function Merge-ConfigObject {
    # New object: every key of $Defaults, overridden by $User. Nested objects merge key by key; anything else
    # (numbers, text, lists) is replaced as a whole. Keys only in $User are kept.
    param($Defaults, $User)
    if ($User -eq $null) { return $Defaults }
    if ($Defaults -eq $null) { return $User }
    if (-not (Test-IsJsonObject $Defaults) -or -not (Test-IsJsonObject $User)) { return $User }
    $out = New-Object PSObject
    foreach ($p in $Defaults.PSObject.Properties) {
        $u = $User.PSObject.Properties[$p.Name]
        if ($u -eq $null) { $v = $p.Value } else { $v = Merge-ConfigObject $p.Value $u.Value }
        $out | Add-Member -NotePropertyName $p.Name -NotePropertyValue $v
    }
    foreach ($p in $User.PSObject.Properties) {
        if ($Defaults.PSObject.Properties[$p.Name] -eq $null) { $out | Add-Member -NotePropertyName $p.Name -NotePropertyValue $p.Value }
    }
    return $out
}

function Import-MergedConfig {
    # Defaults file (if any) with the user file (if any, and if it is a different file) merged on top.
    # A user file that cannot be read is skipped (defaults are used) and $script:ConfigWarning says why.
    param([string]$DefaultsPath, [string]$UserPath)
    $script:ConfigWarning = ''
    $d = $null
    if ($DefaultsPath -and (Test-Path -LiteralPath $DefaultsPath)) { $d = Import-JsonFile $DefaultsPath }
    $u = $null
    $same = $false
    if ($UserPath -and $DefaultsPath) { $same = ([System.IO.Path]::GetFullPath($UserPath) -eq [System.IO.Path]::GetFullPath($DefaultsPath)) }
    if ($UserPath -and -not $same -and (Test-Path -LiteralPath $UserPath)) {
        try { $u = Import-JsonFile $UserPath }
        catch { $script:ConfigWarning = "Could not read your settings file $UserPath ($($_.Exception.Message)). Using the defaults." }
    }
    $m = Merge-ConfigObject $d $u
    if ($m -eq $null) { $m = New-Object PSObject }
    return $m
}

# ------------------------------------------------------------------ small helpers
# Edit distance + fuzzy substring search in a tiny bit of C# (PowerShell loops are too slow for a full screen of OCR text).
if (-not ('ScRefineryLogic.TextMatch' -as [type])) {
    Add-Type -TypeDefinition @'
namespace ScRefineryLogic
{
    public static class TextMatch
    {
        public static int Distance(string a, string b)
        {
            if (a == null) a = "";
            if (b == null) b = "";
            int n = a.Length, m = b.Length;
            if (n == 0) return m;
            if (m == 0) return n;
            int[] prev = new int[m + 1];
            int[] cur = new int[m + 1];
            for (int j = 0; j <= m; j++) prev[j] = j;
            for (int i = 1; i <= n; i++)
            {
                cur[0] = i;
                for (int j = 1; j <= m; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    int best = prev[j] + 1;
                    if (cur[j - 1] + 1 < best) best = cur[j - 1] + 1;
                    if (prev[j - 1] + cost < best) best = prev[j - 1] + cost;
                    cur[j] = best;
                }
                int[] tmp = prev; prev = cur; cur = tmp;
            }
            return prev[m];
        }

        public static bool FuzzyContains(string hay, string needle, int maxDist)
        {
            if (string.IsNullOrEmpty(hay) || string.IsNullOrEmpty(needle)) return false;
            if (hay.Contains(needle)) return true;
            int n = needle.Length;
            if (hay.Length < n - maxDist) return false;
            int[] lens = new int[] { n, n - 1, n + 1 };
            foreach (int len in lens)
            {
                if (len < 1) continue;
                if (hay.Length < len) { if (Distance(hay, needle) <= maxDist) return true; continue; }
                for (int s = 0; s <= hay.Length - len; s++)
                {
                    if (Distance(hay.Substring(s, len), needle) <= maxDist) return true;
                }
            }
            return false;
        }
    }
}
'@
}

function Get-EditDistance {
    param([string]$A, [string]$B)
    return [ScRefineryLogic.TextMatch]::Distance($A, $B)
}

# Uppercase letters only, with digit look-alikes turned into letters (0->O, 1->I, 5->S, 8->B, |->I).
function Get-LetterKey {
    param([string]$Text)
    if ([string]::IsNullOrEmpty($Text)) { return '' }
    $t = $Text.ToUpperInvariant()
    $t = $t.Replace('0', 'O').Replace('1', 'I').Replace('5', 'S').Replace('8', 'B').Replace('|', 'I').Replace('!', 'I')
    return ($t -replace '[^A-Z]', '')
}

# True if Needle appears in Hay with at most MaxDist edits (Hay and Needle already letter keys).
function Test-FuzzyContains {
    param([string]$Hay, [string]$Needle, [int]$MaxDist = 2)
    return [ScRefineryLogic.TextMatch]::FuzzyContains($Hay, $Needle, $MaxDist)
}

function Test-WordLike {
    param([string]$Word, [string]$Target, [int]$MaxDist = 1)
    $k = Get-LetterKey $Word
    if ($k.Length -eq 0) { return $false }
    if ($k -eq $Target) { return $true }
    if ([Math]::Abs($k.Length - $Target.Length) -gt $MaxDist) { return $false }
    return ((Get-EditDistance $k $Target) -le $MaxDist)
}

function Get-Words { param([string]$Text) return @($Text -split '\s+' | Where-Object { $_ -ne '' }) }

# ------------------------------------------------------------------ durations
# "19h 12m", "19h12m", "l9h I2m", "1d 4h", "45m", "12m 30s", "19H 12M", "12rn" -> seconds, or $null.
function ConvertFrom-DurationText {
    param([string]$Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { return $null }
    $t = $Text.ToLowerInvariant()
    $t = $t.Replace('rn', 'm')
    $t = $t -replace "[\s:.,'``""]", ''
    $t = $t.Trim('/', '\', '-', '_', '~', '*', '(', ')', '[', ']')
    if ($t.Length -eq 0) { return $null }
    $num = '([0-9oilsz|!b]{1,3})'
    $pattern = '^(?:' + $num + 'd)?(?:' + $num + 'h)?(?:' + $num + 'm)?(?:' + $num + 's)?$'
    $mt = [regex]::Match($t, $pattern)
    if (-not $mt.Success) { return $null }
    $vals = @($null, $null, $null, $null)
    $any = $false
    for ($g = 1; $g -le 4; $g++) {
        if ($mt.Groups[$g].Success) {
            $d = $mt.Groups[$g].Value.Replace('o', '0').Replace('i', '1').Replace('l', '1').Replace('|', '1').Replace('!', '1').Replace('s', '5').Replace('z', '2').Replace('b', '8')
            $vals[$g - 1] = [int]$d
            $any = $true
        }
    }
    if (-not $any) { return $null }
    $d = $vals[0]; $h = $vals[1]; $m = $vals[2]; $s = $vals[3]
    $hasBigger = $false
    if ($d -ne $null) { $hasBigger = $true }
    if ($h -ne $null) {
        if ($hasBigger -and $h -gt 23) { return $null }
        if ($h -gt 999) { return $null }
        $hasBigger = $true
    }
    if ($m -ne $null) {
        if ($hasBigger -and $m -gt 59) { return $null }
        $hasBigger = $true
    }
    if ($s -ne $null -and $hasBigger -and $s -gt 59) { return $null }
    $total = 0
    if ($d -ne $null) { $total += $d * 86400 }
    if ($h -ne $null) { $total += $h * 3600 }
    if ($m -ne $null) { $total += $m * 60 }
    if ($s -ne $null) { $total += $s }
    if ($total -gt 60 * 86400) { return $null }
    return [int]$total
}

# Seconds -> "19h 11m" style text for the panel (rounded up to the minute so it never shows 0m while running).
function Format-TimeLeft {
    param([long]$Seconds)
    if ($Seconds -le 0) { return '0m' }
    if ($Seconds -lt 60) { return ('{0}s' -f $Seconds) }
    $min = [long][Math]::Ceiling($Seconds / 60.0)
    if ($min -ge 1440) {
        $d = [long][Math]::Floor($min / 1440); $h = [long][Math]::Floor(($min % 1440) / 60)
        if ($h -eq 0) { return ('{0}d' -f $d) }
        return ('{0}d {1}h' -f $d, $h)
    }
    if ($min -ge 60) {
        $h = [long][Math]::Floor($min / 60); $m = $min % 60
        return ('{0}h {1}m' -f $h, $m)
    }
    return ('{0}m' -f $min)
}

function Get-LineGeom {
    param($Line)
    $x = [double]$Line.X; $y = [double]$Line.Y; $w = [double]$Line.Width; $h = [double]$Line.Height
    return [pscustomobject]@{ X = $x; Y = $y; W = $w; H = $h; R = $x + $w; B = $y + $h; CY = $y + $h / 2.0; Text = [string]$Line.Text }
}

# Which refinery label a line holds: 'quote' (PROCESSING TIME), 'processing' (TIME REMAINING) or $null.
function Get-DurationLabelKind {
    param([string]$Text)
    $k = Get-LetterKey $Text
    if ($k.Length -lt 10) { return $null }
    if ($k -notmatch 'T.ME|REMA|MAIN|CESS|ESSI') { return $null }
    if (Test-FuzzyContains $k 'TIMEREMAINING' 2) { return 'processing' }
    if (Test-FuzzyContains $k 'PROCESSINGTIME' 2) { return 'quote' }
    return $null
}

# If the label and the value were read as one line ("PROCESSING TIME 19h 12m"), return the value's seconds.
function Get-InlineDuration {
    param([string]$Text)
    $words = Get-Words $Text
    for ($k = 1; $k -lt $words.Count; $k++) {
        $prefix = ($words[0..($k - 1)] -join ' ')
        if ((Get-DurationLabelKind $prefix) -eq $null) { continue }
        $rest = ($words[$k..($words.Count - 1)] -join ' ')
        $sec = ConvertFrom-DurationText $rest
        if ($sec -ne $null) { return [pscustomobject]@{ Seconds = $sec; Text = $rest } }
    }
    return $null
}

# Finds the processing duration on the refinery terminal from OCR lines.
# Returns @{ Seconds; Text; Kind; LabelLine } (Seconds is $null if a label was found but no value), or $null.
function Find-DurationInLines {
    param($Lines)
    $geo = @($Lines | Where-Object { $_ -ne $null -and -not [string]::IsNullOrWhiteSpace([string]$_.Text) } | ForEach-Object { Get-LineGeom $_ })
    $labels = @()
    foreach ($g in $geo) {
        $kind = Get-DurationLabelKind $g.Text
        if ($kind -ne $null) { $labels += [pscustomobject]@{ G = $g; Kind = $kind } }
    }
    # TIME REMAINING (a running job) beats PROCESSING TIME if both are on screen
    $labels = @($labels | Sort-Object @{ Expression = { if ($_.Kind -eq 'processing') { 0 } else { 1 } } }, @{ Expression = { $_.G.Y } })
    $firstLabel = $null
    foreach ($lab in $labels) {
        $L = $lab.G
        if ($firstLabel -eq $null) { $firstLabel = $lab }
        # 1) value on the same OCR line
        $inline = Get-InlineDuration $L.Text
        if ($inline -ne $null) { return [pscustomobject]@{ Seconds = $inline.Seconds; Text = $inline.Text; Kind = $lab.Kind; LabelLine = $L } }
        # 2) same row, to the right (sorted nearest first). Longest join of the first 1-3 pieces that parses wins.
        $row = @($geo | Where-Object {
                $_ -ne $L -and $_.X -ge ($L.R - $L.H) -and
                [Math]::Abs($_.CY - $L.CY) -le ([Math]::Max($L.H, $_.H) * 0.75)
            } | Sort-Object X)
        if ($row.Count -gt 0) {
            $maxN = [Math]::Min(3, $row.Count)
            for ($n = $maxN; $n -ge 1; $n--) {
                $txt = (@($row[0..($n - 1)] | ForEach-Object { $_.Text }) -join ' ')
                $sec = ConvertFrom-DurationText $txt
                if ($sec -ne $null) { return [pscustomobject]@{ Seconds = $sec; Text = $txt; Kind = $lab.Kind; LabelLine = $L } }
            }
            foreach ($r in $row) {
                $sec = ConvertFrom-DurationText $r.Text
                if ($sec -ne $null) { return [pscustomobject]@{ Seconds = $sec; Text = $r.Text; Kind = $lab.Kind; LabelLine = $L } }
            }
        }
        # 3) nearest text just below the label (within ~4 label heights, overlapping it horizontally or to its right)
        $below = @($geo | Where-Object {
                $_ -ne $L -and $_.Y -ge ($L.CY) -and $_.Y -le ($L.B + 4 * $L.H) -and
                $_.R -ge $L.X -and $_.X -le ($L.R + 30 * $L.H)
            } | Sort-Object @{ Expression = { $_.Y } }, @{ Expression = { [Math]::Abs($_.X - $L.X) } })
        foreach ($b in $below) {
            $sec = ConvertFrom-DurationText $b.Text
            if ($sec -ne $null) { return [pscustomobject]@{ Seconds = $sec; Text = $b.Text; Kind = $lab.Kind; LabelLine = $L } }
        }
    }
    if ($firstLabel -ne $null) {
        return [pscustomobject]@{ Seconds = $null; Text = ''; Kind = $firstLabel.Kind; LabelLine = $firstLabel.G }
    }
    # 4) no label at all: accept only if exactly one distinct line on screen is a clear two-part duration ("19h 12m")
    $found = @{}
    foreach ($g in $geo) {
        $parts = @([regex]::Matches($g.Text.ToLowerInvariant(), '[dhms]')).Count
        if ($parts -lt 2) { continue }
        $sec = ConvertFrom-DurationText $g.Text
        if ($sec -ne $null -and $sec -gt 0) { $found[[string]$sec] = $g.Text }
    }
    if ($found.Count -eq 1) {
        $k = @($found.Keys)[0]
        return [pscustomobject]@{ Seconds = [int]$k; Text = $found[$k]; Kind = 'unlabeled'; LabelLine = $null }
    }
    return $null
}

# ------------------------------------------------------------------ stations
$script:LPointPrefixes = @('ARC', 'CRU', 'HUR', 'MIC')

# Tidy an OCR'd station header: uppercase, single spaces, no leading slashes, fixed L-point code.
function Get-CleanStationName {
    param([string]$Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { return '' }
    $t = $Text.ToUpperInvariant()
    $t = $t -replace '[\u2013\u2014_~]', '-'
    $t = $t -replace '[^A-Z0-9\-\s''&.]', ' '
    $t = ($t -replace '\s+', ' ').Trim(' ', '-', '.', '/')
    $code = Get-LPointCode $t
    if ($code) {
        $t = [regex]::Replace($t, '(?<![A-Z])(?:ARC|CRU|HUR|MIC|AR[CG]|[CG]RU|HUR|M[I1L|]C)\s*[-.:]?\s*[L1I|]\s*[0-9ILSZ|!](?![0-9])', $code)
    }
    return $t
}

# "MIC-L1" from "MIC-L1 SHALLOW FRONTIER STATION" (tolerates MIC-LI, MIC L1, MIC-Ll, MIC-11, MlC-L1). $null if none.
function Get-LPointCode {
    param([string]$Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { return $null }
    $t = $Text.ToUpperInvariant() -replace '[\u2013\u2014_~]', '-'
    $m = [regex]::Match($t, '(?<![A-Z])(AR[CG]|[CG]RU|HUR|M[I1L|]C)\s*[-.:]?\s*[L1I|]\s*([0-9ILSZ|!])(?![0-9])')
    if (-not $m.Success) { return $null }
    $p = $m.Groups[1].Value
    switch -Regex ($p) {
        '^AR' { $p = 'ARC' }
        'RU$' { $p = 'CRU' }
        '^HU' { $p = 'HUR' }
        '^M' { $p = 'MIC' }
    }
    $n = $m.Groups[2].Value.Replace('I', '1').Replace('L', '1').Replace('|', '1').Replace('!', '1').Replace('S', '5').Replace('Z', '2')
    if ($n -notmatch '^[1-5]$') { return $null }
    return ('{0}-L{1}' -f $p, $n)
}

function ConvertTo-TitleWords {
    param([string]$Text)
    $out = @()
    foreach ($w in (Get-Words $Text)) {
        if ($w -match '[0-9]' -or $w -match '^[A-Z]{1,3}-') { $out += $w; continue }
        $out += ($w.Substring(0, 1).ToUpperInvariant() + $w.Substring(1).ToLowerInvariant())
    }
    return ($out -join ' ')
}

# Full name + short display name + matching key for a station.
function Get-StationInfo {
    param([string]$Name)
    $full = Get-CleanStationName $Name
    if ([string]::IsNullOrWhiteSpace($full)) { $full = 'UNKNOWN STATION' }
    $code = Get-LPointCode $full
    if ($code) {
        return [pscustomobject]@{ Full = $full; Short = $code; Key = $code }
    }
    $words = @(Get-Words $full)
    $noStation = @($words | Where-Object { -not (Test-WordLike $_ 'STATION' 1) })
    if ($noStation.Count -eq 0) { $noStation = $words }
    if ($full.Length -le 18) { $short = ConvertTo-TitleWords $full }
    else {
        $short = ConvertTo-TitleWords (($noStation | Select-Object -First 2) -join ' ')
        if ($short.Length -gt 18) { $short = $short.Substring(0, 18).TrimEnd() }
    }
    $key = (($noStation -join '') -replace '[^A-Z0-9]', '')
    if ($key.Length -eq 0) { $key = ($full -replace '[^A-Z0-9]', '') }
    return [pscustomobject]@{ Full = $full; Short = $short; Key = $key }
}

# Same station? L-point codes must match exactly; other names allow a little OCR noise.
function Test-StationMatch {
    param([string]$KeyA, [string]$KeyB)
    if ([string]::IsNullOrEmpty($KeyA) -or [string]::IsNullOrEmpty($KeyB)) { return $false }
    if ($KeyA -eq $KeyB) { return $true }
    if ($KeyA -match '-L\d$' -or $KeyB -match '-L\d$') { return $false }
    $allow = [Math]::Max(1, [Math]::Floor([Math]::Min($KeyA.Length, $KeyB.Length) / 6))
    return ((Get-EditDistance $KeyA $KeyB) -le $allow)
}

# Text before a "REFINEMENT CENTER" that OCR glued onto the header line.
function Remove-RefinementSuffix {
    param([string]$Text)
    $words = Get-Words $Text
    for ($i = 0; $i -lt $words.Count; $i++) {
        if (Test-WordLike $words[$i] 'REFINEMENT' 2) {
            if ($i -eq 0) { return '' }
            return ($words[0..($i - 1)] -join ' ')
        }
    }
    return $Text
}

# Text of a line plus any pieces of the same header row that OCR split off to its left (small gaps only).
function Join-RowLeft {
    param($Geo, $Start)
    $left = @($Geo | Where-Object {
            $_ -ne $Start -and $_.R -le ($Start.X + $Start.H * 0.5) -and
            [Math]::Abs($_.CY - $Start.CY) -le ([Math]::Max($Start.H, $_.H) * 0.5)
        } | Sort-Object R -Descending)
    $texts = @($Start.Text); $edge = $Start.X
    foreach ($p in $left) {
        if (($edge - $p.R) -gt (2 * [Math]::Max($Start.H, $p.H))) { break }
        $texts = @($p.Text) + $texts; $edge = $p.X
    }
    return ($texts -join ' ')
}

# Finds the station header on the refinery terminal from OCR lines. Returns Get-StationInfo output or $null.
function Find-StationInLines {
    param($Lines)
    $geo = @($Lines | Where-Object { $_ -ne $null -and -not [string]::IsNullOrWhiteSpace([string]$_.Text) } | ForEach-Object { Get-LineGeom $_ })

    # 1) a header line with the word STATION (the biggest one wins; skip the "// REFINERY SYSTEM" line)
    $cands = @()
    foreach ($g in $geo) {
        $words = Get-Words $g.Text
        $hasStation = $false; $hasRefinery = $false
        foreach ($w in $words) {
            if (Test-WordLike $w 'STATION' 1) { $hasStation = $true }
            if ((Test-WordLike $w 'REFINERY' 1) -or (Test-WordLike $w 'SYSTEM' 1)) { $hasRefinery = $true }
        }
        if ($hasStation -and -not $hasRefinery) { $cands += $g }
    }
    if ($cands.Count -gt 0) {
        $best = @($cands | Sort-Object @{ Expression = { $_.H }; Descending = $true }, @{ Expression = { $_.Y } })[0]
        $name = Remove-RefinementSuffix (Join-RowLeft $geo $best)
        if ((Get-LetterKey $name).Length -ge 4) { return (Get-StationInfo $name) }
    }

    # 2) the text left of "REFINEMENT CENTER" on the same row
    foreach ($g in $geo) {
        $rk = Get-LetterKey $g.Text
        if ($rk -notmatch 'REF|FIN|MENT|CENT|NTER') { continue }
        if (-not (Test-FuzzyContains $rk 'REFINEMENTCENTER' 2)) { continue }
        $prefix = Remove-RefinementSuffix $g.Text
        if ((Get-LetterKey $prefix).Length -ge 4) { return (Get-StationInfo $prefix) }
        $left = @($geo | Where-Object {
                $_ -ne $g -and $_.R -le ($g.X + $g.H) -and
                [Math]::Abs($_.CY - $g.CY) -le ([Math]::Max($g.H, $_.H) * 0.75)
            } | Sort-Object R -Descending)
        $pieces = @(); $edge = $g.X
        foreach ($p in $left) {
            $gap = $edge - $p.R
            if ($gap -gt (4 * [Math]::Max($g.H, $p.H))) { break }
            $pieces = @($p) + $pieces; $edge = $p.X
        }
        if ($pieces.Count -gt 0) {
            $name = (@($pieces | ForEach-Object { $_.Text }) -join ' ')
            if ((Get-LetterKey $name).Length -ge 4) { return (Get-StationInfo $name) }
        }
    }

    # 3) the line right under "// REFINERY SYSTEM"
    foreach ($g in $geo) {
        $k = Get-LetterKey $g.Text
        if ($k -notmatch 'REF|FIN|SYST|STEM') { continue }
        if (-not (Test-FuzzyContains $k 'REFINERYSYSTEM' 2)) { continue }
        $under = @($geo | Where-Object {
                $_ -ne $g -and $_.Y -ge ($g.CY) -and $_.Y -le ($g.B + 3 * [Math]::Max($g.H, 10)) -and
                [Math]::Abs($_.X - $g.X) -le (3 * [Math]::Max($g.H, 10))
            } | Sort-Object Y)
        foreach ($u in $under) {
            $name = Remove-RefinementSuffix $u.Text
            if ((Get-LetterKey $name).Length -ge 4) { return (Get-StationInfo $name) }
        }
    }
    return $null
}

# ------------------------------------------------------------------ jobs
function New-Job {
    param([string]$Station, [long]$FinishUnix, [long]$NowUnix, [string]$Id)
    $info = Get-StationInfo $Station
    if (-not $Id) { $Id = [guid]::NewGuid().ToString('N') }
    return [pscustomobject]@{
        id = $Id; station = $info.Full; short = $info.Short; key = $info.Key
        finishUnix = [long]$FinishUnix; addedUnix = [long]$NowUnix; notified = $false; name = ''
    }
}

function Test-JobReady {
    param($Job, [long]$NowUnix)
    return ([long]$Job.finishUnix -le $NowUnix)
}

# Adds a job, or updates an existing one at the same station whose finish time is within WindowSeconds
# (so pressing the hotkey on the quote screen and again on the processing screen doesn't double up).
# Returns @{ Jobs; Action = 'added'|'updated'; Job }.
function Add-OrUpdateJob {
    param($Jobs, [string]$Station, [long]$FinishUnix, [long]$NowUnix, [int]$WindowSeconds = 120)
    $list = @($Jobs | Where-Object { $_ -ne $null })
    $info = Get-StationInfo $Station
    $match = $null; $bestDiff = [long]::MaxValue
    foreach ($j in $list) {
        if (-not (Test-StationMatch $j.key $info.Key)) { continue }
        $diff = [Math]::Abs([long]$j.finishUnix - $FinishUnix)
        if ($diff -le $WindowSeconds -and $diff -lt $bestDiff) { $match = $j; $bestDiff = $diff }
    }
    if ($match -ne $null) {
        $match.finishUnix = [long]$FinishUnix
        if ($FinishUnix -gt $NowUnix) { $match.notified = $false }
        if ($info.Full.Length -gt $match.station.Length -and $info.Full -ne 'UNKNOWN STATION') {
            $match.station = $info.Full; $match.short = $info.Short; $match.key = $info.Key
        }
        return [pscustomobject]@{ Jobs = $list; Action = 'updated'; Job = $match }
    }
    $job = New-Job -Station $Station -FinishUnix $FinishUnix -NowUnix $NowUnix
    return [pscustomobject]@{ Jobs = @($list + $job); Action = 'added'; Job = $job }
}

# Clears only FINISHED jobs at one station. Returns @{ Jobs (kept); Removed }.
function Clear-CompletedAtStation {
    param($Jobs, [string]$StationKey, [long]$NowUnix)
    $keep = @(); $removed = @()
    foreach ($j in @($Jobs | Where-Object { $_ -ne $null })) {
        if ((Test-JobReady $j $NowUnix) -and (Test-StationMatch $j.key $StationKey)) { $removed += $j } else { $keep += $j }
    }
    return [pscustomobject]@{ Jobs = $keep; Removed = $removed }
}

# Clears finished jobs at every station. Returns @{ Jobs (kept); Removed }.
function Clear-AllCompleted {
    param($Jobs, [long]$NowUnix)
    $keep = @(); $removed = @()
    foreach ($j in @($Jobs | Where-Object { $_ -ne $null })) {
        if (Test-JobReady $j $NowUnix) { $removed += $j } else { $keep += $j }
    }
    return [pscustomobject]@{ Jobs = $keep; Removed = $removed }
}

# Puts back the jobs from the last clear (skipping any id that is already there). Returns the new job list.
function Restore-Jobs {
    param($Jobs, $Removed)
    $list = @($Jobs | Where-Object { $_ -ne $null })
    $ids = @{}
    foreach ($j in $list) { $ids[[string]$j.id] = $true }
    foreach ($r in @($Removed | Where-Object { $_ -ne $null })) {
        if (-not $ids.ContainsKey([string]$r.id)) { $list += $r; $ids[[string]$r.id] = $true }
    }
    return $list
}

function Get-SortedJobs {
    param($Jobs)
    return @($Jobs | Where-Object { $_ -ne $null } | Sort-Object @{ Expression = { [long]$_.finishUnix } }, @{ Expression = { [string]$_.short } })
}

# Finished jobs whose chime hasn't played yet.
function Get-NewlyReadyJobs {
    param($Jobs, [long]$NowUnix)
    return @($Jobs | Where-Object { $_ -ne $null -and (Test-JobReady $_ $NowUnix) -and -not $_.notified })
}

# Panel text: soonest first, at most MaxLines job lines, then "+N more". Kind = ready | running | more.
function Get-PanelLines {
    param($Jobs, [long]$NowUnix, [int]$MaxLines = 4, [string]$MoreHint = 'Ctrl+Shift+E')
    $sorted = Get-SortedJobs $Jobs
    $out = @()
    $i = 0
    foreach ($j in $sorted) {
        if ($i -ge $MaxLines) { break }
        $left = [long]$j.finishUnix - $NowUnix
        $lbl = Get-JobLabel $j
        if ($left -le 0) { $out += [pscustomobject]@{ Kind = 'ready'; Text = ('{0} {1} ready' -f $lbl, $script:Dot); Id = $j.id } }
        else { $out += [pscustomobject]@{ Kind = 'running'; Text = ('{0} {1} {2} left' -f $lbl, $script:Dot, (Format-TimeLeft $left)); Id = $j.id } }
        $i++
    }
    if ($sorted.Count -gt $MaxLines) { $out += [pscustomobject]@{ Kind = 'more'; Text = ('+{0} more ({1})' -f ($sorted.Count - $MaxLines), $MoreHint); Id = '' } }
    return $out
}

# ------------------------------------------------------------------ hotkeys
# "Ctrl+Shift+R" -> @{ Modifiers (MOD_ALT=1, MOD_CONTROL=2, MOD_SHIFT=4, MOD_WIN=8); Vk; Text }. Throws on bad input.
function ConvertTo-HotkeySpec {
    param([string]$Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { throw "empty hotkey" }
    $parts = @($Text -split '\s*\+\s*' | Where-Object { $_ -ne '' })
    $mods = 0; $vk = $null; $keyName = ''
    foreach ($p in $parts) {
        $u = $p.Trim().ToUpperInvariant()
        switch -Regex ($u) {
            '^(CTRL|CONTROL)$' { $mods = $mods -bor 2; continue }
            '^SHIFT$' { $mods = $mods -bor 4; continue }
            '^ALT$' { $mods = $mods -bor 1; continue }
            '^(WIN|WINDOWS)$' { $mods = $mods -bor 8; continue }
            default {
                if ($vk -ne $null) { throw "hotkey '$Text' has more than one main key" }
                $keyName = $u
                if ($u -match '^[A-Z]$') { $vk = [int][char]$u }
                elseif ($u -match '^[0-9]$') { $vk = 0x30 + [int]$u }
                elseif ($u -match '^F([1-9]|1[0-9]|2[0-4])$') { $vk = 0x6F + [int]$Matches[1] }
                elseif ($u -match '^(NUMPAD|NUM)([0-9])$') { $vk = 0x60 + [int]$Matches[2] }
                else {
                    $named = @{ 'INSERT' = 0x2D; 'INS' = 0x2D; 'DELETE' = 0x2E; 'DEL' = 0x2E; 'HOME' = 0x24; 'END' = 0x23; 'PAGEUP' = 0x21; 'PGUP' = 0x21; 'PAGEDOWN' = 0x22; 'PGDN' = 0x22; 'PAUSE' = 0x13; 'SCROLLLOCK' = 0x91 }
                    if ($named.ContainsKey($u)) { $vk = $named[$u] } else { throw "unknown key '$p' in hotkey '$Text'" }
                }
            }
        }
    }
    if ($vk -eq $null) { throw "hotkey '$Text' has no main key (like R)" }
    $names = @()
    if ($mods -band 2) { $names += 'Ctrl' }
    if ($mods -band 1) { $names += 'Alt' }
    if ($mods -band 4) { $names += 'Shift' }
    if ($mods -band 8) { $names += 'Win' }
    $names += ($keyName.Substring(0, 1) + $keyName.Substring(1).ToLowerInvariant())
    return [pscustomobject]@{ Modifiers = [int]$mods; Vk = [int]$vk; Text = ($names -join '+') }
}

# ------------------------------------------------------------------ jobs file (data only; callers do the I/O)
function ConvertTo-JobsJson {
    param($Jobs, $LastRemoved)
    $toPlain = {
        param($j)
        [ordered]@{
            id = [string]$j.id; station = [string]$j.station; short = [string]$j.short; key = [string]$j.key
            finishUnix = [long]$j.finishUnix; addedUnix = [long]$j.addedUnix; notified = [bool]$j.notified
            name = [string]$j.name
            finishUtc = ([DateTimeOffset]::FromUnixTimeSeconds([long]$j.finishUnix).UtcDateTime.ToString('yyyy-MM-dd HH:mm:ss') + ' UTC')
        }
    }
    $o = [ordered]@{
        version = 1
        note = 'Saved by sc-refinery-timer. finishUnix = finish time in UTC seconds since 1970.'
        jobs = @(@($Jobs | Where-Object { $_ -ne $null }) | ForEach-Object { & $toPlain $_ })
        lastRemoved = @(@($LastRemoved | Where-Object { $_ -ne $null }) | ForEach-Object { & $toPlain $_ })
    }
    return ($o | ConvertTo-Json -Depth 6)
}

function ConvertFrom-JobsJson {
    param([string]$Json)
    $res = [pscustomobject]@{ Jobs = @(); LastRemoved = @() }
    if ([string]::IsNullOrWhiteSpace($Json)) { return $res }
    $o = $Json | ConvertFrom-Json
    $fix = {
        param($j)
        $info = Get-StationInfo ([string]$j.station)
        $short = [string]$j.short; if (-not $short) { $short = $info.Short }
        $key = [string]$j.key; if (-not $key) { $key = $info.Key }
        $id = [string]$j.id; if (-not $id) { $id = [guid]::NewGuid().ToString('N') }
        [pscustomobject]@{
            id = $id; station = $info.Full; short = $short; key = $key
            finishUnix = [long]$j.finishUnix; addedUnix = [long]$j.addedUnix; notified = [bool]$j.notified
            name = [string]$j.name
        }
    }
    $res.Jobs = @(@($o.jobs) | Where-Object { $_ -ne $null -and $_.finishUnix -ne $null } | ForEach-Object { & $fix $_ })
    $res.LastRemoved = @(@($o.lastRemoved) | Where-Object { $_ -ne $null -and $_.finishUnix -ne $null } | ForEach-Object { & $fix $_ })
    return $res
}


# ------------------------------------------------------------------ v1.2.5: job names + job history
function Get-JobLabel {
    # The panel label: "name (station)" when the job has a name, else the short station name.
    param($Job)
    $nm = ''
    if ($Job.PSObject.Properties['name'] -ne $null) { $nm = ([string]$Job.name).Trim() }
    if ($nm) { return ('{0} ({1})' -f $nm, $Job.short) }
    return [string]$Job.short
}

function Update-JobHistory {
    # Keeps the permanent history in step with the current jobs. New jobs get an entry; changed jobs update theirs
    # (name, station, finish, set duration); a job that reached its finish time gets completedUnix; a job that is no
    # longer in the list gets removedUnix and how = 'collected' (it was finished) or 'removed early'.
    # Entries: id, name, station, materials, startUnix, durationSec, finishUnix, completedUnix, removedUnix, how.
    param($History, $Jobs, [long]$NowUnix)
    $list = New-Object System.Collections.ArrayList
    $byId = @{}
    foreach ($h in @($History | Where-Object { $_ -ne $null })) { [void]$list.Add($h); $byId[[string]$h.id] = $h }
    $cur = @{}
    foreach ($j in @($Jobs | Where-Object { $_ -ne $null })) {
        $id = [string]$j.id
        $cur[$id] = $true
        $nm = ''; if ($j.PSObject.Properties['name'] -ne $null) { $nm = [string]$j.name }
        if ($byId.ContainsKey($id)) {
            $h = $byId[$id]
            $h.name = $nm; $h.station = [string]$j.station; $h.finishUnix = [long]$j.finishUnix
            $h.durationSec = [long]([long]$j.finishUnix - [long]$h.startUnix); if ($h.durationSec -lt 0) { $h.durationSec = 0 }
        }
        else {
            $st = [long]$j.addedUnix; if ($st -le 0) { $st = $NowUnix }
            $d = [long]$j.finishUnix - $st; if ($d -lt 0) { $d = 0 }
            $h = [pscustomobject]@{ id = $id; name = $nm; station = [string]$j.station; materials = @(); startUnix = $st; durationSec = $d; finishUnix = [long]$j.finishUnix; completedUnix = 0L; removedUnix = 0L; how = 'running' }
            [void]$list.Add($h); $byId[$id] = $h
        }
        if ([long]$h.finishUnix -le $NowUnix -and [long]$h.completedUnix -le 0) { $h.completedUnix = [long]$h.finishUnix; $h.how = 'ready' }
        elseif ([long]$h.finishUnix -gt $NowUnix) { $h.completedUnix = 0L; $h.how = 'running' }
    }
    foreach ($h in $list) {
        if ([long]$h.removedUnix -gt 0 -or $cur.ContainsKey([string]$h.id)) { continue }
        $h.removedUnix = $NowUnix
        if ([long]$h.finishUnix -le $NowUnix) { $h.how = 'collected'; if ([long]$h.completedUnix -le 0) { $h.completedUnix = [long]$h.finishUnix } }
        else { $h.how = 'removed early' }
    }
    return $list.ToArray()
}

function ConvertTo-HistoryJson {
    param($History)
    $o = [ordered]@{
        version = 1
        note = 'Every refinery job, kept by sc-refinery-timer (v1.2.5). Times are UTC seconds since 1970. SC Tools shows this under Refinery Timer, Job history.'
        entries = @(@($History | Where-Object { $_ -ne $null }) | ForEach-Object {
            [ordered]@{ id = [string]$_.id; name = [string]$_.name; station = [string]$_.station; materials = @($_.materials | Where-Object { $_ }); startUnix = [long]$_.startUnix; durationSec = [long]$_.durationSec; finishUnix = [long]$_.finishUnix; completedUnix = [long]$_.completedUnix; removedUnix = [long]$_.removedUnix; how = [string]$_.how }
        })
    }
    return ($o | ConvertTo-Json -Depth 6)
}

function ConvertFrom-HistoryJson {
    param([string]$Json)
    if ([string]::IsNullOrWhiteSpace($Json)) { return @() }
    $o = $Json | ConvertFrom-Json
    return @(@($o.entries) | Where-Object { $_ -ne $null -and $_.id } | ForEach-Object {
        [pscustomobject]@{ id = [string]$_.id; name = [string]$_.name; station = [string]$_.station; materials = @(@($_.materials) | Where-Object { $_ } | ForEach-Object { [string]$_ }); startUnix = [long]$_.startUnix; durationSec = [long]$_.durationSec; finishUnix = [long]$_.finishUnix; completedUnix = [long]$_.completedUnix; removedUnix = [long]$_.removedUnix; how = [string]$_.how }
    })
}
