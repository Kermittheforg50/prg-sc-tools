# Offline tests for the refinery timer's pure logic. Run:  pwsh -File tests/test-logic.ps1  (or powershell.exe on Windows)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $root 'timer-logic.ps1')
$fail = 0; $pass = 0
function Check($name, $cond) { if ($cond) { $script:pass++; Write-Host "PASS  $name" } else { Write-Host "FAIL  $name" -ForegroundColor Red; $script:fail++ } }
function L($text, $x, $y, $w, $h) { [pscustomobject]@{ Text = $text; X = $x; Y = $y; Width = $w; Height = $h } }
$D = [string][char]0x00B7

# ---------------------------------------------------------------- duration text (OCR noise)
$cases = @(
    @('19h 12m', 69120), @('19h12m', 69120), @('19H 12M', 69120), @('l9h I2m', 69120), @('19h 1Zm', 69120), @('19 h 12 m', 69120),
    @('19h l2rn', 69120), @('O9h O5m', 32700), @('1d 4h', 100800), @('1d4h', 100800), @('45m', 2700), @('12m 30s', 750), @('12m3Os', 750),
    @('5h', 18000), @('Sh', 18000), @('2d', 172800), @('0h 0m', 0), @('19h 12m.', 69120), @('(19h 12m)', 69120), @('1h 05m', 3900)
)
foreach ($c in $cases) { Check "duration '$($c[0])' -> $($c[1])" ((ConvertFrom-DurationText $c[0]) -eq $c[1]) }
foreach ($bad in @('', 'TIME', 'CANCEL', 'CONFIRM', '1535.00 aUEC', '0.38 cSCU', '19h 75m', '1d 30h', '12', 'PROCESSING', 'WORK ORDER 1', '19h 12m 9d')) {
    Check "not a duration: '$bad'" ((ConvertFrom-DurationText $bad) -eq $null)
}

# ---------------------------------------------------------------- time left text
Check 'left 19h11m59s -> 19h 12m (rounds up)' ((Format-TimeLeft 69119) -eq '19h 12m')
Check 'left 1h exact'      ((Format-TimeLeft 3600) -eq '1h 0m')
Check 'left 45m'           ((Format-TimeLeft 2700) -eq '45m')
Check 'left 30s'           ((Format-TimeLeft 30) -eq '30s')
Check 'left 1d 4h'         ((Format-TimeLeft 100800) -eq '1d 4h')
Check 'left 2d'            ((Format-TimeLeft 172800) -eq '2d')

# ---------------------------------------------------------------- simulated 1920x1080 terminal screens
function Get-Header($station) {
    @(
        (L '// REFINERY SYSTEM' 330 150 200 14),
        (L $station 330 172 620 34),
        (L 'REFINEMENT CENTER' 1000 180 230 18),
        (L 'USER' 1450 150 50 14), (L 'KermitTheFrog' 1450 170 160 16),
        (L 'FUNDS' 1650 150 60 14), (L '1,234,567 aUEC' 1650 170 170 16)
    )
}
$quote = (Get-Header 'MIC-L1 SHALLOW FRONTIER STATION') + @(
    (L 'SETUP' 760 260 80 20), (L 'WORK ORDER 0' 700 300 150 14),
    (L 'CONSTRUCTION MATERIALS' 700 340 260 14), (L '12 cSCU' 1120 340 80 14),
    (L 'METHOD' 700 400 80 14), (L 'DINYX SOLVENTATION' 950 400 230 14),
    (L 'TOTAL COST' 700 760 120 14), (L '1535.00 aUEC' 1080 758 140 16),
    (L '// PROCESSING' 700 800 150 14),
    (L 'PROCESSING TIME' 700 835 170 15), (L '19h 12m' 1080 826 110 30),
    (L 'CANCEL' 720 900 90 18), (L 'CONFIRM' 1000 900 110 18)
)
$processing = (Get-Header 'MIC-L1 SHALLOW FRONTIER STATION') + @(
    (L 'PROCESSING' 760 260 140 20), (L 'WORK ORDER 1' 700 300 150 14),
    (L 'YIELD' 700 760 60 14), (L '0.38 cSCU' 1100 758 100 16),
    (L '// PROCESSING' 700 800 150 14),
    (L 'TIME REMAINING' 700 835 165 15), (L '19h 11m' 1080 826 110 30)
)
$r = Find-DurationInLines $quote
Check 'quote screen: 19h 12m' ($r.Seconds -eq 69120 -and $r.Kind -eq 'quote')
$r = Find-DurationInLines $processing
Check 'processing screen: 19h 11m' ($r.Seconds -eq 69060 -and $r.Kind -eq 'processing')

