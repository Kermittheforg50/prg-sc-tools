# Tests for the v1.3.0 Fast reader (ScDigitReader.cs): synthetic crops made from the shipped digit glyphs, the unit
# guard from Smart Citizen #592 / PR #597 ("12,000 uSCU" must not be read as a rock), and the .raw fixtures if present.
# Run: pwsh -NoProfile -File tests\test-reader.ps1 [-Fixtures <folder with .raw files>]
param([string]$Fixtures = '')
$ErrorActionPreference = 'Stop'
$tool = Split-Path -Parent $PSScriptRoot
$pass = 0; $fail = 0
function Check([string]$Name, [bool]$Ok) { if ($Ok) { $script:pass++; Write-Host ('PASS  ' + $Name) } else { $script:fail++; Write-Host ('FAIL  ' + $Name) } }

$src = [IO.File]::ReadAllText([IO.Path]::Combine($tool, 'ScDigitReader.cs'))
$refs = @('System.Drawing')
if ($PSVersionTable.PSEdition -eq 'Core' -and -not $IsWindows) { $src = '#define SC_NO_GDI' + [Environment]::NewLine + $src; $refs = @('System.Drawing.Primitives', 'System.Linq', 'System.Collections') }
if (-not ('ScOverlay.DigitReader' -as [type])) { Add-Type -TypeDefinition $src -ReferencedAssemblies $refs }
Check 'reader: ScDigitReader.cs compiles' ([bool]('ScOverlay.DigitReader' -as [type]))
$lsrc = [IO.File]::ReadAllText([IO.Path]::Combine($tool, 'ScScanLabel.cs'))
if (-not ($PSVersionTable.PSEdition -eq 'Core' -and -not $IsWindows)) { $lsrc = $null }
else { $lsrc = '#define SC_NO_GDI' + [Environment]::NewLine + $lsrc }
if ($lsrc -ne $null -and -not ('ScScan.WavVolume' -as [type])) { Add-Type -TypeDefinition $lsrc -ReferencedAssemblies @('System.Runtime', 'System.Linq', 'System.Collections') }

. ([IO.Path]::Combine($tool, 'signature-match.ps1'))
. ([IO.Path]::Combine($tool, 'mining-alerts.ps1'))
$db = Get-Content -Raw -LiteralPath ([IO.Path]::Combine($tool, 'signatures.json')) | ConvertFrom-Json
$caps = Get-MiningReaderCaps $db
$samples = [IO.Path]::Combine($tool, 'digit-samples.txt')
$reader = New-Object ScOverlay.DigitReader -ArgumentList @($samples, ([int[]]$caps.Bases), ([int[]]$caps.Caps))
Check 'reader: glyphs loaded from digit-samples.txt' ($reader.SampleCount -gt 100)
Check 'reader: 12,000 (6 x 2,000) decodes; 12,001 does not' ($reader.Decodes(12000) -and -not $reader.Decodes(12001))

