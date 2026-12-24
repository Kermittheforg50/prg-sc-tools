# mining-alerts.ps1 - v1.3.0: the scan label (Smart Citizen-style stacked boxes under the readout), tagged scannables
# and their alerts. Dot-sourced by sc-mining-overlay.ps1 (the overlay) and by sc-tools-logic.ps1 (the drawer's Minerals
# page and the Settings tab), so both read tags and alert settings the same way. No window code here (tested offline).
# Our own code and our own signature table (signatures.json); nothing is copied from Smart Citizen.

$script:MiningTagsFileName = 'mining-tags.json'
$script:MiningAlertDefaults = [ordered]@{ glow = $true; flash = $true; color = $true; textColor = '#7CFC9A'; bigger = $false; biggerScale = 1.4; sound = $true; soundFile = 'sounds\chime.wav'; volume = 0.7; cooldownSeconds = 5 }
$script:MiningAlertColors = @(
    [pscustomobject]@{ Value = '#7CFC9A'; Label = 'Green' }
    [pscustomobject]@{ Value = '#FFD166'; Label = 'Gold' }
    [pscustomobject]@{ Value = '#4DD8FF'; Label = 'Cyan' }
    [pscustomobject]@{ Value = '#FF9F43'; Label = 'Orange' }
    [pscustomobject]@{ Value = '#FF6EC7'; Label = 'Pink' }
    [pscustomobject]@{ Value = '#FF4D4D'; Label = 'Red' }
    [pscustomobject]@{ Value = '#FFFFFF'; Label = 'White' }
)
$script:MiningLabelSizes = [ordered]@{ small = 0.85; medium = 1.0; large = 1.4; xl = 1.9 }
# Text height of a "medium" label at 1080 lines of screen (scaled with the screen height, then by Text size / font scale).
$script:MiningLabelBasePx = 15.0
# The game's scan readout has its map-pin icon left of the digits, about 2.2 digit heights wide: the label is centred
# under the pin and the number together.
$script:MiningPinWidth = 2.2
# The label follows the readout only when it moved more than this many digit heights (it bobs with head movement).
$script:MiningDeadZone = 0.6

function Get-MiningCfgValue {
    # A value by dotted key ('alerts.glow') from a PSCustomObject or hashtable; $null when missing.
    param($Obj, [string]$Key)
    $cur = $Obj
    foreach ($p in $Key.Split('.')) {
        if ($cur -eq $null) { return $null }
        if ($cur -is [System.Collections.IDictionary]) { if ($cur.Contains($p)) { $cur = $cur[$p] } else { return $null } }
        else { $pp = $cur.PSObject.Properties[$p]; if ($pp -eq $null) { return $null }; $cur = $pp.Value }
    }
    return $cur
}

function Get-MiningAlertSettings {
    # What a tagged scannable does when it shows up: { Glow; Flash; Color; TextColor; Bigger; BiggerScale; Sound;
    # SoundFile; Volume; CooldownSeconds }. Every option is on its own. Odd values fall back to the defaults.
    param($Cfg)
    $d = $script:MiningAlertDefaults
    $b = @{}
    foreach ($k in @('glow', 'flash', 'color', 'bigger', 'sound')) {
        $v = Get-MiningCfgValue $Cfg ('alerts.' + $k)
        if ($v -is [bool]) { $b[$k] = $v } else { $b[$k] = [bool]$d[$k] }
    }
    $tc = [string](Get-MiningCfgValue $Cfg 'alerts.textColor'); if ($tc -notmatch '^#[0-9A-Fa-f]{6}$') { $tc = $d.textColor }
    $bs = Get-MiningCfgValue $Cfg 'alerts.biggerScale'; $bsv = [double]$d.biggerScale
    if ($bs -ne $null) { try { $bsv = [double]$bs } catch { $bsv = [double]$d.biggerScale } }
    if ($bsv -lt 1.1) { $bsv = 1.1 }; if ($bsv -gt 2.5) { $bsv = 2.5 }
    $vo = Get-MiningCfgValue $Cfg 'alerts.volume'; $vov = [double]$d.volume
    if ($vo -ne $null) { try { $vov = [double]$vo } catch { $vov = [double]$d.volume } }
    if ($vov -lt 0) { $vov = 0.0 }; if ($vov -gt 1) { $vov = 1.0 }
    $sf = Get-MiningCfgValue $Cfg 'alerts.soundFile'; if ($sf -eq $null) { $sf = $d.soundFile }
    $cd = Get-MiningCfgValue $Cfg 'alerts.cooldownSeconds'; $cdv = [double]$d.cooldownSeconds
    if ($cd -ne $null) { try { $cdv = [double]$cd } catch { $cdv = [double]$d.cooldownSeconds } }
    if ($cdv -lt 0) { $cdv = 0.0 }; if ($cdv -gt 120) { $cdv = 120.0 }
    return [pscustomobject]@{
        Glow = $b['glow']; Flash = $b['flash']; Color = $b['color']; TextColor = $tc.ToUpperInvariant(); Bigger = $b['bigger']; BiggerScale = [math]::Round($bsv, 2)
        Sound = $b['sound']; SoundFile = ([string]$sf).Trim(); Volume = [math]::Round($vov, 2); CooldownSeconds = $cdv
    }
}