$v = @($quote | Where-Object { $_.Text -ne '19h 12m' -and $_.Text -ne 'PROCESSING TIME' }) + @((L 'PROCESSING TIME 19h 12m' 700 830 490 30))
Check 'label and value read as one line' ((Find-DurationInLines $v).Seconds -eq 69120)

$v = @($quote | Where-Object { $_.Text -ne '19h 12m' }) + @((L '19h' 1080 826 50 30), (L '12m' 1140 826 50 30))
Check 'value split in two pieces on the row' ((Find-DurationInLines $v).Seconds -eq 69120)

$v = @($quote | Where-Object { $_.Text -ne '19h 12m' -and $_.Text -ne 'PROCESSING TIME' }) + @((L 'PR0CESSING TlME' 700 835 170 15), (L 'l9h I2m' 1080 826 110 30))
Check 'noisy label + noisy value' ((Find-DurationInLines $v).Seconds -eq 69120)

$v = @($quote | Where-Object { $_.Text -ne '19h 12m' }) + @((L '19h 12m' 700 856 110 26))
Check 'value just below the label' ((Find-DurationInLines $v).Seconds -eq 69120)

$v = @($quote | Where-Object { $_.Text -ne '19h 12m' })
$r = Find-DurationInLines $v
Check 'label but no value -> Seconds null + label line kept' ($r -ne $null -and $r.Seconds -eq $null -and $r.LabelLine.Text -eq 'PROCESSING TIME')

# skewed (in-world screen seen at an angle): value sits a bit lower than the label
$v = @($quote | Where-Object { $_.Text -ne '19h 12m' }) + @((L '19h 12m' 1080 834 110 30))
Check 'skewed row still matches' ((Find-DurationInLines $v).Seconds -eq 69120)

$both = $processing + @((L 'PROCESSING TIME' 700 700 170 15), (L '19h 12m' 1080 691 110 30))
Check 'TIME REMAINING preferred over PROCESSING TIME' ((Find-DurationInLines $both).Seconds -eq 69060)

$noLabel = @($quote | Where-Object { $_.Text -ne 'PROCESSING TIME' })
$r = Find-DurationInLines $noLabel
Check 'no label, one clear duration -> unlabeled' ($r.Seconds -eq 69120 -and $r.Kind -eq 'unlabeled')
$noLabel2 = $noLabel + @((L '2h 30m' 300 600 80 20))
Check 'no label, two different durations -> no guess' ((Find-DurationInLines $noLabel2) -eq $null)
Check 'empty OCR -> null' ((Find-DurationInLines @()) -eq $null)

