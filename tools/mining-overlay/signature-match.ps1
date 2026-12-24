# signature-match.ps1 - pure logic (no Windows APIs): load the signature table, pull a number out of OCR
# text, and match it against base values. Dot-sourced by sc-mining-overlay.ps1 and by tests\test-matching.ps1.
# Works in Windows PowerShell 5.1 and PowerShell 7.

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

# OCR often reads HUD digits as look-alike letters. Only applied to tokens that already contain a real digit.
function Convert-LookalikeDigits {
    param([string]$Token)
    $sb = New-Object System.Text.StringBuilder
    foreach ($ch in $Token.ToCharArray()) {
        switch -CaseSensitive ([string]$ch) {
            'O' { [void]$sb.Append('0') }
            'o' { [void]$sb.Append('0') }
            'D' { [void]$sb.Append('0') }
            'Q' { [void]$sb.Append('0') }
            'I' { [void]$sb.Append('1') }
            'l' { [void]$sb.Append('1') }
            'i' { [void]$sb.Append('1') }
            '|' { [void]$sb.Append('1') }
            '!' { [void]$sb.Append('1') }
            'Z' { [void]$sb.Append('2') }
            'z' { [void]$sb.Append('2') }
            'S' { [void]$sb.Append('5') }
            's' { [void]$sb.Append('5') }
            'B' { [void]$sb.Append('8') }
            default { [void]$sb.Append($ch) }
        }
    }
    return $sb.ToString()
}

# Returns the most plausible signature number found in OCR text, or $null. Digits only; thousands
# separators (comma, dot, apostrophe, space between digit groups) are ignored.
function Convert-OcrTextToNumber {
    param(
        [string]$Text,
        [int]$MinDigits = 4,
        [int]$MaxDigits = 6
    )
    if ([string]::IsNullOrWhiteSpace($Text)) { return $null }
    $candidates = New-Object System.Collections.ArrayList
    $lines = $Text -split "[\r\n]+"
    foreach ($line in $lines) {
        $tokens = @($line -split '\s+' | Where-Object { $_ -ne '' })
        if ($tokens.Count -eq 0) { continue }
        # Case 1: the whole line is digit-ish groups ("6 340", "6,340", "6340").
        $mappedTokens = @()
        $allDigitish = $true
        foreach ($t in $tokens) {
            if ($t -notmatch '\d') { $allDigitish = $false; break }
            $m = Convert-LookalikeDigits $t
            if ($m -notmatch "^[0-9][0-9,.']*$") { $allDigitish = $false; break }
            $mappedTokens += $m
        }
        if ($allDigitish) {
            $digits = (($mappedTokens -join '') -replace "[^0-9]", '')
            [void]$candidates.Add($digits)
            continue
        }
        # Case 2: label text mixed in ("RS 6340", "SIG: 6,340"): take digit-ish tokens one by one.
        foreach ($t in $tokens) {
            if ($t -notmatch '\d') { continue }
            $m = Convert-LookalikeDigits $t
            $m = $m.Trim(':', ';', '-', '=', '(', ')', '[', ']')
            if ($m -match "^[0-9][0-9,.']*$") {
                [void]$candidates.Add(($m -replace "[^0-9]", ''))
            }
        }
    }
    $best = $null
    foreach ($c in $candidates) {
        if ($c.Length -lt $MinDigits -or $c.Length -gt $MaxDigits) { continue }
        if ($best -eq $null -or $c.Length -gt $best.Length) { $best = $c }
    }
    if ($best -eq $null) { return $null }
    return [int64]$best
}

# Returns every (category, name, count) with Value == base * count. Typical (non-flagged) matches sort first.
function Find-Signature {
    param(
        [Parameter(Mandatory = $true)][int64]$Value,
        [Parameter(Mandatory = $true)]$Database,
        $EnabledCategories = $null   # PSCustomObject/hashtable of category -> bool; $null = all
    )
    $results = New-Object System.Collections.ArrayList
    $order = @($Database.categoryOrder)
    for ($ci = 0; $ci -lt $order.Count; $ci++) {
        $catName = [string]$order[$ci]
        if ($EnabledCategories -ne $null) {
            $flag = $EnabledCategories.$catName
            if ($flag -eq $false) { continue }
        }
        $cat = $Database.categories.$catName
        if ($cat -eq $null) { continue }
        $maxCount = [int]$cat.maxCount
        foreach ($e in @($cat.entries)) {
            $base = [int64]$e.base
            if ($base -le 0) { continue }
            if (($Value % $base) -ne 0) { continue }
            $count = [int]($Value / $base)
            # v1.3.0: per-ore cluster cap (clusterCap in signatures.json, our own data); other kinds: the category's maxCount
            $cap = $maxCount
            if ($e.PSObject.Properties['clusterCap'] -ne $null -and [int]$e.clusterCap -gt 0) { $cap = [math]::Min($maxCount, [int]$e.clusterCap) }
            if ($count -lt 1 -or $count -gt $cap) { continue }
            $unusual = ($count -gt [int]$e.typicalMax)
            [void]$results.Add([pscustomobject]@{
                    Category      = $catName
                    CategoryLabel = [string]$cat.label
                    CategoryRank  = $ci
                    Name          = [string]$e.name
                    Base          = $base
                    Count         = $count
                    Unusual       = $unusual
                    Confidence    = [string]$e.confidence
                    Note          = [string]$e.note
                })
        }
    }
    # typical counts first, then category priority, then smaller count
    $sorted = @($results | Sort-Object @{ Expression = { [int]$_.Unusual } }, CategoryRank, Count, Base)
    return $sorted
}

