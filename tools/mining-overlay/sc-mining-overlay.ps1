<#
.SYNOPSIS
  Star Citizen mining signature overlay: reads the scan signature number off the screen and shows what it is
  (rock type + count) in click-through boxes under the readout that never take focus or the cursor.

.DESCRIPTION
  Read-only: screen capture + windows that cannot be activated. It never sends keyboard or mouse input
  and never touches the game process.

  v1.3.0: the Fast reader (digit matching, ported from Smart Citizen, Apache-2.0, see ScDigitReader.cs) reads the
  standard scan area of the monitor Star Citizen is on, so no setup is needed. The label is drawn as stacked boxes
  under the readout ("3 x Torite"), and scannables you tagged on the drawer's Minerals page set off your alerts.
  "My box" (Set up scan) and the Classic reader (Windows OCR) are still there as fallbacks.

  Normal run:       powershell -ExecutionPolicy Bypass -File .\sc-mining-overlay.ps1
  Draw a box:       powershell -ExecutionPolicy Bypass -File .\sc-mining-overlay.ps1 -Setup
  Other switches:   -Region x,y,w,h   -SetupImage file.png   -Test   -TestImage file.png   -Demo
  See README.md.
#>
[CmdletBinding()]
param(
    [switch]$Setup,                # drag-a-box region setup ("My box")
    [int]$Delay = 10,              # seconds to wait before the setup screenshot, so you can bring the game up
    [string]$SetupImage,           # use a saved screenshot (PNG/JPG) instead of a live capture for -Setup
    [string]$Region,               # "x,y,width,height" -> save region without the picker
    [switch]$Test,                 # capture the scan area once, print what the reader sees
    [string]$TestImage,            # read an image file (a screenshot, or a crop of the number)
    [switch]$Demo,                 # show sample labels for a few seconds each (check position/fonts/colors/alerts)
    [string]$ConfigPath,           # your settings file (merged over the shipped defaults)
    [string]$DataDir,              # folder for your settings + region.json (SC Tools passes its my-settings folder)
    [switch]$SaveDebug,            # keep debug\last-crop.png and debug\last-processed.png updated while running
    [string]$FontFamily = '',      # v1.2.5: font from SC Tools ("Match app" or the overlay's own font choice)
    [string]$FontFile = '',        # v1.2.5: the bundled font file for that font (used when it is not installed)
    [int]$FontScale = 100          # v1.2.5: text size percent (SC Tools text size for "Match app")
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
# Defaults: config.default.json if it is there (SC Tools layout), otherwise config.json (standalone layout).
$defaultsPath = Join-Path $here 'config.default.json'
if (-not (Test-Path -LiteralPath $defaultsPath)) { $defaultsPath = Join-Path $here 'config.json' }
$dataHome = $here
if ($DataDir) {
    if (-not (Test-Path -LiteralPath $DataDir)) { New-Item -ItemType Directory -Path $DataDir -Force | Out-Null }
    $dataHome = $DataDir
}
if (-not $ConfigPath) {
    if ($DataDir) { $ConfigPath = Join-Path $DataDir 'mining-overlay.config.json' } else { $ConfigPath = Join-Path $here 'config.json' }
}
$regionPath = Join-Path $dataHome 'region.json'
$tagsPath = Join-Path $dataHome 'mining-tags.json'
$debugDir = Join-Path $here 'debug'

if ([Environment]::OSVersion.Platform -ne 'Win32NT') {
    Write-Host "This tool needs Windows 10/11 (screen capture, overlay window)." -ForegroundColor Red
    Write-Host "On other systems you can still run:  pwsh -File tests/test-matching.ps1"
    exit 1
}

# WinForms needs a single-threaded apartment. Windows PowerShell 5.1 -File is STA already; relaunch if not.
if ([Threading.Thread]::CurrentThread.ApartmentState -ne 'STA') {
    $argList = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-STA', '-File', $MyInvocation.MyCommand.Path)
    foreach ($k in $PSBoundParameters.Keys) {
        $v = $PSBoundParameters[$k]
        if ($v -is [switch]) { if ($v.IsPresent) { $argList += "-$k" } } else { $argList += "-$k"; $argList += [string]$v }
    }
    & (Get-Process -Id $PID).Path @argList
    exit $LASTEXITCODE
}

. (Join-Path $here 'signature-match.ps1')
. (Join-Path $here 'mining-alerts.ps1')

# ---------------------------------------------------------------- native helpers
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
if (-not ('ScMining.Native' -as [type])) {
    $src = [System.IO.File]::ReadAllText((Join-Path $here 'ScOverlayNative.cs'))
    Add-Type -TypeDefinition $src -ReferencedAssemblies 'System.Windows.Forms', 'System.Drawing'
}
if (-not ('ScScan.LabelWindow' -as [type])) {
    Add-Type -TypeDefinition ([System.IO.File]::ReadAllText((Join-Path $here 'ScScanLabel.cs'))) -ReferencedAssemblies 'System.Windows.Forms', 'System.Drawing'
}
[void][ScMining.Native]::SetProcessDPIAware()   # so coordinates are real pixels on scaled displays

# ---------------------------------------------------------------- config
function Get-Cfg {
    param($Obj, [string]$Name, $Default)
    if ($Obj -eq $null) { return $Default }
    $v = $Obj.$Name
    if ($v -eq $null) { return $Default }
    return $v
}
$cfg = Import-MergedConfig $defaultsPath $ConfigPath
if ($script:ConfigWarning) { Write-Host $script:ConfigWarning -ForegroundColor Yellow }
$db = Import-JsonFile (Join-Path $here 'signatures.json')

$pollMs = [int](Get-Cfg $cfg 'pollMs' 250)
$opacity = [double](Get-Cfg $cfg 'opacity' 0.88)
$ocrCfg = $cfg.ocr
$ocrScale = [int](Get-Cfg $ocrCfg 'scale' 3)
$ocrThreshold = [int](Get-Cfg $ocrCfg 'threshold' 0)
$ocrBright = [bool](Get-Cfg $ocrCfg 'brightText' $true)
$ocrMargin = [int](Get-Cfg $ocrCfg 'margin' 12)
$minContrast = [int](Get-Cfg $ocrCfg 'minContrast' 40)
$minDigits = [int](Get-Cfg $ocrCfg 'minDigits' 4)
$maxDigits = [int](Get-Cfg $ocrCfg 'maxDigits' 6)
$ocrLang = [string](Get-Cfg $ocrCfg 'language' '')
$saveDebugImages = $SaveDebug.IsPresent -or [bool](Get-Cfg $cfg 'saveDebugImages' $false)

# Settings that apply while running (Settings > Save, the drawer's Minerals page): read again when the file changes.
function Read-LiveSettings {
    $script:stableReads = [math]::Max(1, [int](Get-Cfg $cfg 'stableReads' 2))
    $script:clearAfterMisses = [math]::Max(1, [int](Get-Cfg $cfg 'clearAfterMisses' 6))
    $script:holdMs = [double]$script:clearAfterMisses * $pollMs
    $script:noNumberBehavior = [string](Get-Cfg $cfg 'noNumberBehavior' 'hide')
    $script:dimOpacity = [double](Get-Cfg $cfg 'dimOpacity' 0.25)
    $script:maxResultLines = [math]::Max(1, [int](Get-Cfg $cfg 'maxResultLines' 4))
    $script:labelStyle = ([string](Get-Cfg $cfg 'labelStyle' 'stacked')).Trim().ToLowerInvariant()
    if ($script:labelStyle -ne 'panel') { $script:labelStyle = 'stacked' }
    $script:labelPosition = ([string](Get-Cfg $cfg 'labelPosition' 'readout')).Trim().ToLowerInvariant()
    if ($script:labelPosition -ne 'fixed') { $script:labelPosition = 'readout' }
    $script:labelSize = [string](Get-Cfg $cfg 'labelSize' 'medium')
    $script:labelGap = [int](Get-Cfg $cfg 'labelGap' 10)
    $script:alerts = Get-MiningAlertSettings $cfg
    $script:alertSoundPath = $null
    if ($script:alerts.Sound) { $script:alertSoundPath = Resolve-MiningSoundPath $script:alerts.SoundFile $dataHome $here }
}
Read-LiveSettings
$script:tags = @(Read-MiningTags $tagsPath)

# v1.3.0: "Fast" reader (digit matching in C#, ported from Smart Citizen; see ScDigitReader.cs) or "Classic"
# (Windows OCR). Set up after the settings are loaded (the 1.3.0 prototype read them too early).
$readerMode = ([string](Get-Cfg $cfg 'reader' 'fast')).Trim().ToLowerInvariant()
if ($readerMode -ne 'classic') { $readerMode = 'fast' }
$script:digitReader = $null
if ($readerMode -eq 'fast') {
    try {
        if (-not ('ScOverlay.DigitReader' -as [type])) {
            Add-Type -TypeDefinition ([System.IO.File]::ReadAllText((Join-Path $here 'ScDigitReader.cs'))) -ReferencedAssemblies 'System.Drawing', 'System.Core'
        }
        $caps = Get-MiningReaderCaps $db   # per-ore cluster caps (clusterCap in signatures.json)
        $script:digitReader = New-Object ScOverlay.DigitReader -ArgumentList @((Join-Path $here 'digit-samples.txt'), $caps.Bases, $caps.Caps)
        $userSamples = Join-Path $dataHome 'digit-samples.user.txt'   # your own glyphs (calibrate-reader.bat -Cut)
        if (Test-Path -LiteralPath $userSamples) { foreach ($l in [System.IO.File]::ReadAllLines($userSamples)) { [void]$script:digitReader.AddSampleLine($l) } }
        Write-Host ("Reader: Fast (digit matching, {0} glyphs). If it misreads in your ship, set Reader to Classic (Windows OCR) or send screenshots for calibrating." -f $script:digitReader.SampleCount) -ForegroundColor Cyan
    }
    catch {
        Write-Host ("Fast reader could not start ({0}); using Classic (Windows OCR)." -f $_.Exception.Message) -ForegroundColor Yellow
        $readerMode = 'classic'; $script:digitReader = $null
    }
}
# Where to read: 'auto' = the standard scan area of the monitor Star Citizen is on (found again while running),
# 'fraction' = the standard area of the monitor chosen in Settings, 'box' = the box you drew in Set up scan ("My box",
# padded a little for the Fast reader). The standard area 0.38, 0.28, 0.24, 0.17 reaches down to 45% of the screen,
# where the readout sits at the widest field of view. Classic (Windows OCR) always reads your box.
$scanArea = ([string](Get-Cfg $cfg 'scanArea' 'auto')).Trim().ToLowerInvariant()
if ($scanArea -notin @('auto', 'fraction', 'box')) { $scanArea = 'auto' }
if ($readerMode -eq 'classic') { $scanArea = 'box' }
$scanFraction = @(0.38, 0.28, 0.24, 0.17)
try { $sfv = @(Get-Cfg $cfg 'scanFraction' $null); if ($sfv.Count -eq 4) { $scanFraction = @($sfv | ForEach-Object { [double]$_ }) } } catch { }
$boxPad = [double](Get-Cfg $cfg 'boxPadding' 0.25)

function ConvertTo-Color {
    param([string]$Hex, [string]$Fallback)
    try { return [System.Drawing.ColorTranslator]::FromHtml($Hex) } catch { return [System.Drawing.ColorTranslator]::FromHtml($Fallback) }
}

function Resolve-Font {
    $installed = @{}
    $fc = New-Object System.Drawing.Text.InstalledFontCollection
    foreach ($f in $fc.Families) { $installed[$f.Name.ToLowerInvariant()] = $f.Name }
    # v1.2.5: the font SC Tools asks for first; a bundled font file is added for this program only when needed
    if ($FontFamily) {
        if ($installed.ContainsKey($FontFamily.ToLowerInvariant())) { return $installed[$FontFamily.ToLowerInvariant()] }
        if ($FontFile -and (Test-Path -LiteralPath $FontFile)) {
            try {
                Add-Type -Namespace ScFontLoad -Name Gdi -MemberDefinition '[DllImport("gdi32.dll", CharSet = CharSet.Unicode)] public static extern int AddFontResourceEx(string name, uint fl, IntPtr res);' -ErrorAction Stop
                [void][ScFontLoad.Gdi]::AddFontResourceEx($FontFile, [uint32]0x10, [IntPtr]::Zero)
                $fc2 = New-Object System.Drawing.Text.InstalledFontCollection
                foreach ($f in $fc2.Families) { if ($f.Name -ieq $FontFamily) { return $f.Name } }
            } catch { }
        }
    }
    $wanted = @([string](Get-Cfg $cfg 'fontFamily' 'OpenDyslexic')) + @($cfg.fontFallbacks) + @('Verdana', 'Arial')
    foreach ($w in $wanted) {
        if ($w -and $installed.ContainsKey($w.ToLowerInvariant())) { return $installed[$w.ToLowerInvariant()] }
    }
    return 'Arial'
}

function Get-ScreenBounds {
    param([int]$Index)
    $screens = [System.Windows.Forms.Screen]::AllScreens
    # v1.2.4: a monitor that is not connected any more -> the primary monitor
    if ($Index -lt 0 -or $Index -ge $screens.Length) { return [System.Windows.Forms.Screen]::PrimaryScreen.Bounds }
    return $screens[$Index].Bounds
}

function Get-GameScreenBounds {
    # v1.3.0: the monitor Star Citizen's window is on (Auto). $null when the game is not running.
    param([string]$ProcessName)
    try {
        foreach ($p in @(Get-Process -Name $ProcessName -ErrorAction SilentlyContinue)) {
            if ($p.MainWindowHandle -ne [IntPtr]::Zero) { return [System.Windows.Forms.Screen]::FromHandle($p.MainWindowHandle).Bounds }
        }
    } catch { }
    return $null
}

function Save-Region {
    param([System.Drawing.Rectangle]$Rect)
    $o = [ordered]@{ x = $Rect.X; y = $Rect.Y; width = $Rect.Width; height = $Rect.Height }
    $json = ($o | ConvertTo-Json)
    [System.IO.File]::WriteAllText($regionPath, $json, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host ("Saved region {0},{1} {2}x{3} to {4}" -f $Rect.X, $Rect.Y, $Rect.Width, $Rect.Height, $regionPath) -ForegroundColor Green
}

function Get-SavedRegion {
    if (-not (Test-Path $regionPath)) { return $null }
    $r = Import-JsonFile $regionPath
    if ($r.width -lt 8 -or $r.height -lt 8) { return $null }
    return (New-Object System.Drawing.Rectangle ([int]$r.x), ([int]$r.y), ([int]$r.width), ([int]$r.height))
}

# ---------------------------------------------------------------- Windows OCR (offline, built in)
$script:ocrEngine = $null
function Initialize-Ocr {
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    $null = [Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType = WindowsRuntime]
    $null = [Windows.Foundation.IAsyncOperation`1, Windows.Foundation, ContentType = WindowsRuntime]
    $null = [Windows.Graphics.Imaging.BitmapDecoder, Windows.Graphics, ContentType = WindowsRuntime]
    $null = [Windows.Graphics.Imaging.SoftwareBitmap, Windows.Graphics, ContentType = WindowsRuntime]
    $null = [Windows.Globalization.Language, Windows.Globalization, ContentType = WindowsRuntime]

    $script:asTask = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
            $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
        })[0]

    $engine = $null
    if ($ocrLang) {
        $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage((New-Object Windows.Globalization.Language $ocrLang))
    }
    if ($engine -eq $null) { $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages() }
    if ($engine -eq $null) { $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage((New-Object Windows.Globalization.Language 'en-US')) }
    if ($engine -eq $null) {
        throw "Windows OCR has no language available. Install one: Settings > Time & language > Language & region > add English (United States) and tick 'Optical character recognition' (see README troubleshooting)."
    }
    $script:ocrEngine = $engine
}

function Wait-WinRt {
    param($Operation, [Type]$ResultType)
    $task = $script:asTask.MakeGenericMethod($ResultType).Invoke($null, @($Operation))
    [void]$task.Wait(-1)
    return $task.Result
}

# Returns the raw OCR text for an (already preprocessed) bitmap.
function Invoke-Ocr {
    param([System.Drawing.Bitmap]$Bitmap)
    $ms = New-Object System.IO.MemoryStream
    $ras = $null; $sb = $null
    try {
        $Bitmap.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $ms.Position = 0
        $ras = [System.IO.WindowsRuntimeStreamExtensions]::AsRandomAccessStream($ms)
        $decoder = Wait-WinRt ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($ras)) ([Windows.Graphics.Imaging.BitmapDecoder])
        $sb = Wait-WinRt ($decoder.GetSoftwareBitmapAsync([Windows.Graphics.Imaging.BitmapPixelFormat]::Bgra8, [Windows.Graphics.Imaging.BitmapAlphaMode]::Premultiplied)) ([Windows.Graphics.Imaging.SoftwareBitmap])
        $res = Wait-WinRt ($script:ocrEngine.RecognizeAsync($sb)) ([Windows.Media.Ocr.OcrResult])
        return [string]$res.Text
    }
    finally {
        if ($sb -ne $null) { try { $sb.Dispose() } catch { } }
        if ($ras -ne $null) { try { $ras.Dispose() } catch { } }
        $ms.Dispose()
    }
}

# crop (raw) -> number or $null. Also returns the OCR text for diagnostics.
function Read-SignatureFromBitmap {
    param([System.Drawing.Bitmap]$Crop, [switch]$Force)
    $result = [pscustomobject]@{ Number = $null; Text = ''; Contrast = 0; Skipped = $false }
    $result.Contrast = [ScMining.ImageUtil]::Contrast($Crop)
    if (-not $Force -and $result.Contrast -lt $minContrast) { $result.Skipped = $true; return $result }
    $scale = $ocrScale
    $maxDim = [int][Windows.Media.Ocr.OcrEngine]::MaxImageDimension
    while ($scale -gt 1 -and ((([Math]::Max($Crop.Width, $Crop.Height)) * $scale) + (2 * $ocrMargin)) -gt $maxDim) { $scale-- }
    $proc = [ScMining.ImageUtil]::Preprocess($Crop, $scale, $ocrThreshold, $ocrBright, $ocrMargin)
    try {
        if ($saveDebugImages -or $Force) {
            if (-not (Test-Path $debugDir)) { New-Item -ItemType Directory -Path $debugDir | Out-Null }
            $Crop.Save((Join-Path $debugDir 'last-crop.png'), [System.Drawing.Imaging.ImageFormat]::Png)
            $proc.Save((Join-Path $debugDir 'last-processed.png'), [System.Drawing.Imaging.ImageFormat]::Png)
        }
        $result.Text = (Invoke-Ocr $proc)
    }
    finally { $proc.Dispose() }
    $result.Number = Convert-OcrTextToNumber -Text $result.Text -MinDigits $minDigits -MaxDigits $maxDigits
    return $result
}

# Classic reader: crop (raw) -> number or $null. Also returns the OCR text for diagnostics.
function Read-SignatureFromBitmap {
    param([System.Drawing.Bitmap]$Crop, [switch]$Force)
    $result = [pscustomobject]@{ Number = $null; Text = ''; Contrast = 0; Skipped = $false; Box = $null }
    $result.Contrast = [ScMining.ImageUtil]::Contrast($Crop)
    if (-not $Force -and $result.Contrast -lt $minContrast) { $result.Skipped = $true; return $result }
    $scale = $ocrScale
    $maxDim = [int][Windows.Media.Ocr.OcrEngine]::MaxImageDimension
    while ($scale -gt 1 -and ((([Math]::Max($Crop.Width, $Crop.Height)) * $scale) + (2 * $ocrMargin)) -gt $maxDim) { $scale-- }
    $proc = [ScMining.ImageUtil]::Preprocess($Crop, $scale, $ocrThreshold, $ocrBright, $ocrMargin)
    try {
        if ($saveDebugImages -or $Force) {
            if (-not (Test-Path $debugDir)) { New-Item -ItemType Directory -Path $debugDir | Out-Null }
            $Crop.Save((Join-Path $debugDir 'last-crop.png'), [System.Drawing.Imaging.ImageFormat]::Png)
            $proc.Save((Join-Path $debugDir 'last-processed.png'), [System.Drawing.Imaging.ImageFormat]::Png)
        }
        $result.Text = (Invoke-Ocr $proc)
    }
    finally { $proc.Dispose() }
    $result.Number = Convert-OcrTextToNumber -Text $result.Text -MinDigits $minDigits -MaxDigits $maxDigits
    return $result
}

# Either reader: { Number; Box (digits, in capture pixels, Fast reader only); Text }
function Read-Signature {
    param([System.Drawing.Bitmap]$Crop)
    if ($script:digitReader -ne $null) {
        $rd = $script:digitReader.Read($Crop, $script:digitPx)
        if ($rd -eq $null) { return [pscustomobject]@{ Number = $null; Box = $null; Text = '' } }
        return [pscustomobject]@{ Number = [int64]$rd.Value; Box = $rd.Box; Text = $rd.Text }
    }
    $r = Read-SignatureFromBitmap -Crop $Crop
    return [pscustomobject]@{ Number = $r.Number; Box = $null; Text = $r.Text }
}

function Show-MatchReport {
    param([int64]$Value)
    $m = Find-SignatureFuzzy -Value $Value -Database $db -EnabledCategories $cfg.enabledCategories
    foreach ($e in (Format-ScanLabelEntries -Value $Value -MatchList $m -MaxEntries 10 -Tags $script:tags)) { Write-Host ("   " + $e.Text + $(if ($e.Tagged) { '   <- tagged' } else { '' })) }
}

function Test-RegionRead {
    param([System.Drawing.Bitmap]$Crop)
    if ($script:digitReader -ne $null) {
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $rd = $script:digitReader.Read($Crop, $script:digitPx)
        $sw.Stop()
        if ($rd -eq $null) { Write-Host ("Fast reader: no signature found ({0:N1} ms). Check the scan area (Settings), or Reader = Classic." -f $sw.Elapsed.TotalMilliseconds) -ForegroundColor Yellow }
        else {
            Write-Host ("Fast reader read {0} (score {1:N2}, {2}) in {3:N1} ms" -f $rd.Text, $rd.Score, $(if ($rd.Decoded) { 'a known rock' } else { 'not a known rock' }), $sw.Elapsed.TotalMilliseconds) -ForegroundColor Green
            Show-MatchReport ([int64]$rd.Value)
        }
        return
    }
    Initialize-Ocr
    $r = Read-SignatureFromBitmap -Crop $Crop -Force
    Write-Host ("Contrast in region: {0} (needs >= {1} to be OCR'd while running)" -f $r.Contrast, $minContrast)
    Write-Host ("OCR text: '{0}'" -f ($r.Text -replace "[\r\n]+", ' | '))
    if ($r.Number -ne $null) {
        Write-Host ("Number read: {0}" -f $r.Number) -ForegroundColor Green
        Show-MatchReport $r.Number
    }
    else {
        Write-Host "No signature number found. Look at debug\last-crop.png and debug\last-processed.png (see README troubleshooting)." -ForegroundColor Yellow
    }
}

# ---------------------------------------------------------------- the label
$script:labelFont = Resolve-Font
Write-Host ("Overlay font: {0}" -f $script:labelFont)

function New-PanelOverlay {
    # The 1.2 look: one panel of lines at a fixed spot (Label style = Panel).
    $bg = ConvertTo-Color (Get-Cfg $cfg 'backgroundColor' '#101418') '#101418'
    $bd = ConvertTo-Color (Get-Cfg $cfg 'borderColor' '#3A4450') '#3A4450'
    $o = New-Object ScMining.OverlayWindow($script:labelFont, [single]([double](Get-Cfg $cfg 'fontSize' 28) * [math]::Max(50, [math]::Min(200, $FontScale)) / 100.0), $bg, $bd, [int](Get-Cfg $cfg 'padding' 12), $opacity)
    $o.Prepare()
    return $o
}

function ConvertTo-OverlayLines {
    param($Lines, [bool]$Tagged)
    $list = New-Object 'System.Collections.Generic.List[ScMining.OverlayLine]'
    $cText = ConvertTo-Color (Get-Cfg $cfg 'textColor' '#FFFFFF') '#FFFFFF'
    $cHi = ConvertTo-Color (Get-Cfg $cfg 'highlightColor' '#7CFC9A') '#7CFC9A'
    $cAlt = ConvertTo-Color (Get-Cfg $cfg 'altColor' '#D0D0D0') '#D0D0D0'
    $cUnk = ConvertTo-Color (Get-Cfg $cfg 'unknownColor' '#FFB347') '#FFB347'
    if ($Tagged -and $script:alerts.Color) { $cHi = ConvertTo-Color $script:alerts.TextColor '#7CFC9A' }
    $big = 1.0; if ($Tagged -and $script:alerts.Bigger) { $big = [double]$script:alerts.BiggerScale }
    foreach ($l in $Lines) {
        switch ($l.Kind) {
            'primary' { $list.Add((New-Object ScMining.OverlayLine($l.Text, $cHi, [single]$big, $true))) }
            'unknown' { $list.Add((New-Object ScMining.OverlayLine($l.Text, $cUnk, 1.0, $true))) }
            'alt' { $list.Add((New-Object ScMining.OverlayLine($l.Text, $cAlt, 0.7, $false))) }
            default { $list.Add((New-Object ScMining.OverlayLine($l.Text, $cText, 0.6, $false))) }
        }
    }
    return , $list
}

function Get-LabelStyleObject {
    param([System.Drawing.Rectangle]$Screen)
    $s = New-Object ScScan.LabelStyle
    $s.FontFamily = $script:labelFont
    $s.FontPx = [single](Get-ScanLabelPx $script:labelSize $Screen.Height $FontScale)
    $s.Box = ConvertTo-Color (Get-Cfg $cfg 'labelBoxColor' '#101418') '#101418'
    $s.BoxAlpha = [int][math]::Round(255 * [math]::Max(0.2, [math]::Min(1.0, [double](Get-Cfg $cfg 'labelBoxOpacity' 0.8))))
    $s.Outline = ConvertTo-Color (Get-Cfg $cfg 'labelOutlineColor' '#D9B44A') '#D9B44A'
    $s.Text = ConvertTo-Color (Get-Cfg $cfg 'labelTextColor' '#FFFFFF') '#FFFFFF'
    $s.Glow = $script:alerts.Glow; $s.Flash = $script:alerts.Flash; $s.ColorText = $script:alerts.Color; $s.Bigger = $script:alerts.Bigger
    $s.AlertColor = ConvertTo-Color $script:alerts.TextColor '#7CFC9A'
    $s.BiggerScale = [single]$script:alerts.BiggerScale
    return $s
}

function ConvertTo-LabelEntryList {
    param($Entries)
    $list = New-Object 'System.Collections.Generic.List[ScScan.LabelEntry]'
    foreach ($e in @($Entries)) { $list.Add((New-Object ScScan.LabelEntry([string]$e.Text, [bool]$e.Tagged))) }
    return , $list
}

$script:panel = $null
$script:label = $null
function Initialize-LabelWindows {
    if ($script:labelStyle -eq 'panel') {
        if ($script:panel -eq $null) { $script:panel = New-PanelOverlay }
    }
    elseif ($script:label -eq $null) {
        $script:label = New-Object ScScan.LabelWindow
        $script:label.CreateControl()
        [void]$script:label.Handle
        $script:label.SetCaptureExcluded($true)
    }
}

function Hide-Label {
    if ($script:label -ne $null) { $script:label.HideLabel() }
    if ($script:panel -ne $null) {
        if ($script:noNumberBehavior -eq 'dim') { $script:panel.SetOpacity($script:dimOpacity) } else { $script:panel.HideNoActivate() }
    }
}

# Draws the label for a number. $Anchor: the digits on screen (X, Y, Width, Height) or $null (fixed spot).
# Returns $true when a tagged scannable is in it.
function Show-Label {
    param([int64]$Value, $Anchor, [System.Drawing.Rectangle]$Screen, [switch]$MoveOnly)
    $m = Find-SignatureFuzzy -Value $Value -Database $db -EnabledCategories $cfg.enabledCategories
    $entries = @(Format-ScanLabelEntries -Value $Value -MatchList $m -MaxEntries $script:maxResultLines -Tags $script:tags)
    $anyTagged = @($entries | Where-Object { $_.Tagged }).Count -gt 0
    Initialize-LabelWindows
    if ($script:labelStyle -eq 'panel') {
        $lines = Format-OverlayLines -Value $Value -MatchList $m -MaxResultLines $script:maxResultLines
        $script:panel.SetLines((ConvertTo-OverlayLines $lines $anyTagged))
        $script:panel.Place($Screen, [string](Get-Cfg $cfg 'anchor' 'top-right'), [int](Get-Cfg $cfg 'offsetX' 30), [int](Get-Cfg $cfg 'offsetY' 200))
        $script:panel.SetOpacity($opacity)
        $script:panel.ShowNoActivate()
        return $anyTagged
    }
    $style = Get-LabelStyleObject $Screen
    $list = ConvertTo-LabelEntryList $entries
    if ($Anchor -ne $null -and $script:labelPosition -eq 'readout') {
        $a = Get-ScanLabelAnchor $Anchor $script:labelGap
        $script:label.ShowCentered($style, $list, $a.CenterX, $a.Top, $Screen, $opacity)
    }
    else {
        $script:label.ShowAnchored($style, $list, $Screen, [string](Get-Cfg $cfg 'anchor' 'top-right'), [int](Get-Cfg $cfg 'offsetX' 30), [int](Get-Cfg $cfg 'offsetY' 200), $opacity)
    }
    return $anyTagged
}

function Invoke-Alert {
    # The flash and the sound (glow, colour and bigger text are part of the drawing already).
    if ($script:label -ne $null -and $script:alerts.Flash) { $script:label.StartFlash(3) }
    if ($script:alerts.Sound) {
        if ($script:alertSoundPath) { [void][ScScan.AlertSound]::Play($script:alertSoundPath, $script:alerts.Volume) }
        elseif (-not ([string]$script:alerts.SoundFile -match '^(none|off)$')) { [System.Media.SystemSounds]::Asterisk.Play() }
    }
}

# ---------------------------------------------------------------- modes
if ($Region) {
    $p = @($Region -split '[,\s]+' | Where-Object { $_ -ne '' } | ForEach-Object { [int]$_ })
    if ($p.Count -ne 4) { throw "-Region needs four numbers: x,y,width,height" }
    Save-Region (New-Object System.Drawing.Rectangle $p[0], $p[1], $p[2], $p[3])
    exit 0
}

$gameName = [string](Get-Cfg $cfg 'gameProcessName' 'StarCitizen')
$settingsMonitor = Get-ScreenBounds ([int](Get-Cfg $cfg 'monitor' 0))
$script:digitPx = 11.0 * $settingsMonitor.Height / 1600.0

if ($TestImage) {
    $img = [System.Drawing.Bitmap]::FromFile((Resolve-Path $TestImage).Path)
    try {
        $rect = New-Object System.Drawing.Rectangle 0, 0, $img.Width, $img.Height
        # a full screenshot: read its standard scan area, like the overlay does
        if ($script:digitReader -ne $null -and $img.Height -ge 600) { $script:digitPx = 11.0 * $img.Height / 1600.0; $rect = [ScOverlay.DigitReader]::RegionFromFraction($rect, $scanFraction[0], $scanFraction[1], $scanFraction[2], $scanFraction[3]) }
        $crop = [ScMining.ImageUtil]::Crop($img, $rect)
    }
    finally { $img.Dispose() }
    Test-RegionRead $crop
    exit 0
}

if ($Setup) {
    $bounds = $settingsMonitor
    if ($SetupImage) {
        $loaded = [System.Drawing.Bitmap]::FromFile((Resolve-Path $SetupImage).Path)
        $shot = [ScMining.ImageUtil]::Crop($loaded, (New-Object System.Drawing.Rectangle 0, 0, $loaded.Width, $loaded.Height))
        $loaded.Dispose()
        if ($shot.Width -ne $bounds.Width -or $shot.Height -ne $bounds.Height) {
            Write-Host ("Warning: screenshot is {0}x{1} but the screen is {2}x{3}. The saved region only lines up if they match." -f $shot.Width, $shot.Height, $bounds.Width, $bounds.Height) -ForegroundColor Yellow
        }
    }
    else {
        Write-Host "Setup: get Star Citizen (Borderless Windowed) onto the screen with a scan signature number showing."
        Write-Host "Taking a screenshot in $Delay seconds. This is the only time you need to switch windows." -ForegroundColor Cyan
        for ($i = $Delay; $i -gt 0; $i--) { Write-Host -NoNewline "$i.. "; Start-Sleep -Seconds 1 }
        Write-Host ""
        $shot = [ScMining.ImageUtil]::Capture($bounds.X, $bounds.Y, $bounds.Width, $bounds.Height)
    }
    $picker = New-Object ScMining.RegionPicker($shot, $bounds)
    [void]$picker.ShowDialog()
    if (-not $picker.Accepted) { Write-Host "Setup cancelled; nothing saved."; exit 0 }
    $rect = $picker.Result
    Save-Region $rect
    $local = New-Object System.Drawing.Rectangle ($rect.X - $bounds.X), ($rect.Y - $bounds.Y), $rect.Width, $rect.Height
    $crop = [ScMining.ImageUtil]::Crop($shot, $local)
    Write-Host "Checking what the reader sees in that box (from the screenshot)..."
    Test-RegionRead $crop
    Write-Host "Setup done. To use this box, set Scan area to 'My box' in Settings (Classic always uses it)." -ForegroundColor Green
    exit 0
}

if ($Demo) {
    $samples = @(6340, 14280, 21350, 6341, 12000)
    $dScreen = Get-GameScreenBounds $gameName; if ($dScreen -eq $null) { $dScreen = $settingsMonitor }
    $dRegion = [ScOverlay.DigitReader]::RegionFromFraction($dScreen, $scanFraction[0], $scanFraction[1], $scanFraction[2], $scanFraction[3])
    $dh = [int][math]::Round(11.0 * $dScreen.Height / 1600.0)
    $fake = New-Object System.Drawing.Rectangle ($dRegion.X + [int]($dRegion.Width * 0.4)), ($dRegion.Y + [int]($dRegion.Height * 0.4)), ($dh * 4), $dh
    Write-Host "Demo: showing sample labels for a few seconds each, where the scan readout usually is. They should NOT take focus: keep typing in another window to check."
    foreach ($v in $samples) {
        if (Show-Label $v $fake $dScreen) { Invoke-Alert }
        $end = (Get-Date).AddSeconds(3)
        while ((Get-Date) -lt $end) { [System.Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 30 }
    }
    Hide-Label
    if ($script:label -ne $null) { $script:label.Close() }
    if ($script:panel -ne $null) { $script:panel.Close() }
    exit 0
}

$savedRegion = Get-SavedRegion
if ($scanArea -eq 'box' -and $savedRegion -eq $null) {
    Write-Host "Scan area is 'My box' (or the reader is Classic) but no box is saved yet. Draw one first:" -ForegroundColor Yellow
    Write-Host "  powershell -ExecutionPolicy Bypass -File .\sc-mining-overlay.ps1 -Setup"
    Write-Host "  (or set Scan area back to Auto in Settings: the Fast reader needs no box)"
    exit 1
}
if ($readerMode -eq 'classic') { Initialize-Ocr }

# The area to read, and the monitor it is on. Auto follows the game's monitor (checked again every few seconds).
function Get-ScanTarget {
    $screen = $settingsMonitor
    if ($scanArea -eq 'auto') { $g = Get-GameScreenBounds $gameName; if ($g -ne $null) { $screen = $g } }
    if ($scanArea -eq 'box') {
        $r = $savedRegion
        $screen = [System.Windows.Forms.Screen]::FromRectangle($r).Bounds
        if ($script:digitReader -ne $null) {
            $px = [int]($r.Width * $boxPad); $py = [int]($r.Height * $boxPad)
            $r = [System.Drawing.Rectangle]::Intersect((New-Object System.Drawing.Rectangle ($r.X - $px), ($r.Y - $py), ($r.Width + 2 * $px), ($r.Height + 2 * $py)), $screen)
        }
    }
    else { $r = [ScOverlay.DigitReader]::RegionFromFraction($screen, $scanFraction[0], $scanFraction[1], $scanFraction[2], $scanFraction[3]) }
    return [pscustomobject]@{ Region = $r; Screen = $screen }
}
$target = Get-ScanTarget
$script:digitPx = 11.0 * $target.Screen.Height / 1600.0
$scanRegion = $target.Region

if ($Test) {
    $crop = [ScMining.ImageUtil]::Capture($scanRegion.X, $scanRegion.Y, $scanRegion.Width, $scanRegion.Height)
    Test-RegionRead $crop
    exit 0
}

# ---------------------------------------------------------------- main loop
$areaText = @{ auto = 'Auto (the standard scan area of the game''s monitor)'; fraction = 'Standard (the scan area of the chosen monitor)'; box = 'My box' }[$scanArea]
Write-Host ("Reading {0}: {1},{2} {3}x{4} every {5} ms. Close this window or press Ctrl+C to stop." -f $areaText, $scanRegion.X, $scanRegion.Y, $scanRegion.Width, $scanRegion.Height, $pollMs) -ForegroundColor Green
Write-Host ("Tagged on the Minerals page: {0}" -f $(if ($script:tags.Count -gt 0) { $script:tags -join ', ' } else { 'nothing' }))
$exitWhenGameCloses = [bool](Get-Cfg $cfg 'exitWhenGameCloses' $true)
if ($exitWhenGameCloses) { Write-Host "Will exit by itself when $gameName.exe closes (set exitWhenGameCloses=false in config.json to disable)." }

$state = New-ScanLabelState
$lastHash = $null; $lastRead = $null
$lastErr = ''; $gameSeen = $false
$clock = [Diagnostics.Stopwatch]::StartNew()
$nextPoll = 0.0; $nextTop = 3000.0; $nextGameCheck = 0.0; $nextReload = 1000.0; $nextTarget = 5000.0
function Get-FileStamp { param([string]$Path); if (Test-Path -LiteralPath $Path) { return (Get-Item -LiteralPath $Path).LastWriteTimeUtc.Ticks }; return 0 }
$cfgStamp = Get-FileStamp $ConfigPath; $tagStamp = Get-FileStamp $tagsPath

Initialize-LabelWindows
if ($script:labelStyle -eq 'panel' -and $script:noNumberBehavior -eq 'dim') {
    $script:panel.SetLines((ConvertTo-OverlayLines @([pscustomobject]@{ Kind = 'raw'; Text = 'Mining overlay: waiting for a scan' }) $false))
    $script:panel.Place($target.Screen, [string](Get-Cfg $cfg 'anchor' 'top-right'), [int](Get-Cfg $cfg 'offsetX' 30), [int](Get-Cfg $cfg 'offsetY' 200))
    $script:panel.SetOpacity($script:dimOpacity); $script:panel.ShowNoActivate()
}

try {
    while ($true) {
        [System.Windows.Forms.Application]::DoEvents()
        $now = $clock.Elapsed.TotalMilliseconds

        if ($now -ge $nextTop) {
            if ($script:label -ne $null) { $script:label.ReassertTopmost() }
            if ($script:panel -ne $null) { $script:panel.ReassertTopmost() }
            $nextTop = $now + 3000
        }

        if ($exitWhenGameCloses -and $now -ge $nextGameCheck) {
            $nextGameCheck = $now + 5000
            $running = @(Get-Process -Name $gameName -ErrorAction SilentlyContinue).Count -gt 0
            if ($running) { $gameSeen = $true }
            elseif ($gameSeen) { Write-Host "$gameName closed. Exiting."; break }
        }

        if ($scanArea -eq 'auto' -and $now -ge $nextTarget) {
            # the game moved to another monitor: read there
            $nextTarget = $now + 5000
            $t2 = Get-ScanTarget
            if ($t2.Region -ne $scanRegion) {
                $target = $t2; $scanRegion = $t2.Region; $script:digitPx = 11.0 * $t2.Screen.Height / 1600.0
                $lastHash = $null
                Write-Host ("Star Citizen is on another monitor now: reading {0},{1} {2}x{3}" -f $scanRegion.X, $scanRegion.Y, $scanRegion.Width, $scanRegion.Height) -ForegroundColor Cyan
            }
        }

        if ($now -ge $nextReload) {
            # alert, label and tag changes apply while running (reader, scan area and fonts need a restart)
            $nextReload = $now + 1000
            $cs = Get-FileStamp $ConfigPath; $ts = Get-FileStamp $tagsPath
            if ($cs -ne $cfgStamp -or $ts -ne $tagStamp) {
                $cfgStamp = $cs; $tagStamp = $ts
                try {
                    $cfg = Import-MergedConfig $defaultsPath $ConfigPath
                    $oldStyle = $script:labelStyle
                    Read-LiveSettings
                    $script:tags = @(Read-MiningTags $tagsPath)
                    if ($oldStyle -ne $script:labelStyle) { Hide-Label; Initialize-LabelWindows }
                    if ($state.Shown -ne $null) { [void](Show-Label $state.Shown $state.Anchor $target.Screen) }
                    Write-Host ("[{0}] settings reloaded. Tagged: {1}" -f (Get-Date -Format 'HH:mm:ss'), $(if ($script:tags.Count -gt 0) { $script:tags -join ', ' } else { 'nothing' })) -ForegroundColor DarkCyan
                }
                catch { Write-Host ("Could not reload settings: {0}" -f $_.Exception.Message) -ForegroundColor Yellow }
            }
        }

        if ($now -ge $nextPoll) {
            $nextPoll = $now + $pollMs
            try {
                $crop = [ScMining.ImageUtil]::Capture($scanRegion.X, $scanRegion.Y, $scanRegion.Width, $scanRegion.Height)
                try {
                    $hash = [ScMining.ImageUtil]::Hash($crop)
                    if ($lastHash -ne $null -and $hash -eq $lastHash) { $read = $lastRead }
                    else {
                        $read = Read-Signature $crop
                        $lastHash = $hash; $lastRead = $read
                        if ($saveDebugImages -and $script:digitReader -ne $null) {
                            if (-not (Test-Path $debugDir)) { New-Item -ItemType Directory -Path $debugDir | Out-Null }
                            $crop.Save((Join-Path $debugDir 'last-crop.png'), [System.Drawing.Imaging.ImageFormat]::Png)
                        }
                    }
                }
                finally { $crop.Dispose() }

                $box = $null
                if ($read.Number -ne $null -and $read.Box -ne $null) {
                    $box = [pscustomobject]@{ X = $scanRegion.X + $read.Box.X; Y = $scanRegion.Y + $read.Box.Y; Width = $read.Box.Width; Height = $read.Box.Height }
                }
                $step = Step-ScanLabel $state $read.Number $box $now $script:stableReads $script:holdMs
                if ($step.Hide) { Hide-Label }
                if ($step.Show) {
                    $tagged = Show-Label $state.Shown $state.Anchor $target.Screen
                    $cool = 1000.0 * [double]$script:alerts.CooldownSeconds
                    if (Test-ScanAlert $state $state.Shown $tagged $now $cool) { Invoke-Alert }
                }
                elseif ($step.Move -and $script:labelPosition -eq 'readout' -and $script:labelStyle -eq 'stacked') { [void](Show-Label $state.Shown $state.Anchor $target.Screen) }
                if ($step.Confirm) { $nextPoll = $now + 60 }   # read again right away to confirm a new number
                $lastErr = ''
            }
            catch {
                if ($lastErr -ne $_.Exception.Message) {
                    $lastErr = $_.Exception.Message
                    Write-Host ("[{0}] poll error: {1}" -f (Get-Date -Format 'HH:mm:ss'), $lastErr) -ForegroundColor Yellow
                }
            }
        }
        Start-Sleep -Milliseconds 15
    }
}
finally {
    if ($script:label -ne $null) { $script:label.Close() }
    if ($script:panel -ne $null) { $script:panel.Close() }
    [ScScan.AlertSound]::Stop()
}