# ---------------------------------------------------------------- station
$s = Find-StationInLines $quote
Check 'station full name' ($s.Full -eq 'MIC-L1 SHALLOW FRONTIER STATION')
Check 'station short = L-point code' ($s.Short -eq 'MIC-L1' -and $s.Key -eq 'MIC-L1')
$s = Find-StationInLines (Get-Header 'MIC-LI SHALLOW FRONTIER STATI0N')
Check 'noisy header MIC-LI ... STATI0N -> MIC-L1' ($s.Short -eq 'MIC-L1')
$s = Find-StationInLines (Get-Header 'mic l1 shallow frontier station')
Check 'lowercase, no hyphen -> MIC-L1' ($s.Short -eq 'MIC-L1')
$s = Find-StationInLines (Get-Header 'ARC-Ll WIDE FOREST STATION')
Check 'ARC-Ll -> ARC-L1' ($s.Short -eq 'ARC-L1')
$s = Find-StationInLines (Get-Header 'HUR-L2 FAITHFUL DREAM STATION')
Check 'HUR-L2' ($s.Short -eq 'HUR-L2')
$s = Find-StationInLines (Get-Header 'CRU-L5 BEAUTIFUL GLEN STATION')
Check 'CRU-L5' ($s.Short -eq 'CRU-L5')
$merged = @((L '// REFINERY SYSTEM' 330 150 200 14), (L 'MIC-L1 SHALLOW FRONTIER STATION REFINEMENT CENTER' 330 172 900 34))
$s = Find-StationInLines $merged
Check 'header glued to REFINEMENT CENTER' ($s.Full -eq 'MIC-L1 SHALLOW FRONTIER STATION')
$split = @((L '// REFINERY SYSTEM' 330 150 200 14), (L 'MIC-L1 SHALLOW' 330 172 290 34), (L 'FRONTIER STATION' 640 172 310 34), (L 'REFINEMENT CENTER' 1000 180 230 18))
$s = Find-StationInLines $split
Check 'header split in two OCR lines' ($s.Short -eq 'MIC-L1' -and $s.Full -eq 'MIC-L1 SHALLOW FRONTIER STATION')
$s = Find-StationInLines (Get-Header 'LEVSKI')
Check 'Levski (no STATION word) via REFINEMENT CENTER' ($s.Short -eq 'Levski')
$s = Find-StationInLines @((L '// REFINERY SYSTEM' 330 150 200 14), (L 'CHECKMATE' 330 172 300 34))
Check 'Checkmate via line under REFINERY SYSTEM' ($s.Short -eq 'Checkmate')
$s = Find-StationInLines (Get-Header 'RUIN STATION')
Check 'Ruin Station short name' ($s.Short -eq 'Ruin Station' -and $s.Key -eq 'RUIN')
$s = Find-StationInLines (Get-Header 'ORBITUARY')
Check 'Orbituary' ($s.Short -eq 'Orbituary')
Check 'no header -> null' ((Find-StationInLines @((L 'SETUP' 760 260 80 20), (L '19h 12m' 1080 826 110 30))) -eq $null)
Check 'REFINERY SYSTEM line is not the station' ((Find-StationInLines @((L '// REFINERY SYSTEM' 330 150 200 14))) -eq $null)

$i = Get-StationInfo 'SHALLOW FRONTIER STATION'
Check 'long name without code -> first two words' ($i.Short -eq 'Shallow Frontier')
$i = Get-StationInfo 'Checkmate'
Check 'typed name key matches OCR key' (Test-StationMatch $i.Key (Get-StationInfo 'CHECKMATE STATION').Key)
Check 'typed MIC-L1 matches header' (Test-StationMatch (Get-StationInfo 'mic-l1').Key (Get-StationInfo 'MIC-L1 SHALLOW FRONTIER STATION').Key)
Check 'MIC-L1 != MIC-L2' (-not (Test-StationMatch 'MIC-L1' 'MIC-L2'))
Check 'CHECKMATE ~ CHECKMATF (OCR slip)' (Test-StationMatch 'CHECKMATE' 'CHECKMATF')
Check 'CHECKMATE != LEVSKI' (-not (Test-StationMatch 'CHECKMATE' 'LEVSKI'))

# ---------------------------------------------------------------- dedupe
$now = 1765000000
$jobs = @()
$res = Add-OrUpdateJob -Jobs $jobs -Station 'MIC-L1 SHALLOW FRONTIER STATION' -FinishUnix ($now + 69120) -NowUnix $now
$jobs = $res.Jobs
Check 'first capture adds' ($res.Action -eq 'added' -and @($jobs).Count -eq 1)
$res = Add-OrUpdateJob -Jobs $jobs -Station 'MIC-LI SHALLOW FRONTIER STATI0N' -FinishUnix ($now + 40 + 69060) -NowUnix ($now + 40)
$jobs = $res.Jobs
Check 'quote then processing screen -> updated, not doubled' ($res.Action -eq 'updated' -and @($jobs).Count -eq 1)
$res = Add-OrUpdateJob -Jobs $jobs -Station 'ARC-L1 WIDE FOREST STATION' -FinishUnix ($now + 69100) -NowUnix $now
$jobs = $res.Jobs
Check 'same time, other station -> added' ($res.Action -eq 'added' -and @($jobs).Count -eq 2)
$res = Add-OrUpdateJob -Jobs $jobs -Station 'MIC-L1 SHALLOW FRONTIER STATION' -FinishUnix ($now + 69120 + 600) -NowUnix $now
$jobs = $res.Jobs
Check 'same station, 10 min apart -> second job' ($res.Action -eq 'added' -and @($jobs).Count -eq 3)