function Get-MiningOtherName {
    # Short names for the kinds whose signature only says how many (not which gem or which panel).
    param([string]$Category)
    switch ($Category) {
        'salvage' { return 'Salvage' }
        'roc' { return 'ROC mineable' }
        'fps' { return 'FPS mineable' }
        'wreck' { return 'Derelict wreck' }
    }
    return $Category
}

function Get-MiningScannables {
    # Everything the scan label can name, for the Minerals page: the ship ores one by one, then Salvage, ROC and FPS
    # mineables and wrecks (one each: the signature only gives a count for those). { Key; Name; Group; Note }.
    param($Db)
    $out = @()
    if ($Db -eq $null) { return $out }
    $order = @($Db.categoryOrder)
    if ($order.Count -eq 0) { $order = @($Db.categories.PSObject.Properties | ForEach-Object { $_.Name }) }
    $ship = $Db.categories.ship
    if ($ship -ne $null) {
        foreach ($e in @($ship.entries | Sort-Object { [string]$_.name })) {
            $out += [pscustomobject]@{ Key = [string]$e.name; Name = [string]$e.name; Group = 'ship'; Base = [int]$e.base; Rarity = [string]$e.rarity; Note = ('{0} RS per rock, {1}' -f (Format-MiningCount ([int64]$e.base)), [string]$e.rarity) }
        }
    }
    foreach ($c in $order) {
        if ($c -eq 'ship') { continue }
        $cat = $Db.categories.$c
        if ($cat -eq $null -or @($cat.entries).Count -eq 0) { continue }
        $bases = @($cat.entries | ForEach-Object { [int]$_.base } | Sort-Object -Unique)
        $note = ''
        if ($c -eq 'salvage') { $note = ((Format-MiningCount ([int64]$bases[0])) + ' RS per panel') }
        elseif ($c -eq 'roc') { $note = ('ROC / ground vehicle gems, ' + (Format-MiningCount ([int64]$bases[0])) + ' RS each') }
        elseif ($c -eq 'fps') { $note = ('Hand-mining gems, ' + (Format-MiningCount ([int64]$bases[0])) + ' RS each') }
        elseif ($c -eq 'wreck') { $note = ('{0} wreck signatures (uncertain)' -f @($cat.entries).Count) }
        $out += [pscustomobject]@{ Key = $c; Name = (Get-MiningOtherName $c); Group = 'other'; Base = [int]$bases[0]; Rarity = ''; Note = $note }
    }
    return $out
}

function Get-MiningTagKey {
    # The tag that covers one match: the ore name for ship ores, the kind (salvage, roc, fps, wreck) for the rest.
    param($Match)
    if ($Match -eq $null) { return '' }
    if ([string]$Match.Category -eq 'ship') { return [string]$Match.Name }
    return [string]$Match.Category
}

function Test-MiningTagged {
    param($Tags, [string]$Key)
    if (-not $Key) { return $false }
    foreach ($t in @($Tags)) { if ([string]$t -ieq $Key) { return $true } }
    return $false
}

