<#
.SYNOPSIS
  Star Citizen refinery work-order timer: press a hotkey at the refinery terminal and it reads the
  processing time + station name (Windows OCR), then counts the job down in a click-through panel
  that never takes focus or the cursor.

.DESCRIPTION
  Read-only: screen capture + a window that cannot be activated + reading key state (GetAsyncKeyState). It never sends keyboard
  or mouse input and never touches the game process. Only the manual-entry and job-manager windows take
  focus, and only after you press their hotkey.

  Normal run:   double-click start-timer.bat  (or: powershell -ExecutionPolicy Bypass -File .\sc-refinery-timer.ps1)
  Check a screenshot:  drag a screenshot onto test-screenshot.bat  (or: -TestImage shot.png)
  Look at the panel:   -Demo
  See README.md.
#>
[CmdletBinding()]
param(
    [string]$TestImage,            # run the terminal reader on a screenshot file and print what it finds
    [switch]$Demo,                 # show sample jobs in the panel for ~15 seconds (nothing is saved)
    [string]$ConfigPath,           # your settings file (merged over the shipped defaults)
    [string]$DataDir,              # folder for your settings + jobs (SC Tools passes its my-settings folder)
    [string]$FontFamily = '',      # v1.2.5: font from SC Tools ("Match app" or the panel's own font choice)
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
    if ($DataDir) { $ConfigPath = Join-Path $DataDir 'refinery-timer.config.json' } else { $ConfigPath = Join-Path $here 'config.json' }
}
$jobsPath = Join-Path $dataHome 'refinery-jobs.json'
$debugDir = Join-Path $here 'debug'