# ---------------------------------------------------------------- clear rules + undo
$t = 1765000000
$set = @(
    (New-Job 'MIC-L1 SHALLOW FRONTIER STATION' ($t - 100) $t -Id 'a'),
    (New-Job 'MIC-L1 SHALLOW FRONTIER STATION' ($t + 3600) $t -Id 'b'),
    (New-Job 'ARC-L1 WIDE FOREST STATION' ($t - 5) $t -Id 'c'),
    (New-Job 'CHECKMATE STATION' ($t) $t -Id 'd'),
    (New-Job 'LEVSKI' ($t + 50) $t -Id 'e')
)
$c = Clear-CompletedAtStation $set 'MIC-L1' $t
Check 'clear at MIC-L1 removes only its finished job' ((@($c.Removed.id) -join ',') -eq 'a')
Check 'unfinished MIC-L1 job stays' ((@($c.Jobs.id) -join ',') -eq 'b,c,d,e')
$c2 = Clear-CompletedAtStation $set 'LEVSKI' $t
Check 'clear at station with only running jobs removes nothing' (@($c2.Removed).Count -eq 0 -and @($c2.Jobs).Count -eq 5)
$all = Clear-AllCompleted $c.Jobs $t
Check 'clear all finished (finish == now counts as finished)' ((@($all.Removed.id) -join ',') -eq 'c,d' -and (@($all.Jobs.id) -join ',') -eq 'b,e')
$back = Restore-Jobs $all.Jobs $all.Removed
Check 'undo puts them back' ((@((Get-SortedJobs $back).id) -join ',') -eq 'c,d,e,b')
$back2 = Restore-Jobs $back $all.Removed
Check 'undo twice does not duplicate' (@($back2).Count -eq 4)
Check 'newly ready = finished and not notified' ((@((Get-NewlyReadyJobs $set $t).id) -join ',') -eq 'a,c,d')

# ---------------------------------------------------------------- panel lines: sorting + 4-line cap
$p = @(
    (New-Job 'LEVSKI' ($t + 26 * 3600) $t),
    (New-Job 'ARC-L1 WIDE FOREST STATION' ($t + 2 * 3600 + 14 * 60) $t),
    (New-Job 'MIC-L1 SHALLOW FRONTIER STATION' ($t - 60) $t),
    (New-Job 'CHECKMATE STATION' ($t + 45 * 60) $t),
    (New-Job 'HUR-L2 FAITHFUL DREAM STATION' ($t + 19 * 3600 + 11 * 60) $t),
    (New-Job 'RUIN STATION' ($t + 5 * 86400) $t)
)
$pl = @(Get-PanelLines -Jobs $p -NowUnix $t -MaxLines 4)
Check 'panel: 4 jobs + more line' ($pl.Count -eq 5 -and $pl[4].Kind -eq 'more' -and $pl[4].Text -like '+2 more*')
Check 'panel: finished first, in green kind' ($pl[0].Kind -eq 'ready' -and $pl[0].Text -eq "MIC-L1 $D ready")
Check 'panel: soonest first' ($pl[1].Text -eq "Checkmate Station $D 45m left" -and $pl[2].Text -eq "ARC-L1 $D 2h 14m left" -and $pl[3].Text -eq "HUR-L2 $D 19h 11m left")
$pl = @(Get-PanelLines -Jobs @($p[0], $p[1]) -NowUnix $t -MaxLines 4)
Check 'panel: no more line when it fits' ($pl.Count -eq 2)
Check 'panel: empty list -> nothing (panel hides)' (@(Get-PanelLines -Jobs @() -NowUnix $t).Count -eq 0)