function Read-MiningTags {
    # my-settings\mining-tags.json: { "tags": [ "Iron", "salvage" ] }. Missing or broken = no tags.
    param([string]$Path)
    if (-not $Path -or -not (Test-Path -LiteralPath $Path -PathType Leaf)) { return @() }
    try {
        $txt = [System.IO.File]::ReadAllText($Path)
        if ($txt.Length -gt 0 -and [int][char]$txt[0] -eq 0xFEFF) { $txt = $txt.Substring(1) }
        if (-not $txt.Trim()) { return @() }
        $o = $txt | ConvertFrom-Json
        $seen = @{}; $out = @()
        foreach ($t in @($o.tags)) {
            $s = ([string]$t).Trim()
            if (-not $s -or $seen.ContainsKey($s.ToLowerInvariant())) { continue }
            $seen[$s.ToLowerInvariant()] = $true; $out += $s
        }
        return $out
    }
    catch { return @() }
}

function ConvertTo-MiningTagsJson {
    param($Tags)
    $list = New-Object System.Collections.ArrayList
    $seen = @{}
    foreach ($t in @($Tags)) {
        $s = ([string]$t).Trim()
        if (-not $s -or $seen.ContainsKey($s.ToLowerInvariant())) { continue }
        $seen[$s.ToLowerInvariant()] = $true; [void]$list.Add($s)
    }
    $o = [ordered]@{ _help = 'Scannables tagged on the drawer''s Minerals page (SC Tools v1.3.0). The mining overlay alerts you when one shows up.'; tags = @($list.ToArray()) }
    $json = ConvertTo-Json -InputObject $o -Depth 4
    # Windows PowerShell 5.1 writes a one-item list as the item: put the brackets back
    if ($list.Count -eq 1) { $json = $json -replace '"tags":\s*("(?:[^"\\]|\\.)*")', '"tags": [ $1 ]' }
    if ($list.Count -eq 0) { $json = $json -replace '"tags":\s*(null|\{\s*\}|"")', '"tags": [ ]' }
    return $json
}

function Format-MiningCount {
    param([int64]$Value)
    return $Value.ToString('N0', [System.Globalization.CultureInfo]::InvariantCulture)
}

function Format-ScanLabelEntries {
    # One box per match, like the game's own style: "3 x Torite", "2 x Salvage", "1 x ROC mineable (surface only)".
    # A round number that fits salvage too lists salvage first and marks the surface-only kinds (ROC and FPS
    # mineables only exist on planets and moons; the overlay cannot tell where you are).
    # { Text; Key (the tag that covers it); Tagged; Kind ('match' | 'more' | 'unknown') }
    param([int64]$Value, $MatchList, [int]$MaxEntries = 4, $Tags = @())
    $m = @($MatchList | Where-Object { $_ -ne $null })
    if ($m.Count -eq 0) { return @([pscustomobject]@{ Text = ('Unknown signature (' + (Format-MiningCount $Value) + ')'); Key = ''; Tagged = $false; Kind = 'unknown' }) }
    $withSalvage = @($m | Where-Object { $_.Category -eq 'salvage' }).Count -gt 0
    if ($withSalvage) {
        $first = @($m | Where-Object { $_.Category -ne 'roc' -and $_.Category -ne 'fps' })
        $last = @($m | Where-Object { $_.Category -eq 'roc' -or $_.Category -eq 'fps' })
        $m = @($first + $last)
    }
    if ($MaxEntries -lt 1) { $MaxEntries = 1 }
    $out = @()
    $n = [math]::Min($m.Count, $MaxEntries)
    if ($m.Count -gt $MaxEntries) { $n = $MaxEntries - 1; if ($n -lt 1) { $n = 1 } }
    for ($i = 0; $i -lt $n; $i++) {
        $x = $m[$i]
        $name = [string]$x.Name
        if ($x.Category -ne 'ship') { $name = Get-MiningOtherName ([string]$x.Category) }
        if ($x.Category -eq 'wreck') { $name = [string]$x.Name }
        $t = ([string]$x.Count) + ' x ' + $name
        if ($withSalvage -and ($x.Category -eq 'roc' -or $x.Category -eq 'fps')) { $t += ' (surface only)' }
        if ($x.PSObject.Properties['LikelyValue'] -ne $null) { $t = '~' + $t }
        if ($x.Unusual) { $t += ' (big cluster)' }
        if ([string]$x.Confidence -ne 'confirmed') { $t += ' (?)' }
        $key = Get-MiningTagKey $x
        $out += [pscustomobject]@{ Text = $t; Key = $key; Tagged = (Test-MiningTagged $Tags $key); Kind = 'match' }
    }
    if ($m.Count -gt $n) { $out += [pscustomobject]@{ Text = ('+' + ($m.Count - $n) + ' more'); Key = ''; Tagged = $false; Kind = 'more' } }
    return $out
}

