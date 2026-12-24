<#
  Runs the Fast (digit matching) reader on a folder of screenshots and prints what it read, with timings.
  For calibrating new ships: take full-screen screenshots of a scan readout (PNG), put them in a folder, run:
     calibrate-reader.bat "C:\path\to\folder"            (or: powershell -File calibrate-reader.ps1 -Folder ...)
  Options:
     -Region "0.38,0.28,0.24,0.17"   fraction of the screen to read (default: the one in your settings, else this)
     -Full                           read the whole picture instead of the region (for already-cropped images)
     -ScreenHeight 1080              screen height the screenshots were taken at (default: the picture height)
     -Cut 5                          also print new glyph lines for digit-samples.txt from the first row with 5 digits
  A file name like "rsi_12345.png" is checked against 12,345 (PASS/FAIL). Nothing is changed or sent anywhere.
  Also reads ".raw" files (made by the tests on other systems): line 1 "w h digitPx", then red, green, blue planes.
#>
param([string]$Folder = '.', [string]$Region = '', [switch]$Full, [int]$ScreenHeight = 0, [int]$Cut = 0, [string]$DataDir = '')
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not ('ScOverlay.DigitReader' -as [type])) {
    $refs = @('System.Drawing')
    if ($PSVersionTable.PSEdition -eq 'Core') { $refs += @('System.Drawing.Primitives', 'System.Linq', 'System.Collections', 'System.Runtime.InteropServices', 'System.Drawing.Common') }
    $src = [IO.File]::ReadAllText((Join-Path $here 'ScDigitReader.cs'))
    # PowerShell 7 on Linux/macOS (tests): no screen capture or PNG there, so the GDI+ parts are left out (.raw files only)
    if ($PSVersionTable.PSEdition -eq 'Core' -and -not $IsWindows) { $src = '#define SC_NO_GDI' + [Environment]::NewLine + $src; $refs = @('System.Drawing.Primitives', 'System.Linq', 'System.Collections') }
    Add-Type -TypeDefinition $src -ReferencedAssemblies $refs
}
$sig = Get-Content -Raw -LiteralPath (Join-Path $here 'signatures.json') | ConvertFrom-Json
. (Join-Path $here 'mining-alerts.ps1')
$caps = Get-MiningReaderCaps $sig   # v1.3.0: per-ore cluster caps (clusterCap in signatures.json), same as the overlay
$bases = $caps.Bases; $maxs = $caps.Caps
$reader = New-Object ScOverlay.DigitReader -ArgumentList @((Join-Path $here 'digit-samples.txt'), $bases, $maxs)
$userSamples = ''
if ($DataDir) { $userSamples = Join-Path $DataDir 'digit-samples.user.txt' }
if ($userSamples -and (Test-Path -LiteralPath $userSamples)) { foreach ($l in [IO.File]::ReadAllLines($userSamples)) { [void]$reader.AddSampleLine($l) } }
$fx = @(0.38, 0.28, 0.24, 0.17)   # the standard scan area (Scan area = Auto)
if ($Region) { $fx = @($Region.Split(',') | ForEach-Object { [double]::Parse($_.Trim(), [Globalization.CultureInfo]::InvariantCulture) }) }
Write-Host ("Fast reader: {0} digit glyphs, {1} signature bases. Region {2}" -f $reader.SampleCount, $bases.Count, $(if ($Full) { 'whole picture' } else { ($fx -join ', ') }))
$pass = 0; $fail = 0; $times = New-Object System.Collections.Generic.List[double]
foreach ($f in @(Get-ChildItem -LiteralPath $Folder -File | Where-Object { $_.Extension -in '.png', '.raw' } | Sort-Object Name)) {
    if ($f.Extension -eq '.raw') {
        $bytes = [IO.File]::ReadAllBytes($f.FullName)
        $nl = [Array]::IndexOf($bytes, [byte]10)
        $hdr = [Text.Encoding]::ASCII.GetString($bytes, 0, $nl).Split(' ')
        $w = [int]$hdr[0]; $h = [int]$hdr[1]; $dpx = [double]::Parse($hdr[2], [Globalization.CultureInfo]::InvariantCulture)
        $n = $w * $h
        $r = New-Object byte[] $n; $g = New-Object byte[] $n; $b = New-Object byte[] $n
        [Array]::Copy($bytes, $nl + 1, $r, 0, $n); [Array]::Copy($bytes, $nl + 1 + $n, $g, 0, $n); [Array]::Copy($bytes, $nl + 1 + 2 * $n, $b, 0, $n)
    }
    else {
        $bmp = New-Object System.Drawing.Bitmap($f.FullName)
        try {
            $sh = $ScreenHeight; if ($sh -le 0) { $sh = $bmp.Height }
            $rect = New-Object System.Drawing.Rectangle(0, 0, $bmp.Width, $bmp.Height)
            if (-not $Full) { $rect = [ScOverlay.DigitReader]::RegionFromFraction($rect, $fx[0], $fx[1], $fx[2], $fx[3]) }
            $crop = $bmp.Clone($rect, 'Format24bppRgb')
            $r = $null; $g = $null; $b = $null
            [ScOverlay.DigitReader]::Channels($crop, [ref]$r, [ref]$g, [ref]$b)
            $w = $crop.Width; $h = $crop.Height; $crop.Dispose()
            $dpx = [ScOverlay.DigitReader]::DigitHeightAt1600 * $sh / 1600.0
        }
        finally { $bmp.Dispose() }
    }
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $rd = $reader.Read($w, $h, $r, $g, $b, $dpx)
    $sw.Stop(); $times.Add($sw.Elapsed.TotalMilliseconds)
    $got = ''; if ($rd -ne $null) { $got = $rd.Text }
    $exp = ''
    if ($f.BaseName -match '_(\d{4,6})$') { $d = $Matches[1]; $exp = $d.Substring(0, $d.Length - 3) + ',' + $d.Substring($d.Length - 3) }
    $state = 'read'
    if ($exp) { if ($got -eq $exp) { $state = 'PASS'; $pass++ } else { $state = 'FAIL'; $fail++ } }
    $extra = ''; if ($rd -ne $null) { $extra = ('score {0:N2} {1} {2}' -f $rd.Score, $(if ($rd.Decoded) { 'rock' } else { 'not a known rock' }), $rd.Pass) }
    Write-Host ('{0,-4} {1,-28} read "{2}"{3} {4:N1} ms  {5}' -f $state, $f.Name, $got, $(if ($exp) { ' expected "' + $exp + '"' } else { '' }), $sw.Elapsed.TotalMilliseconds, $extra)
    if ($Cut -gt 0) {
        $gl = $reader.CutGlyphs($w, $h, $r, $g, $b, $Cut, $dpx)
        if ($gl -ne $null -and $exp) {
            $digits = $exp.Replace(',', '')
            for ($i = 0; $i -lt $gl.Count -and $i -lt $digits.Length; $i++) {
                Write-Host ('   {0} {1} {2} {3} {4}' -f $digits[$i], $gl[$i].Item1, $gl[$i].Item2, (($gl[$i].Item3 | ForEach-Object { $_.ToString('x2') }) -join ''), $f.BaseName)
            }
        }
    }
}
if ($times.Count -gt 0) {
    $sorted = @($times | Sort-Object)
    Write-Host ('{0} pictures: {1} PASS, {2} FAIL. Read time: median {3:N1} ms, slowest {4:N1} ms.' -f $times.Count, $pass, $fail, $sorted[[int]($sorted.Count / 2)], $sorted[-1])
}
if ($fail -gt 0) { exit 1 }