# ---------------------------------------------------------------- hotkeys
$h = ConvertTo-HotkeySpec 'Ctrl+Shift+R'
Check 'Ctrl+Shift+R' ($h.Modifiers -eq 6 -and $h.Vk -eq 0x52 -and $h.Text -eq 'Ctrl+Shift+R')
$h = ConvertTo-HotkeySpec 'ctrl + shift + f5'
Check 'ctrl + shift + f5' ($h.Modifiers -eq 6 -and $h.Vk -eq 0x74)
$h = ConvertTo-HotkeySpec 'Alt+Num5'
Check 'Alt+Num5' ($h.Modifiers -eq 1 -and $h.Vk -eq 0x65)
foreach ($k in @('Ctrl+Shift+C', 'Ctrl+Shift+X', 'Ctrl+Shift+U', 'Ctrl+Shift+E')) { Check "parse $k" ((ConvertTo-HotkeySpec $k).Vk -eq [int][char]$k[-1]) }
$threw = $false; try { ConvertTo-HotkeySpec 'Ctrl+Shift' | Out-Null } catch { $threw = $true }
Check 'no main key -> error' $threw
$threw = $false; try { ConvertTo-HotkeySpec 'Ctrl+Banana' | Out-Null } catch { $threw = $true }
Check 'unknown key -> error' $threw

# ---------------------------------------------------------------- jobs file round trip + config
$json = ConvertTo-JobsJson @($set[0]) @($set[2], $set[3])
$back = ConvertFrom-JobsJson $json
Check 'json: single job stays a list' (@($back.Jobs).Count -eq 1 -and $back.Jobs[0].id -eq 'a' -and $back.Jobs[0].finishUnix -eq ($t - 100))
Check 'json: undo list saved too' (@($back.LastRemoved).Count -eq 2)
Check 'json: utc text written' ($json -match 'finishUtc')
$back = ConvertFrom-JobsJson (ConvertTo-JobsJson @() @())
Check 'json: empty' (@($back.Jobs).Count -eq 0)
$cfgFile = Join-Path $root 'config.default.json'
if (-not (Test-Path $cfgFile)) { $cfgFile = Join-Path $root 'config.json' }
$cfg = Import-JsonFile $cfgFile
Check 'config: default hotkeys' ($cfg.hotkeys.capture -eq 'Ctrl+Shift+R' -and $cfg.hotkeys.clearStation -eq 'Ctrl+Shift+C' -and $cfg.hotkeys.clearAll -eq 'Ctrl+Shift+X' -and $cfg.hotkeys.undo -eq 'Ctrl+Shift+U' -and $cfg.hotkeys.manager -eq 'Ctrl+Shift+E')
Check 'config: top-center' ($cfg.anchor -eq 'top-center' -and $cfg.maxLines -eq 4)