if ([Environment]::OSVersion.Platform -ne 'Win32NT') {
    Write-Host "This tool needs Windows 10/11 (screen capture, overlay window, Windows OCR)." -ForegroundColor Red
    Write-Host "On other systems you can still run:  pwsh -File tests/test-logic.ps1"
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

. (Join-Path $here 'timer-logic.ps1')

# ---------------------------------------------------------------- native helpers
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
if (-not ('ScRefinery.Native' -as [type])) {
    $src = [System.IO.File]::ReadAllText((Join-Path $here 'ScRefineryNative.cs'))
    Add-Type -TypeDefinition $src -ReferencedAssemblies 'System.Windows.Forms', 'System.Drawing'
}
[void][ScRefinery.Native]::SetProcessDPIAware()   # so coordinates are real pixels on scaled displays
[System.Windows.Forms.Application]::EnableVisualStyles()

# Turn off QuickEdit in this console. With QuickEdit on, clicking the black window starts a text
# selection and Windows FREEZES the script until you press a key in it, so hotkeys only seem to
# work after tabbing back here. Off = hotkeys always work from inside the game.
if (-not ('ScRefinery.ConsoleMode' -as [type])) {
    Add-Type -Namespace ScRefinery -Name ConsoleMode -MemberDefinition @'
[DllImport("kernel32.dll", SetLastError = true)] public static extern IntPtr GetStdHandle(int nStdHandle);
[DllImport("kernel32.dll", SetLastError = true)] public static extern bool GetConsoleMode(IntPtr h, out uint mode);
[DllImport("kernel32.dll", SetLastError = true)] public static extern bool SetConsoleMode(IntPtr h, uint mode);
[DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
[DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
[DllImport("kernel32.dll")] public static extern IntPtr GetConsoleWindow();
'@
}
if (-not ('ScRefinery.HotkeyCtx' -as [type])) {
    Add-Type -Namespace ScRefinery -Name HotkeyCtx -MemberDefinition @'
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
'@
}
try {
    $conIn = [ScRefinery.ConsoleMode]::GetStdHandle(-10)
    $conMode = [uint32]0
    if ([ScRefinery.ConsoleMode]::GetConsoleMode($conIn, [ref]$conMode)) {
        $conMode = ($conMode -band (-bnot [uint32]0x40)) -bor [uint32]0x80   # clear QUICK_EDIT, set EXTENDED_FLAGS
        [void][ScRefinery.ConsoleMode]::SetConsoleMode($conIn, [uint32]$conMode)
    }
} catch { }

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
$hotCfg = $cfg.hotkeys
$ocrCfg = $cfg.ocr
$opacity = [double](Get-Cfg $cfg 'opacity' 0.88)
$maxLines = [int](Get-Cfg $cfg 'maxLines' 4)
$dedupeSeconds = [int](Get-Cfg $cfg 'dedupeSeconds' 120)
$statusSeconds = [int](Get-Cfg $cfg 'statusSeconds' 6)
$manualWhenNoGame = [bool](Get-Cfg $cfg 'manualEntryWhenGameNotRunning' $true)
$gameName = [string](Get-Cfg $cfg 'gameProcessName' 'StarCitizen')
$fullScale = [double](Get-Cfg $ocrCfg 'fullScreenScale' 1.5)
$cropScale = [double](Get-Cfg $ocrCfg 'cropScale' 3)
$ocrThreshold = [int](Get-Cfg $ocrCfg 'threshold' 0)
$ocrBright = [bool](Get-Cfg $ocrCfg 'brightText' $true)
$ocrMargin = [int](Get-Cfg $ocrCfg 'margin' 12)
$ocrLang = [string](Get-Cfg $ocrCfg 'language' '')
$saveDebugImages = [bool](Get-Cfg $cfg 'saveDebugImages' $false)

function Write-Log {
    param([string]$Message, [string]$Color = 'Gray')
    Write-Host ("[{0}] {1}" -f (Get-Date -Format 'HH:mm:ss'), $Message) -ForegroundColor $Color
}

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
$fontName = Resolve-Font
$cText = ConvertTo-Color (Get-Cfg $cfg 'textColor' '#FFFFFF') '#FFFFFF'
$cReady = ConvertTo-Color (Get-Cfg $cfg 'readyColor' '#7CFC9A') '#7CFC9A'
$cMore = ConvertTo-Color (Get-Cfg $cfg 'moreColor' '#B0B8C0') '#B0B8C0'
$cStatus = ConvertTo-Color (Get-Cfg $cfg 'statusColor' '#FFD27F') '#FFD27F'
$cWarn = ConvertTo-Color (Get-Cfg $cfg 'warnColor' '#FF9F6B') '#FF9F6B'

function Get-NowUnix { return [DateTimeOffset]::UtcNow.ToUnixTimeSeconds() }

# ---------------------------------------------------------------- jobs file
$script:jobs = @()
$script:lastRemoved = @()

function Read-JobsFile {
    if (-not (Test-Path $jobsPath)) { return }
    try {
        $data = ConvertFrom-JobsJson ([System.IO.File]::ReadAllText($jobsPath))
        $script:jobs = @($data.Jobs)
        $script:lastRemoved = @($data.LastRemoved)
    }
    catch {
        $bad = $jobsPath + '.broken-' + (Get-Date -Format 'yyyyMMdd-HHmmss')
        Copy-Item -LiteralPath $jobsPath -Destination $bad -Force
        Write-Log ("Couldn't read refinery-jobs.json ({0}). Saved a copy as {1} and started with an empty list." -f $_.Exception.Message, (Split-Path -Leaf $bad)) 'Red'
        $script:jobs = @(); $script:lastRemoved = @()
    }
}

function Save-JobsFile {
    $json = ConvertTo-JobsJson $script:jobs $script:lastRemoved
    $tmp = $jobsPath + '.tmp'
    [System.IO.File]::WriteAllText($tmp, $json, (New-Object System.Text.UTF8Encoding($false)))
    if (Test-Path $jobsPath) { [System.IO.File]::Delete($jobsPath) }
    [System.IO.File]::Move($tmp, $jobsPath)
    Sync-History
}

# v1.2.5: permanent job history (refinery-history.json next to the jobs file). Never stops the timer if it fails.
$historyPath = Join-Path $dataHome 'refinery-history.json'
$script:historySynced = $false
function Sync-History {
    try {
        $hist = @()
        if (Test-Path -LiteralPath $historyPath) { $hist = @(ConvertFrom-HistoryJson ([System.IO.File]::ReadAllText($historyPath))) }
        $hist = @(Update-JobHistory $hist $script:jobs (Get-NowUnix))
        $tmpH = $historyPath + '.tmp'
        [System.IO.File]::WriteAllText($tmpH, (ConvertTo-HistoryJson $hist), (New-Object System.Text.UTF8Encoding($false)))
        if (Test-Path -LiteralPath $historyPath) { [System.IO.File]::Delete($historyPath) }
        [System.IO.File]::Move($tmpH, $historyPath)
        $script:historySynced = $true
    }
    catch { try { Write-Log ("Couldn't update the job history ({0})." -f $_.Exception.Message) 'Yellow' } catch { } }
}

# ---------------------------------------------------------------- game window / monitor
function Get-GameWindow {
    foreach ($p in @(Get-Process -Name $gameName -ErrorAction SilentlyContinue)) {
        if ($p.MainWindowHandle -ne [IntPtr]::Zero) { return $p.MainWindowHandle }
    }
    return [IntPtr]::Zero
}

function Get-PanelScreen {
    $mon = Get-Cfg $cfg 'monitor' 'game'
    if ($mon -is [string] -and $mon -match '^\s*game\s*$') {
        $hwnd = Get-GameWindow
        $rect = [ScRefinery.Native]::MonitorBoundsForWindow($hwnd)
        if (-not $rect.IsEmpty) { return $rect }
        return [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    }
    $idx = 0
    try { $idx = [int]$mon } catch { $idx = 0 }
    $screens = [System.Windows.Forms.Screen]::AllScreens
    # v1.2.4: a monitor that is not connected any more -> the primary monitor
    if ($idx -lt 0 -or $idx -ge $screens.Length) { return [System.Windows.Forms.Screen]::PrimaryScreen.Bounds }
    return $screens[$idx].Bounds
}

function Restore-GameFocus {
    $hwnd = Get-GameWindow
    if ($hwnd -ne [IntPtr]::Zero) { [void][ScRefinery.Native]::SetForegroundWindow($hwnd) }
}

# ---------------------------------------------------------------- Windows OCR (offline, built in)
$script:ocrEngine = $null
function Initialize-Ocr {
    if ($script:ocrEngine -ne $null) { return }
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
        throw "Windows OCR has no language available. Install one: Settings > Time & language > Language & region > English (United States) > Language options > Optical character recognition."
    }
    $script:ocrEngine = $engine
    $script:ocrMaxDim = [int][Windows.Media.Ocr.OcrEngine]::MaxImageDimension
    Write-Log ("Windows OCR ready (largest image it accepts: {0} px)." -f $script:ocrMaxDim)
}

function Wait-WinRt {
    param($Operation, [Type]$ResultType)
    $task = $script:asTask.MakeGenericMethod($ResultType).Invoke($null, @($Operation))
    [void]$task.Wait(-1)
    return $task.Result
}

# OCR a bitmap; returns lines with Text, X, Y, Width, Height in that bitmap's pixels.
function Invoke-OcrLines {
    param([System.Drawing.Bitmap]$Bitmap)
    $ms = New-Object System.IO.MemoryStream
    $ras = $null; $sbmp = $null
    try {
        $Bitmap.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $ms.Position = 0
        $ras = [System.IO.WindowsRuntimeStreamExtensions]::AsRandomAccessStream($ms)
        $decoder = Wait-WinRt ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($ras)) ([Windows.Graphics.Imaging.BitmapDecoder])
        $sbmp = Wait-WinRt ($decoder.GetSoftwareBitmapAsync([Windows.Graphics.Imaging.BitmapPixelFormat]::Bgra8, [Windows.Graphics.Imaging.BitmapAlphaMode]::Premultiplied)) ([Windows.Graphics.Imaging.SoftwareBitmap])
        $res = Wait-WinRt ($script:ocrEngine.RecognizeAsync($sbmp)) ([Windows.Media.Ocr.OcrResult])
        $out = New-Object System.Collections.ArrayList
        foreach ($ln in $res.Lines) {
            $minX = [double]::MaxValue; $minY = [double]::MaxValue; $maxX = 0.0; $maxY = 0.0
            foreach ($w in $ln.Words) {
                $b = $w.BoundingRect
                if ($b.X -lt $minX) { $minX = $b.X }
                if ($b.Y -lt $minY) { $minY = $b.Y }
                if (($b.X + $b.Width) -gt $maxX) { $maxX = $b.X + $b.Width }
                if (($b.Y + $b.Height) -gt $maxY) { $maxY = $b.Y + $b.Height }
            }
            if ($minX -eq [double]::MaxValue) { continue }
            [void]$out.Add([pscustomobject]@{ Text = [string]$ln.Text; X = $minX; Y = $minY; Width = ($maxX - $minX); Height = ($maxY - $minY) })
        }
        return $out.ToArray()
    }
    finally {
        if ($sbmp -ne $null) { try { $sbmp.Dispose() } catch { } }
        if ($ras -ne $null) { try { $ras.Dispose() } catch { } }
        $ms.Dispose()
    }
}

# OCR one rectangle of a screenshot (scaled up for small text, or down to fit the OCR size limit).
# Returned line boxes are converted back to screenshot pixels so all passes share one coordinate system.
function Get-OcrLines {
    param([System.Drawing.Bitmap]$Source, [System.Drawing.Rectangle]$Rect, [double]$Scale, [switch]$Threshold, [string]$DebugName)
    $crop = [ScRefinery.ImageUtil]::Crop($Source, $Rect)
    $proc = $null
    try {
        $margin = 0
        if ($Threshold) { $margin = $ocrMargin }
        $fit = ($script:ocrMaxDim - 2 * $margin - 4) / [double]([Math]::Max($Rect.Width, $Rect.Height))
        $useScale = [Math]::Min($Scale, $fit)
        if ($Threshold) { $proc = [ScRefinery.ImageUtil]::Preprocess($crop, $useScale, $ocrThreshold, $ocrBright, $margin) }
        else { $proc = [ScRefinery.ImageUtil]::Scale($crop, $useScale) }
        if ($saveDebugImages -and $DebugName) {
            if (-not (Test-Path $debugDir)) { New-Item -ItemType Directory -Path $debugDir | Out-Null }
            $proc.Save((Join-Path $debugDir ($DebugName + '.png')), [System.Drawing.Imaging.ImageFormat]::Png)
        }
        $raw = Invoke-OcrLines $proc
        $out = @()
        foreach ($l in $raw) {
            $out += [pscustomobject]@{
                Text = $l.Text
                X = ($l.X - $margin) / $useScale + $Rect.X
                Y = ($l.Y - $margin) / $useScale + $Rect.Y
                Width = $l.Width / $useScale
                Height = $l.Height / $useScale
            }
        }
        return $out
    }
    finally {
        $crop.Dispose()
        if ($proc -ne $null) { $proc.Dispose() }
    }
}

function New-ClampedRect {
    param([double]$X0, [double]$Y0, [double]$X1, [double]$Y1, [int]$MaxW, [int]$MaxH)
    $ax = [int][Math]::Max(0, [Math]::Floor($X0)); $ay = [int][Math]::Max(0, [Math]::Floor($Y0))
    $bx = [int][Math]::Min($MaxW, [Math]::Ceiling($X1)); $by = [int][Math]::Min($MaxH, [Math]::Ceiling($Y1))
    if ($bx - $ax -lt 8 -or $by - $ay -lt 8) { return $null }
    return (New-Object System.Drawing.Rectangle $ax, $ay, ($bx - $ax), ($by - $ay))
}

function Write-OcrDebug {
    param([string]$Name, $Lines)
    if (-not $saveDebugImages) { return }
    if (-not (Test-Path $debugDir)) { New-Item -ItemType Directory -Path $debugDir | Out-Null }
    $txt = @($Lines | ForEach-Object { '{0,6:0} {1,6:0} {2,6:0} {3,5:0}  {4}' -f $_.X, $_.Y, $_.Width, $_.Height, $_.Text }) -join "`r`n"
    [System.IO.File]::WriteAllText((Join-Path $debugDir ($Name + '.txt')), "    x      y      w     h  text`r`n" + $txt)
}

# Reads the refinery terminal from a full-monitor screenshot.
# Returns @{ Station (Get-StationInfo or $null); Seconds; DurationText; Kind; Lines }.
function Read-Terminal {
    param([System.Drawing.Bitmap]$Shot, [switch]$NeedDuration)
    Initialize-Ocr
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $W = $Shot.Width; $H = $Shot.Height
    if ($saveDebugImages) {
        if (-not (Test-Path $debugDir)) { New-Item -ItemType Directory -Path $debugDir | Out-Null }
        $Shot.Save((Join-Path $debugDir 'last-capture.png'), [System.Drawing.Imaging.ImageFormat]::Png)
    }
    $fullRect = New-Object System.Drawing.Rectangle 0, 0, $W, $H
    $lines = @(Get-OcrLines -Source $Shot -Rect $fullRect -Scale $fullScale -DebugName 'last-full')
    Write-OcrDebug 'last-full-ocr' $lines
    $station = Find-StationInLines $lines
    $result = [pscustomobject]@{ Station = $station; Seconds = $null; DurationText = ''; Kind = ''; Lines = $lines }

    if ($NeedDuration) {
        $dur = Find-DurationInLines $lines
        $zone = $null
        if ($dur -ne $null -and $dur.LabelLine -ne $null) {
            $L = $dur.LabelLine
            $zone = New-ClampedRect ($L.X - 2 * $L.H) ($L.Y - 2 * $L.H) ($L.R + 45 * $L.H) ($L.B + 5 * $L.H) $W $H
        }
        elseif ($dur -eq $null) {
            $zone = New-ClampedRect ($W * 0.15) ($H * 0.10) ($W * 0.85) ($H * 0.92) $W $H
        }
        if ($zone -ne $null) {
            # Sharper second look at just the time area: plain first, then black-and-white.
            foreach ($thr in @($false, $true)) {
                $name = 'last-zone-plain'; if ($thr) { $name = 'last-zone-bw' }
                $zl = @(Get-OcrLines -Source $Shot -Rect $zone -Scale $cropScale -Threshold:$thr -DebugName $name)
                Write-OcrDebug ($name + '-ocr') $zl
                $d2 = Find-DurationInLines $zl
                if ($d2 -ne $null -and $d2.Seconds -ne $null) {
                    if ($dur -ne $null -and $dur.Seconds -ne $null -and $dur.Seconds -ne $d2.Seconds) {
                        Write-Log ("Full-screen read '{0}', close-up read '{1}'; using the close-up." -f $dur.Text, $d2.Text) 'DarkGray'
                    }
                    $dur = $d2
                    break
                }
            }
        }
        if ($dur -ne $null -and $dur.Seconds -ne $null) {
            $result.Seconds = [int]$dur.Seconds; $result.DurationText = $dur.Text; $result.Kind = $dur.Kind
        }
    }

    if ($station -eq $null) {
        $bw = @(Get-OcrLines -Source $Shot -Rect $fullRect -Scale $fullScale -Threshold -DebugName 'last-full-bw')
        Write-OcrDebug 'last-full-bw-ocr' $bw
        $result.Station = Find-StationInLines $bw
    }
    Write-Log ("Screen read in {0:0.0}s." -f $sw.Elapsed.TotalSeconds) 'DarkGray'
    return $result
}

function Get-GameScreenshot {
    $hwnd = Get-GameWindow
    if ($hwnd -eq [IntPtr]::Zero) { return $null }
    $rect = [ScRefinery.Native]::MonitorBoundsForWindow($hwnd)
    if ($rect.IsEmpty) { return $null }
    return [ScRefinery.ImageUtil]::Capture($rect.X, $rect.Y, $rect.Width, $rect.Height)
}

# ---------------------------------------------------------------- panel
$script:overlay = $null
$script:panelSig = ''
$script:status = $null      # @{ Text; Until; Warn }

function New-Panel {
    $bg = ConvertTo-Color (Get-Cfg $cfg 'backgroundColor' '#101418') '#101418'
    $bd = ConvertTo-Color (Get-Cfg $cfg 'borderColor' '#3A4450') '#3A4450'
    $o = New-Object ScRefinery.OverlayWindow($fontName, [single]([double](Get-Cfg $cfg 'fontSize' 24) * [math]::Max(50, [math]::Min(200, $FontScale)) / 100.0), $bg, $bd, [int](Get-Cfg $cfg 'padding' 10), $opacity)
    $o.Prepare()
    Write-Log ("Panel font: {0}" -f $fontName)
    return $o
}

function Set-Status {
    param([string]$Text, [switch]$Warn)
    $script:status = [pscustomobject]@{ Text = $Text; Until = (Get-Date).AddSeconds($statusSeconds); Warn = [bool]$Warn }
    $script:panelSig = ''
}

function Update-Panel {
    param($JobsOverride)
    $now = Get-NowUnix
    $src = $script:jobs
    if ($JobsOverride -ne $null) { $src = $JobsOverride }
    $pl = @(Get-PanelLines -Jobs $src -NowUnix $now -MaxLines $maxLines -MoreHint $script:managerKeyText)
    if ($script:status -ne $null -and (Get-Date) -gt $script:status.Until) { $script:status = $null }
    # showWhen "soon": stay hidden until a job is within soonMinutes of done (or done). A hotkey
    # message (status line) still shows the whole panel for a few seconds so you see it worked.
    if ($JobsOverride -eq $null -and $script:status -eq $null -and ([string](Get-Cfg $cfg 'showWhen' 'always')) -match '^\s*soon\s*$') {
        $soonSec = [double](Get-Cfg $cfg 'soonMinutes' 15) * 60
        $anySoon = $false
        foreach ($j in @($src)) { if (([long]$j.finishUnix - $now) -le $soonSec) { $anySoon = $true; break } }
        if (-not $anySoon) { $pl = @() }
    }
    $list = New-Object 'System.Collections.Generic.List[ScRefinery.OverlayLine]'
    foreach ($l in $pl) {
        switch ($l.Kind) {
            'ready' { $list.Add((New-Object ScRefinery.OverlayLine($l.Text, $cReady, 1.0, $true))) }
            'more' { $list.Add((New-Object ScRefinery.OverlayLine($l.Text, $cMore, 0.7, $false))) }
            default { $list.Add((New-Object ScRefinery.OverlayLine($l.Text, $cText, 1.0, $false))) }
        }
    }
    if ($script:status -ne $null) {
        $c = $cStatus; if ($script:status.Warn) { $c = $cWarn }
        $list.Add((New-Object ScRefinery.OverlayLine($script:status.Text, $c, 0.7, $false)))
    }
    $screen = Get-PanelScreen
    $sig = (@($list | ForEach-Object { $_.Text }) -join '|') + '#' + $screen.ToString()
    if ($sig -eq $script:panelSig) { return }
    $script:panelSig = $sig
    if ($list.Count -eq 0) { $script:overlay.HideNoActivate(); return }
    $script:overlay.SetLines($list)
    $script:overlay.Place($screen, [string](Get-Cfg $cfg 'anchor' 'top-center'), [int](Get-Cfg $cfg 'offsetX' 0), [int](Get-Cfg $cfg 'offsetY' 12))
    $script:overlay.ShowNoActivate()
}

# ---------------------------------------------------------------- sound
$script:player = $null
function Invoke-ReadySound {
    $s = [string](Get-Cfg $cfg 'sound' '')
    if ($s -match '^\s*(none|off)\s*$') { return }
    $path = $null
    if ($s) {
        $path = $s
        if (-not [System.IO.Path]::IsPathRooted($path)) {
            $inData = Join-Path $dataHome $path
            if (Test-Path -LiteralPath $inData) { $path = $inData } else { $path = Join-Path $here $path }
        }
        if (-not (Test-Path -LiteralPath $path)) { Write-Log "Sound file not found: $path (using the Windows chime)." 'Yellow'; $path = $null }
    }
    if ($path -eq $null) {
        foreach ($c in @('Windows Notify System Generic.wav', 'Windows Notify.wav', 'chimes.wav', 'notify.wav')) {
            $p = Join-Path $env:WINDIR ('Media\' + $c)
            if (Test-Path -LiteralPath $p) { $path = $p; break }
        }
    }
    try {
        if ($path -ne $null) {
            $script:player = New-Object System.Media.SoundPlayer $path
            $script:player.Play()
        }
        else { [System.Media.SystemSounds]::Asterisk.Play() }
    }
    catch {
        Write-Log ("Couldn't play the sound ({0})." -f $_.Exception.Message) 'Yellow'
        try { [System.Media.SystemSounds]::Asterisk.Play() } catch { }
    }
}

function Test-ReadyJobs {
    if (-not $script:historySynced) { $script:historySynced = $true; Sync-History }   # v1.2.5: jobs saved before 1.2.5 join the history
    $now = Get-NowUnix
    $new = @(Get-NewlyReadyJobs $script:jobs $now)
    if ($new.Count -eq 0) { return }
    foreach ($j in $new) { $j.notified = $true; Write-Log ("{0} is ready to pick up." -f $j.station) 'Green' }
    Save-JobsFile
    Invoke-ReadySound
    if ($new.Count -eq 1) { Set-Status ("{0} is ready" -f $new[0].short) } else { Set-Status ("{0} jobs ready" -f $new.Count) }
}

# ---------------------------------------------------------------- dialogs
function Complete-Dialog {
    if ($script:hk -ne $null) { $script:hk.ClearPending() }
    Restore-GameFocus
    $script:panelSig = ''
}

function Show-ManualEntry {
    param([string]$Prefill, [string]$Message)
    $form = New-Object ScRefinery.ManualEntryForm($fontName, $Prefill, $Message)
    try {
        [void]$form.ShowDialog()
        if (-not $form.Accepted) { Write-Log 'Manual entry cancelled; nothing saved.'; return }
        $stationText = $form.Station
        if ([string]::IsNullOrWhiteSpace($stationText)) { $stationText = 'UNKNOWN STATION' }
        $secs = $form.Hours * 3600 + $form.Minutes * 60
        $now = Get-NowUnix
        $res = Add-OrUpdateJob -Jobs $script:jobs -Station $stationText -FinishUnix ($now + $secs) -NowUnix $now -WindowSeconds $dedupeSeconds
        $script:jobs = @($res.Jobs)
        Save-JobsFile
        Write-Log ("Job {0} by hand: {1}, {2}." -f $res.Action, $res.Job.station, (Format-TimeLeft $secs)) 'Green'
        Set-Status ("saved {0} ({1})" -f $res.Job.short, (Format-TimeLeft $secs))
    }
    finally { $form.Dispose(); Complete-Dialog }
}

function Show-Manager {
    param([switch]$FinishedOnly)
    $now = Get-NowUnix
    $rows = New-Object 'System.Collections.Generic.List[ScRefinery.JobRow]'
    foreach ($j in (Get-SortedJobs $script:jobs)) {
        $ready = Test-JobReady $j $now
        if ($FinishedOnly -and -not $ready) { continue }
        $r = New-Object ScRefinery.JobRow
        $r.Id = [string]$j.id; $r.Station = [string]$j.station; $r.Short = [string]$j.short; $r.Key = [string]$j.key
        $r.FinishUnix = [long]$j.finishUnix; $r.Ready = [bool]$ready
        if ($j.PSObject.Properties['name'] -ne $null) { $r.Name = [string]$j.name }
        $rows.Add($r)
    }
    $canUndo = @($script:lastRemoved).Count -gt 0
    $form = New-Object ScRefinery.JobManagerForm($fontName, $rows, [bool]$FinishedOnly, $canUndo, $now, $cReady)
    try { [void]$form.ShowDialog(); $action = $form.Action; $clearKey = $form.ClearKey }
    finally { $form.Dispose(); Complete-Dialog }

    switch ($action) {
        'undo' { Invoke-Undo }
        'add' {
            # v1.2.5: a job typed in by hand from the manager, then the manager opens again
            Show-ManualEntry '' 'Type the station and how long the job takes. You can give it a name in the job manager.'
            Show-Manager
        }
        'clearall' { Invoke-ClearAll }
        'clearstation' {
            $res = Clear-CompletedAtStation $script:jobs $clearKey (Get-NowUnix)
            Set-Cleared $res ("at {0}" -f $clearKey)
        }
        'save' {
            $now2 = Get-NowUnix
            $removed = @()
            foreach ($r in $rows) {
                $job = @($script:jobs | Where-Object { $_.id -eq $r.Id })[0]
                if ($job -eq $null) { continue }
                if ($r.Removed) { $removed += $job; continue }
                if ($r.NameChanged) {
                    if ($job.PSObject.Properties['name'] -eq $null) { $job | Add-Member -NotePropertyName name -NotePropertyValue '' }
                    $job.name = [string]$r.NewName
                    Write-Log ("Job name set to '{0}'." -f $r.NewName)
                }
                if ($r.NewStation -and $r.NewStation -ne $r.Station) {
                    $info = Get-StationInfo $r.NewStation
                    $job.station = $info.Full; $job.short = $info.Short; $job.key = $info.Key
                    Write-Log ("Renamed job to {0}." -f $info.Full)
                }
                if ($r.TimeChanged) {
                    $job.finishUnix = [long]($now2 + $r.NewSeconds)
                    $job.notified = ($r.NewSeconds -le 0)
                    Write-Log ("{0}: time left set to {1}." -f $job.short, (Format-TimeLeft $r.NewSeconds))
                }
            }
            if ($removed.Count -gt 0) {
                $ids = @{}; foreach ($x in $removed) { $ids[[string]$x.id] = $true }
                $script:jobs = @($script:jobs | Where-Object { -not $ids.ContainsKey([string]$_.id) })
                $script:lastRemoved = $removed
                Write-Log ("Removed {0} job(s). Undo: {1}." -f $removed.Count, $script:undoKeyText) 'Green'
                Set-Status ("removed {0} - {1} undoes" -f $removed.Count, $script:undoKeyText)
            }
            Save-JobsFile
        }
        default { Write-Log 'Job manager closed without changes.' }
    }
}

# ---------------------------------------------------------------- hotkey actions
function Set-Cleared {
    param($Res, [string]$Where)
    $n = @($Res.Removed).Count
    if ($n -eq 0) { Write-Log ("Nothing finished to clear {0}." -f $Where) 'Yellow'; Set-Status ("nothing finished {0}" -f $Where) -Warn; return }
    $script:jobs = @($Res.Jobs)
    $script:lastRemoved = @($Res.Removed)
    Save-JobsFile
    Write-Log ("Cleared {0} finished job(s) {1}. Undo: {2}." -f $n, $Where, $script:undoKeyText) 'Green'
    Set-Status ("cleared {0} {1} - {2} undoes" -f $n, $Where, $script:undoKeyText)
}

function Invoke-Capture {
    $shot = Get-GameScreenshot
    if ($shot -eq $null) {
        Write-Log "Star Citizen window not found (is the game running?)." 'Yellow'
        if ($manualWhenNoGame) { Show-ManualEntry '' "Star Citizen isn't running, so there's nothing to read. You can type the job in instead." }
        else { Set-Status 'game not found' -Warn }
        return
    }
    $r = $null
    try { $r = Read-Terminal $shot -NeedDuration }
    catch { Write-Log ("Screen read failed: {0}" -f $_.Exception.Message) 'Red' }
    finally { $shot.Dispose() }

    $prefill = ''
    if ($r -ne $null -and $r.Station -ne $null) { $prefill = $r.Station.Full }
    if ($r -eq $null -or $r.Seconds -eq $null) {
        Write-Log "Couldn't find the processing time on screen. Opening manual entry." 'Yellow'
        Show-ManualEntry $prefill "I couldn't read the processing time. Type it in (the station is filled in if I could read it)."
        return
    }
    $stationText = $prefill
    if (-not $stationText) {
        $stationText = 'UNKNOWN STATION'
        Write-Log "Read the time but not the station; saved as UNKNOWN STATION (fix it with the job manager)." 'Yellow'
    }
    $now = Get-NowUnix
    $res = Add-OrUpdateJob -Jobs $script:jobs -Station $stationText -FinishUnix ($now + $r.Seconds) -NowUnix $now -WindowSeconds $dedupeSeconds
    $script:jobs = @($res.Jobs)
    Save-JobsFile
    $what = 'Saved'; if ($res.Action -eq 'updated') { $what = 'Updated' }
    Write-Log ("{0}: {1} - {2} ('{3}', {4} screen)." -f $what, $res.Job.station, (Format-TimeLeft $r.Seconds), $r.DurationText, $r.Kind) 'Green'
    $msg = ("{0} {1} ({2})" -f $what.ToLowerInvariant(), $res.Job.short, (Format-TimeLeft $r.Seconds))
    if ($stationText -eq 'UNKNOWN STATION') { Set-Status ($msg + ' - station unreadable') -Warn } else { Set-Status $msg }
}

function Invoke-ClearStation {
    $now = Get-NowUnix
    $ready = @($script:jobs | Where-Object { Test-JobReady $_ $now })
    if ($ready.Count -eq 0) { Write-Log 'No finished jobs to clear.' 'Yellow'; Set-Status 'no finished jobs yet' -Warn; return }
    $station = $null
    $shot = Get-GameScreenshot
    if ($shot -ne $null) {
        try { $station = (Read-Terminal $shot).Station }
        catch { Write-Log ("Screen read failed: {0}" -f $_.Exception.Message) 'Red' }
        finally { $shot.Dispose() }
    }
    else { Write-Log 'Star Citizen window not found, so I cannot read the station.' 'Yellow' }
    if ($station -eq $null) {
        Write-Log "Couldn't read the station name. Not guessing: pick the station in the window." 'Yellow'
        Show-Manager -FinishedOnly
        return
    }
    $res = Clear-CompletedAtStation $script:jobs $station.Key (Get-NowUnix)
    if (@($res.Removed).Count -eq 0) {
        Write-Log ("Read '{0}', but none of the finished jobs match it. Pick the station in the window." -f $station.Full) 'Yellow'
        Show-Manager -FinishedOnly
        return
    }
    Set-Cleared $res ("at {0}" -f $station.Short)
}

function Invoke-ClearAll {
    $res = Clear-AllCompleted $script:jobs (Get-NowUnix)
    Set-Cleared $res 'everywhere'
}

function Invoke-Undo {
    $n = @($script:lastRemoved).Count
    if ($n -eq 0) { Write-Log 'Nothing to undo.' 'Yellow'; Set-Status 'nothing to undo' -Warn; return }
    $script:jobs = @(Restore-Jobs $script:jobs $script:lastRemoved)
    $script:lastRemoved = @()
    Save-JobsFile
    Write-Log ("Put back {0} job(s)." -f $n) 'Green'
    Set-Status ("put back {0} job(s)" -f $n)
}

# ---------------------------------------------------------------- modes
if ($TestImage) {
    Initialize-Ocr
    $img = [System.Drawing.Bitmap]::FromFile((Resolve-Path $TestImage).Path)
    try { $shotImg = [ScRefinery.ImageUtil]::Crop($img, (New-Object System.Drawing.Rectangle 0, 0, $img.Width, $img.Height)) } finally { $img.Dispose() }
    try { $r = Read-Terminal $shotImg -NeedDuration } finally { $shotImg.Dispose() }
    Write-Host ""
    Write-Host "What OCR saw (x, y, width, height, text):" -ForegroundColor Cyan
    foreach ($l in $r.Lines) { Write-Host ('  {0,5:0} {1,5:0} {2,5:0} {3,4:0}  {4}' -f $l.X, $l.Y, $l.Width, $l.Height, $l.Text) }
    Write-Host ""
    if ($r.Station -ne $null) { Write-Host ("Station:  {0}   (panel name: {1})" -f $r.Station.Full, $r.Station.Short) -ForegroundColor Green }
    else { Write-Host "Station:  not found (Ctrl+Shift+C would ask you to pick)" -ForegroundColor Yellow }
    if ($r.Seconds -ne $null) { Write-Host ("Time:     {0}   (read '{1}' on the {2} screen)" -f (Format-TimeLeft $r.Seconds), $r.DurationText, $r.Kind) -ForegroundColor Green }
    else { Write-Host "Time:     not found (the hotkey would open manual entry)" -ForegroundColor Yellow }
    exit 0
}

$script:managerKeyText = 'Ctrl+Shift+E'
$script:undoKeyText = 'Ctrl+Shift+U'
$script:overlay = New-Panel

if ($Demo) {
    $now = Get-NowUnix
    $demoJobs = @(
        (New-Job 'MIC-L1 SHALLOW FRONTIER STATION' ($now - 60) $now),
        (New-Job 'ARC-L1 WIDE FOREST STATION' ($now + 2 * 3600 + 14 * 60) $now),
        (New-Job 'CHECKMATE STATION' ($now + 45 * 60) $now),
        (New-Job 'LEVSKI' ($now + 26 * 3600) $now),
        (New-Job 'HUR-L2 FAITHFUL DREAM STATION' ($now + 19 * 3600 + 12 * 60) $now),
        (New-Job 'RUIN STATION' ($now + 5 * 86400) $now)
    )
    Write-Log "Demo: sample jobs for 15 seconds (nothing is saved). Keep typing in another window: the panel should never take focus."
    $end = (Get-Date).AddSeconds(15)
    while ((Get-Date) -lt $end) { [System.Windows.Forms.Application]::DoEvents(); Update-Panel $demoJobs; Start-Sleep -Milliseconds 100 }
    $script:overlay.Close()
    exit 0
}

Read-JobsFile
try { Initialize-Ocr }
catch { Write-Log $_.Exception.Message 'Red'; Write-Log 'The timer still works with manual entry (the capture hotkey will open it).' 'Yellow' }
if ($script:ocrEngine -eq $null) { $script:ocrMaxDim = 2600 }

# ---------------------------------------------------------------- hotkeys
$script:hk = New-Object ScRefinery.HotkeyListener
$actions = [ordered]@{
    capture = @{ Id = 1; Default = 'Ctrl+Shift+R'; What = 'save the job on the refinery screen' }
    clearStation = @{ Id = 2; Default = 'Ctrl+Shift+C'; What = 'clear FINISHED jobs at the station you are at' }
    clearAll = @{ Id = 3; Default = 'Ctrl+Shift+X'; What = 'clear finished jobs at ALL stations' }
    undo = @{ Id = 4; Default = 'Ctrl+Shift+U'; What = 'undo the last clear/remove' }
    manager = @{ Id = 5; Default = 'Ctrl+Shift+E'; What = 'open the job list (remove / edit jobs)' }
}
$idToAction = @{}
$script:pollKeys = @()
function Test-KeyDown([int]$vk) { return (([int][ScRefinery.ConsoleMode]::GetAsyncKeyState($vk)) -band 0x8000) -ne 0 }
# Hotkeys only count while Star Citizen (or this black window) is the active window, so pressing
# Ctrl+Shift+R in a browser just refreshes the page and doesn't add a job.
function Test-HotkeyContext {
    $fg = [ScRefinery.ConsoleMode]::GetForegroundWindow()
    if ($fg -eq [IntPtr]::Zero) { return $false }
    if ($fg -eq [ScRefinery.ConsoleMode]::GetConsoleWindow()) { return $true }
    $procId = [uint32]0
    [void][ScRefinery.HotkeyCtx]::GetWindowThreadProcessId($fg, [ref]$procId)
    try { $p = Get-Process -Id ([int]$procId) -ErrorAction Stop; return ($p.ProcessName -ieq $gameName) } catch { return $false }
}
function Get-PressedHotkeys {
    $ctrl = Test-KeyDown 0x11; $shift = Test-KeyDown 0x10; $alt = Test-KeyDown 0x12
    $win = (Test-KeyDown 0x5B) -or (Test-KeyDown 0x5C)
    $fired = @()
    foreach ($k in $script:pollKeys) {
        $down = (Test-KeyDown $k.Vk)
        if ($down) {
            if (($k.Mods -band 2) -and -not $ctrl) { $down = $false }
            if (($k.Mods -band 4) -and -not $shift) { $down = $false }
            if (($k.Mods -band 1) -and -not $alt) { $down = $false }
            if (($k.Mods -band 8) -and -not $win) { $down = $false }
        }
        if ($down -and -not $k.WasDown) {
            if (Test-HotkeyContext) { $fired += $k.Id }
            else { Write-Log 'Hotkey ignored: Star Citizen is not the active window.' 'DarkGray' }
        }
        $k.WasDown = $down
    }
    return ,$fired
}
Write-Host ""
Write-Host "Refinery timer hotkeys:" -ForegroundColor Cyan
foreach ($name in $actions.Keys) {
    $a = $actions[$name]
    $combo = [string](Get-Cfg $hotCfg $name $a.Default)
    try {
        $spec = ConvertTo-HotkeySpec $combo
        # Hotkeys are detected by checking whether the keys are held down (GetAsyncKeyState), not with
        # RegisterHotKey: Star Citizen swallows registered hotkeys while it has focus. Read-only; nothing is sent.
        $script:pollKeys += [pscustomobject]@{ Id = $a.Id; Mods = [int]$spec.Modifiers; Vk = [int]$spec.Vk; WasDown = $true }
        $err = 0
        if ($err -eq 0) {
            $idToAction[$a.Id] = $name
            Write-Host ("  {0,-14} {1}" -f $spec.Text, $a.What)
            if ($name -eq 'manager') { $script:managerKeyText = $spec.Text }
            if ($name -eq 'undo') { $script:undoKeyText = $spec.Text }
        }
        else {
            Write-Log ("Couldn't use {0} for '{1}' (error {2}: another program already has it). Change hotkeys.{3} in config.json." -f $spec.Text, $a.What, $err, $name) 'Red'
        }
    }
    catch { Write-Log ("Bad hotkey '{0}' for hotkeys.{1} in config.json: {2}" -f $combo, $name, $_.Exception.Message) 'Red' }
}
Write-Host ""
Write-Log ("{0} saved job(s) loaded from refinery-jobs.json. Close this window or press Ctrl+C to stop." -f @($script:jobs).Count) 'Green'
if ((Get-GameWindow) -eq [IntPtr]::Zero) { Write-Log "$gameName isn't running yet. That's fine: the timer keeps counting, and the hotkeys work once the game is up." 'Yellow' }

# ---------------------------------------------------------------- main loop
$nextTick = Get-Date
$nextTop = (Get-Date).AddSeconds(3)
try {
    while ($true) {
        [System.Windows.Forms.Application]::DoEvents()
        foreach ($id in (Get-PressedHotkeys)) {
            $act = $idToAction[$id]
            try {
                switch ($act) {
                    'capture' { Write-Log 'Capture hotkey: reading the refinery screen...'; Invoke-Capture }
                    'clearStation' { Write-Log 'Clear-at-station hotkey...'; Invoke-ClearStation }
                    'clearAll' { Invoke-ClearAll }
                    'undo' { Invoke-Undo }
                    'manager' { Show-Manager }
                }
            }
            catch { Write-Log ("Error during {0}: {1}" -f $act, $_.Exception.Message) 'Red' }
            $script:panelSig = ''
            [void](Get-PressedHotkeys)   # re-read key state after a slow action so a held key doesn't fire twice
        }
        $now = Get-Date
        if ($now -ge $nextTick) {
            $nextTick = $now.AddMilliseconds(1000)
            try { Test-ReadyJobs; Update-Panel }
            catch { Write-Log ("Panel error: {0}" -f $_.Exception.Message) 'Yellow' }
        }
        if ($now -ge $nextTop) { $script:overlay.ReassertTopmost(); $nextTop = $now.AddSeconds(3) }
        Start-Sleep -Milliseconds 25
    }
}
finally {
    try { $script:hk.Dispose() } catch { }
    try { $script:overlay.Close() } catch { }
}