function Get-MiningReaderCaps {
    # The signature table for the Fast reader: one base and one cluster cap per row. Ship ores use their own cap
    # (clusterCap in signatures.json, our own data: the biggest cluster our sources list), the other kinds their
    # category's maxCount. A reading "decodes" when it is base x n with 1 <= n <= cap.
    param($Db)
    $bases = New-Object System.Collections.Generic.List[int]
    $caps = New-Object System.Collections.Generic.List[int]
    foreach ($cp in $Db.categories.PSObject.Properties) {
        $catMax = [int]$cp.Value.maxCount
        foreach ($e in @($cp.Value.entries)) {
            if ([int]$e.base -le 0) { continue }
            $cap = $catMax
            if ($e.PSObject.Properties['clusterCap'] -ne $null -and [int]$e.clusterCap -gt 0) { $cap = [math]::Min($catMax, [int]$e.clusterCap) }
            $bases.Add([int]$e.base); $caps.Add([int]$cap)
        }
    }
    return [pscustomobject]@{ Bases = $bases.ToArray(); Caps = $caps.ToArray() }
}

# ---------------------------------------------------------------- the label's life: confirm, show, follow, hide, alert
function New-ScanLabelState {
    return [pscustomobject]@{ Candidate = $null; Stable = 0; Shown = $null; LastSeenMs = [double]0; Anchor = $null; LastAlertNumber = $null; LastAlertMs = [double]-1e12 }
}

function Step-ScanLabel {
    # One capture. $Number: what was read ($null = nothing). $Box: where the digits are on screen (X, Y, Width,
    # Height) or $null. A new number must be read $StableReads times in a row before it replaces the label; the label
    # hides $HoldMs after the number was last seen; it follows the readout only past the dead zone.
    # { Show (new number: draw it); Move (same number, new place); Hide; Confirm (read again right away) }
    param($State, $Number, $Box, [double]$NowMs, [int]$StableReads = 2, [double]$HoldMs = 1500)
    $r = [pscustomobject]@{ Show = $false; Move = $false; Hide = $false; Confirm = $false }
    if ($StableReads -lt 1) { $StableReads = 1 }
    if ($Number -eq $null) {
        $State.Candidate = $null; $State.Stable = 0
        if ($State.Shown -ne $null -and ($NowMs - $State.LastSeenMs) -ge $HoldMs) { $State.Shown = $null; $State.Anchor = $null; $r.Hide = $true }
        return $r
    }
    if ($State.Candidate -ne $null -and [int64]$Number -eq [int64]$State.Candidate) { $State.Stable++ } else { $State.Candidate = [int64]$Number; $State.Stable = 1 }
    if ($State.Shown -ne $null -and [int64]$Number -eq [int64]$State.Shown) {
        $State.LastSeenMs = $NowMs
        if ($Box -ne $null -and (Test-ScanAnchorMoved $State.Anchor $Box)) { $State.Anchor = $Box; $r.Move = $true }
        return $r
    }
    if ($State.Stable -ge $StableReads) {
        $State.Shown = [int64]$Number; $State.LastSeenMs = $NowMs; $State.Anchor = $Box; $r.Show = $true
        return $r
    }
    $r.Confirm = $true
    # an old label whose number is gone still times out while a new one is being confirmed
    if ($State.Shown -ne $null -and ($NowMs - $State.LastSeenMs) -ge $HoldMs) { $State.Shown = $null; $State.Anchor = $null; $r.Hide = $true }
    return $r
}