# ---- synthetic crops: digits from the shipped glyphs (11 px tall), white on black
$glyph = @{}
foreach ($line in [IO.File]::ReadAllLines($samples)) {
    if ($line.StartsWith('#') -or -not $line.Trim()) { continue }
    $p = $line.Split(' ')
    if ($p[2] -ne '11' -or $glyph.ContainsKey($p[0])) { continue }
    $w = [int]$p[1]; $hex = $p[3]
    $px = New-Object byte[] ($w * 11)
    for ($i = 0; $i -lt $px.Length; $i++) { $px[$i] = [Convert]::ToByte($hex.Substring(2 * $i, 2), 16) }
    $glyph[$p[0]] = @{ W = $w; Px = $px }
}
Check 'reader: an 11 px glyph for every digit used here' ($glyph.ContainsKey('1') -and $glyph.ContainsKey('2') -and $glyph.ContainsKey('0'))
function New-Crop([string]$Text, [string]$Tail = '') {
    # $Text: digits and ',' ; $Tail: '' | 'u' (just the short micro sign) | 'uSCU' | 'SCU' | 'far' (a bright blob far along the line)
    $W = 200; $H = 40; $top = 14
    $img = New-Object byte[] ($W * $H)
    $x = 10
    foreach ($ch in $Text.ToCharArray()) {
        if ($ch -eq ',') { for ($yy = $top + 10; $yy -lt $top + 13; $yy++) { for ($xx = $x; $xx -lt $x + 2; $xx++) { $img[$yy * $W + $xx] = 230 } }; $x += 4; continue }
        $g = $glyph[[string]$ch]
        for ($yy = 0; $yy -lt 11; $yy++) { for ($xx = 0; $xx -lt $g.W; $xx++) { $img[($top + $yy) * $W + $x + $xx] = $g.Px[$yy * $g.W + $xx] } }
        $x += $g.W + 2
    }
    function Box($x0, $y0, $bw, $bh) { for ($yy = $y0; $yy -lt $y0 + $bh; $yy++) { for ($xx = $x0; $xx -lt $x0 + $bw; $xx++) { if ($yy -eq $y0 -or $yy -eq $y0 + $bh - 1 -or $xx -eq $x0 -or $xx -eq $x0 + $bw - 1) { $img[$yy * $W + $xx] = 235 } } } }
    if ($Tail -eq 'uSCU' -or $Tail -eq 'SCU' -or $Tail -eq 'u') {
        $x += 3
        if ($Tail -ne 'SCU') {
            # the micro sign as the HUD draws it: a short "u" (about half a digit tall) sitting on the line
            for ($yy = $top + 5; $yy -lt $top + 11; $yy++) { $img[$yy * $W + $x] = 235; $img[$yy * $W + $x + 1] = 235; $img[$yy * $W + $x + 4] = 235; $img[$yy * $W + $x + 5] = 235 }
            for ($xx = $x; $xx -lt $x + 6; $xx++) { $img[($top + 10) * $W + $xx] = 235 }
            $x += 9
        }
        if ($Tail -ne 'u') { foreach ($k in 1..3) { Box $x $top 6 11; $x += 8 } }
    }
    if ($Tail -eq 'far') { Box ($x + 80) $top 6 11 }
    $z = New-Object byte[] ($W * $H)
    for ($i = 0; $i -lt $img.Length; $i++) { $z[$i] = $img[$i] }
    return @{ W = $W; H = $H; R = $img; G = $img.Clone(); B = $z }
}
function Read-Crop($C) { return $reader.Read($C.W, $C.H, $C.R, $C.G, $C.B, 11.0) }
function Read-Value($C) { $rd = Read-Crop $C; if ($rd -eq $null -or -not $rd.Decoded) { return $null }; return $rd.Value }
$plain = Read-Value (New-Crop '12,000')
Check ('reader: a plain "12,000" reads as 12000 (got ' + $plain + ')') ($plain -eq 12000)
$micro = Read-Value (New-Crop '12,000' 'uSCU')
Check ('unit guard: "12,000 uSCU" is NOT read (got ' + $micro + ')') ($micro -eq $null)
$mu = Read-Value (New-Crop '12,000' 'u')
Check ('unit guard: the short micro sign right after the digits blocks the reading (got ' + $mu + ')') ($mu -eq $null)
$scu = Read-Value (New-Crop '12,000' 'SCU')
Check ('unit guard: "12,000 SCU" (cargo) is NOT read (got ' + $scu + ')') ($scu -eq $null)
$far = Read-Value (New-Crop '12,000' 'far')
Check ('unit guard: a bright blob far along the line does not block the reading (got ' + $far + ')') ($far -eq 12000)
Check 'unit guard: HasTrailingText is false with nothing after the digits' (-not [ScOverlay.DigitReader]::HasTrailingText((New-Object 'System.Collections.Generic.List[int[]]'), 0, 11, (New-Object 'System.Collections.Generic.List[int[]]')))

