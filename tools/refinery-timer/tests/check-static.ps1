$ErrorActionPreference = 'Stop'
# Static checks (Linux/pwsh): script parse, ASCII-only, C# 5 syntax + type check against a WinForms stub.
# Run:  pwsh -File tests/check-static.ps1
$dir = Split-Path -Parent $PSScriptRoot
# 1) PowerShell parse check
$bad = 0
foreach ($f in Get-ChildItem $dir -Recurse -Filter *.ps1) {
    $tok = $null; $err = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$tok, [ref]$err)
    Write-Host ("parse {0}: {1} errors" -f $f.Name, $err.Count); $bad += $err.Count
    foreach ($e in $err) { Write-Host "   $($e.Extent.StartLineNumber): $($e.Message)" }
}
# 2) ASCII only in scripts / C#
foreach ($f in Get-ChildItem $dir -Recurse -Include *.ps1, *.cs, *.bat) {
    $bytes = [IO.File]::ReadAllBytes($f.FullName)
    $n = @($bytes | Where-Object { $_ -gt 127 }).Count
    Write-Host ("ascii {0}: {1} non-ASCII bytes" -f $f.Name, $n); $bad += $n
}
# 3) C# 5 syntax + type check against System.Drawing.Common and a WinForms stub
Add-Type -AssemblyName System.Drawing.Common -ErrorAction SilentlyContinue
$cs = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::new([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::CSharp5)
$logicSrc = [regex]::Match([IO.File]::ReadAllText("$dir/timer-logic.ps1"), "(?s)@'\r?\n(.*?)\r?\n'@").Groups[1].Value
$t0 = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($logicSrc, $cs)
Write-Host ('logic C# chars: ' + $logicSrc.Length + ', C# 5 syntax errors: ' + @($t0.GetDiagnostics() | Where-Object { $_.Severity -eq 'Error' }).Count)
$t1 = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText("$dir/ScRefineryNative.cs"), $cs)
$t2 = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'WinFormsStub.cs')), $cs)
$syn = @($t1.GetDiagnostics() | Where-Object { $_.Severity -eq 'Error' })
Write-Host ("C# 5 syntax errors: {0}" -f $syn.Count); foreach ($d in $syn) { Write-Host "   $d" }
$refs = New-Object 'System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]'
$rt = [IO.Path]::GetDirectoryName([object].Assembly.Location)
foreach ($n in 'System.Private.CoreLib', 'System.Runtime', 'System.Collections', 'System.Runtime.InteropServices', 'System.Drawing.Primitives', 'System.ComponentModel.Primitives', 'netstandard', 'System.Drawing', 'System.Console', 'System.Linq', 'System.Private.Windows.Core', 'System.Private.Windows.GdiPlus') {
    $p = Join-Path $rt "$n.dll"; if (-not (Test-Path $p)) { $p = Join-Path (Split-Path ([System.Drawing.Bitmap].Assembly.Location)) "$n.dll" }; if (Test-Path $p) { $refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($p)) }
}
$dc = [System.Drawing.Bitmap].Assembly.Location
$refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($dc))
$opt = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
$comp = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('check', [Microsoft.CodeAnalysis.SyntaxTree[]]@($t0, $t1, $t2), $refs, $opt)
$sem = @($comp.GetDiagnostics() | Where-Object { $_.Severity -eq 'Error' })
Write-Host ("C# type-check errors: {0}" -f $sem.Count); foreach ($d in $sem) { Write-Host "   $d" }
$bad += $syn.Count + $sem.Count
# 4) PS 7-only syntax that would break Windows PowerShell 5.1
foreach ($f in Get-ChildItem $dir -Recurse -Filter *.ps1) {
    $txt = [regex]::Replace([IO.File]::ReadAllText($f.FullName), "(?s)@'.*?'@", '')
    foreach ($pat in @('\?\?', '::new\(', '\?\.', '-AsHashtable', '\s\?\s[^:]*\s:\s')) {
        if ($txt -match $pat -and $f.Name -ne 'check-static.ps1') { Write-Host ("PS7-only pattern '{0}' in {1}" -f $pat, $f.Name); $bad++ }
    }
}
Write-Host "TOTAL PROBLEMS: $bad"
if ($bad -gt 0) { exit 1 }
