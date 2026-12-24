# Offline tests for the matching logic. Run:  pwsh -File tests/test-matching.ps1   (or powershell.exe on Windows)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $root 'signature-match.ps1')
$db = Import-JsonFile (Join-Path $root 'signatures.json')
$cfgFile = Join-Path $root 'config.default.json'
if (-not (Test-Path $cfgFile)) { $cfgFile = Join-Path $root 'config.json' }
$cfg = Import-JsonFile $cfgFile
$fail = 0
function Check($name, $cond) { if ($cond) { Write-Host "PASS  $name" } else { Write-Host "FAIL  $name"; $script:fail++ } }
function Top($v) { $r = @(Find-Signature -Value $v -Database $db -EnabledCategories $cfg.enabledCategories); if ($r.Count) { "$($r[0].Name) x$($r[0].Count)" } else { 'none' } }

# --- OCR text parsing
Check 'plain digits'           ((Convert-OcrTextToNumber '6340') -eq 6340)
Check 'comma separator'        ((Convert-OcrTextToNumber '6,340') -eq 6340)
Check 'space separator'        ((Convert-OcrTextToNumber '6 340') -eq 6340)
Check 'label + number'         ((Convert-OcrTextToNumber 'RS 14280') -eq 14280)
Check 'label colon'            ((Convert-OcrTextToNumber 'SIG: 3,170') -eq 3170)
Check 'O read for 0'           ((Convert-OcrTextToNumber '1O,110') -eq 10110)
Check 'l read for 1'           ((Convert-OcrTextToNumber '4l80') -eq 4180)
Check 'word with no digits'    ((Convert-OcrTextToNumber 'BOSS') -eq $null)
Check 'too short ignored'      ((Convert-OcrTextToNumber '12') -eq $null)
Check 'empty'                  ((Convert-OcrTextToNumber '') -eq $null)
Check 'longest number wins'    ((Convert-OcrTextToNumber "ID 123`n12,855") -eq 12855)

# --- matching (from the source tables)
Check 'Quantainium x1'         ((Top 3170) -eq 'Quantainium x1')
Check 'Quantainium x2'         ((Top 6340) -eq 'Quantainium x2')
Check 'Borase x4 (RSI sheet)'  ((Top 14280) -eq 'Borase x4')
Check 'Bexalite x5 = 18000 flagged unusual' ((@(Find-Signature -Value 18000 -Database $db) | Where-Object { $_.Name -eq 'Bexalite' }).Unusual -eq $true)
Check 'Iron x5'               ((Top 21350) -eq 'Iron x5')
Check 'Ice x1'                ((Top 4300) -eq 'Ice x1')
Check 'Aslarite x5 beats Savrilium x6 on 19200' ((Top 19200) -eq 'Aslarite x5')
Check 'panels x4 = 8000'      (@(Find-Signature -Value 8000 -Database $db | Where-Object { $_.Category -eq 'salvage' -and $_.Count -eq 4 }).Length -eq 1)
Check '12000 lists ROC and FPS and salvage' (@(Find-Signature -Value 12000 -Database $db).Count -ge 3)
Check '6341 -> no match'      (@(Find-Signature -Value 6341 -Database $db).Count -eq 0)
Check 'category disable'      (@(Find-Signature -Value 3000 -Database $db -EnabledCategories ([pscustomobject]@{ fps = $false; wreck = $false })).Count -eq 0)

# --- formatting
$m = Find-Signature -Value 6340 -Database $db -EnabledCategories $cfg.enabledCategories
$lines = Format-OverlayLines -Value 6340 -MatchList $m -MaxResultLines 4
Check 'format primary'        ($lines[0].Text -eq 'Quantainium x2' -and $lines[0].Kind -eq 'primary')
Check 'format raw'            ($lines[-1].Text -eq '6,340 RS')
$u = Format-OverlayLines -Value 6341 -MatchList @() -MaxResultLines 4
Check 'format unknown'        ($u[0].Text -eq 'Unknown signature' -and $u[1].Text -eq '6,341 RS')

# --- table sanity: every base value is unique within ship, and counts*base match the published examples
$bases = @($db.categories.ship.entries | ForEach-Object { $_.base })
Check 'ship bases unique'     (($bases | Select-Object -Unique).Count -eq $bases.Count)
Check 'ship entry count 26'   ($bases.Count -eq 26)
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

Write-Host ""
if ($fail -eq 0) { Write-Host "All tests passed." } else { Write-Host "$fail test(s) FAILED."; exit 1 }