function Test-ScanAnchorMoved {
    # True when the readout moved more than the dead zone (in digit heights) since the label was placed.
    param($Old, $New)
    if ($New -eq $null) { return $false }
    if ($Old -eq $null) { return $true }
    $dz = $script:MiningDeadZone * [math]::Max(1.0, [double]$New.Height)
    return ([math]::Abs(([double]$New.X + $New.Width / 2.0) - ([double]$Old.X + $Old.Width / 2.0)) -gt $dz -or [math]::Abs(([double]$New.Y + $New.Height) - ([double]$Old.Y + $Old.Height)) -gt $dz)
}

function Test-ScanAlert {
    # Alert once per new detection: when a label is shown with a tagged match, unless the same number already alerted
    # within the cooldown (a rock that blinks in and out as you look around does not ring again and again).
    param($State, [int64]$Number, [bool]$AnyTagged, [double]$NowMs, [double]$CooldownMs = 5000)
    if (-not $AnyTagged) { return $false }
    if ($State.LastAlertNumber -ne $null -and [int64]$State.LastAlertNumber -eq $Number -and ($NowMs - $State.LastAlertMs) -lt $CooldownMs) { return $false }
    $State.LastAlertNumber = $Number; $State.LastAlertMs = $NowMs
    return $true
}

function Get-ScanLabelAnchor {
    # Where the label's top centre goes: under the pin icon and the number together, $GapPx below the digits.
    param($Box, [double]$GapPx = 10)
    $left = [double]$Box.X - $script:MiningPinWidth * [double]$Box.Height
    $right = [double]$Box.X + [double]$Box.Width
    return [pscustomobject]@{ CenterX = [int][math]::Round(($left + $right) / 2.0); Top = [int][math]::Round([double]$Box.Y + [double]$Box.Height + $GapPx) }
}

function Get-ScanLabelPx {
    # Label text height in pixels: Text size (small / medium / large / xl) x screen height / 1080 x font scale %.
    param([string]$Size, [int]$ScreenHeight, [int]$FontScale = 100)
    $k = ([string]$Size).Trim().ToLowerInvariant()
    $f = 1.0
    if ($script:MiningLabelSizes.Contains($k)) { $f = [double]$script:MiningLabelSizes[$k] }
    $sh = [math]::Max(480, $ScreenHeight)
    $fs = [math]::Max(50, [math]::Min(200, $FontScale))
    return [math]::Round($script:MiningLabelBasePx * $f * $sh / 1080.0 * $fs / 100.0, 1)
}

function Resolve-MiningSoundPath {
    # The alert sound file: '' = the Windows notification sound, 'none'/'off' = no sound ($null), 'my-sounds\x.wav' (your
    # own, in my-settings), 'sounds\x.wav' (bundled with the Refinery Timer), or a full path. Missing file = $null.
    param([string]$Value, [string]$DataDir, [string]$ToolFolder)
    $v = ([string]$Value).Trim()
    if ($v -match '^(none|off)$') { return $null }
    if (-not $v) {
        $win = [Environment]::GetEnvironmentVariable('WINDIR')
        if ($win) { foreach ($cn in @('Windows Notify System Generic.wav', 'Windows Notify.wav', 'chimes.wav', 'notify.wav')) { $p = [System.IO.Path]::Combine($win, 'Media', $cn); if (Test-Path -LiteralPath $p) { return $p } } }
        return $null
    }
    if ([System.IO.Path]::IsPathRooted($v)) { if (Test-Path -LiteralPath $v) { return $v }; return $null }
    $cands = @()
    if ($DataDir) { $cands += [System.IO.Path]::Combine($DataDir, $v) }
    if ($ToolFolder) {
        $cands += [System.IO.Path]::Combine($ToolFolder, $v)
        $cands += [System.IO.Path]::Combine([System.IO.Path]::GetDirectoryName($ToolFolder), 'refinery-timer', $v)
    }
    foreach ($c in $cands) { if (Test-Path -LiteralPath $c -PathType Leaf) { return $c } }
    return $null
}