# ---- WAV volume (alert sound)
if ('ScScan.WavVolume' -as [type]) {
    $wav = New-Object byte[] 48
    [Text.Encoding]::ASCII.GetBytes('RIFF').CopyTo($wav, 0); [BitConverter]::GetBytes([int]40).CopyTo($wav, 4); [Text.Encoding]::ASCII.GetBytes('WAVEfmt ').CopyTo($wav, 8)
    [BitConverter]::GetBytes([int]16).CopyTo($wav, 16); [BitConverter]::GetBytes([int16]1).CopyTo($wav, 20); [BitConverter]::GetBytes([int16]1).CopyTo($wav, 22)
    [BitConverter]::GetBytes([int]8000).CopyTo($wav, 24); [BitConverter]::GetBytes([int]16000).CopyTo($wav, 28); [BitConverter]::GetBytes([int16]2).CopyTo($wav, 32); [BitConverter]::GetBytes([int16]16).CopyTo($wav, 34)
    [Text.Encoding]::ASCII.GetBytes('data').CopyTo($wav, 36); [BitConverter]::GetBytes([int]4).CopyTo($wav, 40)
    [BitConverter]::GetBytes([int16]10000).CopyTo($wav, 44); [BitConverter]::GetBytes([int16]-20000).CopyTo($wav, 46)
    $half = [ScScan.WavVolume]::Scale($wav, 0.5)
    Check 'sound: WavVolume halves 16-bit samples and keeps the header' ([BitConverter]::ToInt16($half, 44) -eq 5000 -and [BitConverter]::ToInt16($half, 46) -eq -10000 -and [Text.Encoding]::ASCII.GetString($half, 0, 4) -eq 'RIFF')
    $same = [ScScan.WavVolume]::Scale($wav, 1.0)
    Check 'sound: volume 1.0 leaves the samples alone' ([BitConverter]::ToInt16($same, 44) -eq 10000)
}

# ---- real screenshots (.raw like calibrate-reader reads: line 1 "w h digitPx", then red, green, blue planes;
# the expected number is the end of the file name, e.g. g1_7200.raw)
if ($Fixtures -and (Test-Path -LiteralPath $Fixtures)) {
    foreach ($f in @(Get-ChildItem -LiteralPath $Fixtures -Filter '*.raw' | Sort-Object Name)) {
        if ($f.BaseName -notmatch '_(\d{4,6})$') { continue }
        $d = $Matches[1]; $want = $d.Substring(0, $d.Length - 3) + ',' + $d.Substring($d.Length - 3)
        $bytes = [IO.File]::ReadAllBytes($f.FullName)
        $nl = [Array]::IndexOf($bytes, [byte]10)
        $hd = [Text.Encoding]::ASCII.GetString($bytes, 0, $nl).Trim().Split(' ')
        $w = [int]$hd[0]; $h = [int]$hd[1]; $dpx = [double]::Parse($hd[2], [Globalization.CultureInfo]::InvariantCulture); $n = $w * $h
        $r = New-Object byte[] $n; $g = New-Object byte[] $n; $b = New-Object byte[] $n
        [Array]::Copy($bytes, $nl + 1, $r, 0, $n); [Array]::Copy($bytes, $nl + 1 + $n, $g, 0, $n); [Array]::Copy($bytes, $nl + 1 + 2 * $n, $b, 0, $n)
        $rd = $reader.Read($w, $h, $r, $g, $b, $dpx)
        $got = ''; if ($rd -ne $null) { $got = $rd.Text }
        Check ('fixture ' + $f.Name + ': reads ' + $want + ' (got ' + $got + ')') ($got -eq $want)
    }
}
Write-Host ('Passed: ' + $pass + '   Failed: ' + $fail)
if ($fail -gt 0) { exit 1 }