# ---------------------------------------------------------------- config merge (defaults + your settings file)
$mt = Join-Path ([System.IO.Path]::GetTempPath()) ('cfgmerge-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $mt | Out-Null
$dPath = Join-Path $mt 'config.default.json'; $uPath = Join-Path $mt 'user.config.json'
[System.IO.File]::WriteAllText($dPath, '{"a":1,"b":"x","nest":{"p":1,"q":2},"list":[1,2,3],"newInLaterVersion":7}')
[System.IO.File]::WriteAllText($uPath, '{"a":5,"nest":{"q":9},"list":[4],"userOnly":true}')
$mc = Import-MergedConfig $dPath $uPath
Check 'merge: user value wins' ($mc.a -eq 5)
Check 'merge: missing user key -> default' ($mc.b -eq 'x' -and $mc.newInLaterVersion -eq 7)
Check 'merge: nested objects merge key by key' ($mc.nest.p -eq 1 -and $mc.nest.q -eq 9)
Check 'merge: lists replaced whole' (@($mc.list).Count -eq 1 -and @($mc.list)[0] -eq 4)
Check 'merge: user-only key kept' ($mc.userOnly -eq $true)
Check 'merge: no user file -> defaults' ((Import-MergedConfig $dPath (Join-Path $mt 'missing.json')).a -eq 1)
Check 'merge: user = defaults path (standalone) -> just that file' ((Import-MergedConfig $dPath $dPath).a -eq 1)
Check 'merge: no files -> empty object' (@((Import-MergedConfig (Join-Path $mt 'n1.json') (Join-Path $mt 'n2.json')).PSObject.Properties).Count -eq 0)
[System.IO.File]::WriteAllText($uPath, '{ broken')
$mc = Import-MergedConfig $dPath $uPath
Check 'merge: unreadable user file -> defaults + warning' ($mc.a -eq 1 -and $script:ConfigWarning -like '*Could not read*')
Check 'merge: null user -> defaults object' ((Merge-ConfigObject ([pscustomobject]@{ k = 1 }) $null).k -eq 1)
Check 'merge: number is not an object' (-not (Test-IsJsonObject 5) -and (Test-IsJsonObject ([pscustomobject]@{ k = 1 })))
Remove-Item -Recurse -Force $mt
# ------------------------------------------------------------------ v1.2.5: names + history
$hj = New-Job -Station 'ARC-L1 Wide Forest Station' -FinishUnix 2000 -NowUnix 1000
Check 'v1.2.5: new job has an empty name' ($hj.name -eq '')
$hj.name = 'Quant run'
$rt = ConvertFrom-JobsJson (ConvertTo-JobsJson @($hj) @())
Check 'v1.2.5: job name saved and read back' ($rt.Jobs[0].name -eq 'Quant run')
$pl5 = @(Get-PanelLines @($hj) 1500 4)
Check 'v1.2.5: panel shows the name with the station' ($pl5[0].Text -like 'Quant run (*')
$old = ConvertFrom-JobsJson '{"jobs":[{"id":"a","station":"CRU-L1 Ambitious Dream Station","finishUnix":5000,"addedUnix":1000}]}'
Check 'v1.2.5: jobs saved before 1.2.5 still load (no name)' ($old.Jobs.Count -eq 1 -and $old.Jobs[0].name -eq '')
$h = @(Update-JobHistory @() @($hj) 1500)
Check 'v1.2.5 history: new job -> running entry with set duration' ($h.Count -eq 1 -and $h[0].how -eq 'running' -and $h[0].durationSec -eq 1000 -and $h[0].startUnix -eq 1000 -and $h[0].name -eq 'Quant run')
$h = @(Update-JobHistory $h @($hj) 2100)
Check 'v1.2.5 history: finish time reached -> completed' ($h[0].completedUnix -eq 2000 -and $h[0].how -eq 'ready')
$h = @(Update-JobHistory $h @() 2500)
Check 'v1.2.5 history: cleared after finishing -> collected' ($h[0].removedUnix -eq 2500 -and $h[0].how -eq 'collected')
$hj2 = New-Job -Station 'CRU-L1 Ambitious Dream Station' -FinishUnix 9000 -NowUnix 3000
$h = @(Update-JobHistory $h @($hj2) 3000)
$hj2.finishUnix = 6000
$h = @(Update-JobHistory $h @($hj2) 3100)
Check 'v1.2.5 history: edited time updates the set duration' ((@($h | Where-Object { $_.id -eq $hj2.id }))[0].durationSec -eq 3000)
$h = @(Update-JobHistory $h @() 3200)
Check 'v1.2.5 history: removed before it finished -> removed early' ((@($h | Where-Object { $_.id -eq $hj2.id }))[0].how -eq 'removed early' -and $h.Count -eq 2)
$h2 = @(ConvertFrom-HistoryJson (ConvertTo-HistoryJson $h))
Check 'v1.2.5 history: file round trip' ($h2.Count -eq 2 -and $h2[0].how -eq 'collected' -and $h2[1].durationSec -eq 3000)
Check 'v1.2.5 history: never loses old entries' (@(Update-JobHistory $h2 @() 9999).Count -eq 2)
$mgr = [System.IO.File]::ReadAllText((Join-Path $root 'ScRefineryNative.cs'))
Check 'v1.2.5 manager: Add a job button, name box, end time' ($mgr -match '"Add a job"' -and $mgr -match 'NameBox' -and $mgr -match '"ends "')
$scr = [System.IO.File]::ReadAllText((Join-Path $root 'sc-refinery-timer.ps1'))
Check 'v1.2.5 manager: add action and names handled; history synced on save' ($scr -match "'add' \{" -and $scr -match 'NameChanged' -and $scr -match 'Sync-History')

Write-Host ""
Write-Host ("{0} passed, {1} failed" -f $pass, $fail)
if ($fail -gt 0) { exit 1 }
