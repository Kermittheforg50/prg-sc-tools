namespace ScTools.Core;

public static class WindowsOcrScript
{
    /// <summary>
    /// Builds the PowerShell script used on Windows to run WinRT OcrEngine over a batch of PNG crops.
    /// Kept in ScTools.Core so automated tests can syntax-check and smoke-test the exact script text.
    /// </summary>
    public static string Build()
    {
        string ps = @"
param([string]$ListPath)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
function Report($msg) { Write-Output (""#SCT-OCR-ERROR"" + ""__TAB__"" + ($msg -replace '[\r\n]+', ' ')) }
try {
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    $asTaskGeneric = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
        $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation__G1__'
    })[0]
    if (-not $asTaskGeneric) { Report 'Windows Runtime async helper not found'; exit 3 }
    function Await($WinRtTask, $ResultType) {
        $asTask = $asTaskGeneric.MakeGenericMethod($ResultType)
        $netTask = $asTask.Invoke($null, @($WinRtTask))
        $netTask.Wait(-1) | Out-Null
        $netTask.Result
    }
    [Windows.Storage.StorageFile, Windows.Storage, ContentType=WindowsRuntime] | Out-Null
    [Windows.Graphics.Imaging.BitmapDecoder, Windows.Graphics.Imaging, ContentType=WindowsRuntime] | Out-Null
    [Windows.Graphics.Imaging.SoftwareBitmap, Windows.Graphics.Imaging, ContentType=WindowsRuntime] | Out-Null
    [Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType=WindowsRuntime] | Out-Null
    [Windows.Media.Ocr.OcrResult, Windows.Foundation, ContentType=WindowsRuntime] | Out-Null
} catch {
    Report ('Windows OCR components could not be loaded: ' + $_.Exception.Message)
    exit 3
}
$engine = $null
try { $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages() } catch { Report ('OCR engine error: ' + $_.Exception.Message) }
if (-not $engine) {
    try {
        $langs = @([Windows.Media.Ocr.OcrEngine]::AvailableRecognizerLanguages | ForEach-Object { $_.LanguageTag })
        if ($langs.Count -gt 0) {
            $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage([Windows.Media.Ocr.OcrEngine]::AvailableRecognizerLanguages[0])
            Write-Output (""#SCT-OCR-INFO"" + ""__TAB__"" + 'profile language has no OCR; using ' + $langs[0])
        } else {
            Report 'No Windows OCR language is installed (Settings > Time & language > Language: add a language with optical character recognition)'
            exit 4
        }
    } catch { Report ('OCR language lookup failed: ' + $_.Exception.Message) }
}
if (-not $engine) { Report 'Windows OCR engine could not be created'; exit 4 }
try { Write-Output (""#SCT-OCR-INFO"" + ""__TAB__"" + 'engine language ' + $engine.RecognizerLanguage.LanguageTag + ', max image dimension ' + [Windows.Media.Ocr.OcrEngine]::MaxImageDimension) } catch { }
$maxDim = 10000
try { $maxDim = [Windows.Media.Ocr.OcrEngine]::MaxImageDimension } catch { }
$paths = Get-Content -LiteralPath $ListPath -Encoding UTF8
foreach ($p in $paths) {
    if ([string]::IsNullOrWhiteSpace($p)) { continue }
    if (-not (Test-Path -LiteralPath $p)) { Write-Output (""#SCT-OCR-FILE-ERROR"" + ""__TAB__"" + $p + ""__TAB__"" + 'crop file missing'); continue }
    $stream = $null
    try {
        $sf = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($p)) ([Windows.Storage.StorageFile])
        $stream = Await ($sf.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream])
        $decoder = Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
        if ($decoder.PixelWidth -gt $maxDim -or $decoder.PixelHeight -gt $maxDim) {
            Write-Output (""#SCT-OCR-FILE-ERROR"" + ""__TAB__"" + $p + ""__TAB__"" + ('crop too large for Windows OCR: ' + $decoder.PixelWidth + 'x' + $decoder.PixelHeight))
            continue
        }
        $bmp = Await ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
        $ocr = Await ($engine.RecognizeAsync($bmp)) ([Windows.Media.Ocr.OcrResult])
        $txt = ($ocr.Text -replace '[\r\n]+', ' ').Trim()
        Write-Output ($p + ""__TAB__"" + $txt)
    } catch {
        Write-Output (""#SCT-OCR-FILE-ERROR"" + ""__TAB__"" + $p + ""__TAB__"" + ($_.Exception.Message -replace '[\r\n]+', ' '))
    } finally {
        if ($stream) { $stream.Dispose() }
    }
}
";
        return ps.Replace("__G1__", "`1").Replace("__TAB__", "`t");
    }
}