# OCR digit mix-ups seen on HUD fonts. Used only when the exact number matches nothing.
$script:DigitConfusions = @{
    '0' = @('8', '6', '9'); '1' = @('7', '4'); '2' = @('7'); '3' = @('8', '5', '9'); '4' = @('1')
    '5' = @('6', '3', '8', '9'); '6' = @('5', '8', '0'); '7' = @('1', '2'); '8' = @('3', '6', '0', '9', '5'); '9' = @('8', '3', '5', '0')
}

function Find-SignatureFuzzy {
    param(
        [Parameter(Mandatory = $true)][int64]$Value,
        [Parameter(Mandatory = $true)]$Database,
        $EnabledCategories = $null
    )
    $exact = @(Find-Signature -Value $Value -Database $Database -EnabledCategories $EnabledCategories)
    if ($exact.Count -gt 0 -and $exact[0] -ne $null) { return $exact }
    $digits = $Value.ToString()
    $results = New-Object System.Collections.ArrayList
    $seen = @{}
    for ($i = 0; $i -lt $digits.Length; $i++) {
        $orig = [string]$digits[$i]
        $subs = $script:DigitConfusions[$orig]
        if ($subs -eq $null) { continue }
        $rank = 0
        foreach ($d in $subs) {
            $rank++
            if ($i -eq 0 -and $d -eq '0') { continue }
            $variant = [int64]($digits.Substring(0, $i) + $d + $digits.Substring($i + 1))
            if ($seen.ContainsKey($variant)) { continue }
            $seen[$variant] = $true
            foreach ($x in @(Find-Signature -Value $variant -Database $Database -EnabledCategories $EnabledCategories)) {
                if ($x -eq $null) { continue }
                $x | Add-Member -NotePropertyName ReadAs -NotePropertyValue $Value -Force
                $x | Add-Member -NotePropertyName LikelyValue -NotePropertyValue $variant -Force
                $x | Add-Member -NotePropertyName GuessRank -NotePropertyValue $rank -Force
                [void]$results.Add($x)
            }
        }
    }
    # most common mix-ups first, then typical cluster sizes, then category priority
    return @($results | Sort-Object GuessRank, @{ Expression = { [int]$_.Unusual } }, CategoryRank, Count)
}

function Format-Number {
    param([int64]$Value)
    return $Value.ToString('N0', [System.Globalization.CultureInfo]::InvariantCulture)
}

# Turns matches into display lines: @( @{ Kind = 'primary'|'alt'|'raw'|'unknown'; Text = '...' } ... )
function Format-OverlayLines {
    param(
        [Parameter(Mandatory = $true)][int64]$Value,
        $MatchList,
        [int]$MaxResultLines = 4
    )
    $out = New-Object System.Collections.ArrayList
    $m = @($MatchList)
    if ($m.Count -eq 0 -or $m[0] -eq $null) {
        [void]$out.Add([pscustomobject]@{ Kind = 'unknown'; Text = 'Unknown signature' })
        [void]$out.Add([pscustomobject]@{ Kind = 'raw'; Text = ("{0} RS" -f (Format-Number $Value)) })
        return @($out)
    }
    $shown = 0
    foreach ($x in $m) {
        if ($shown -ge $MaxResultLines) { break }
        $label = $x.Name
        $label = "{0} x{1}" -f $label, $x.Count
        if ($x.PSObject.Properties['LikelyValue']) { $label = "~$label" }
        if ($x.Unusual) { $label += ' (big cluster)' }
        if ($x.Confidence -ne 'confirmed') { $label += ' (?)' }
        $kind = 'alt'
        if ($shown -eq 0) { $kind = 'primary' }
        elseif ($x.Category -ne $m[0].Category) { $label = "or $label" }
        [void]$out.Add([pscustomobject]@{ Kind = $kind; Text = $label })
        $shown++
    }
    if ($m.Count -gt $shown) {
        [void]$out.Add([pscustomobject]@{ Kind = 'alt'; Text = ("+{0} more possible" -f ($m.Count - $shown)) })
    }
    if ($m[0].PSObject.Properties['LikelyValue']) {
        [void]$out.Add([pscustomobject]@{ Kind = 'raw'; Text = ("read {0}, likely {1} RS" -f (Format-Number $Value), (Format-Number $m[0].LikelyValue)) })
    }
    else {
        [void]$out.Add([pscustomobject]@{ Kind = 'raw'; Text = ("{0} RS" -f (Format-Number $Value)) })
    }
    return @($out)
}
