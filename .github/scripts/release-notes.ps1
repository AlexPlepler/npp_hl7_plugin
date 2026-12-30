# Writes the README's "### <tag>" section (under "## Release notes") to -Out.
# Exit code 0 if a section was found, 1 if not.
param(
    [Parameter(Mandatory)] [string] $Tag,
    [Parameter(Mandatory)] [string] $Out,
    [string] $Readme = "README.md"
)

$lines = Get-Content -LiteralPath $Readme -Encoding UTF8
$inNotes = $false
$collecting = $false
$section = [System.Collections.Generic.List[string]]::new()

foreach ($line in $lines) {
    if ($line -match '^## ') {
        if ($collecting) { break }
        $inNotes = $line -match '^## Release notes\s*$'
        continue
    }
    if (-not $inNotes) { continue }
    if ($line -match '^### ') {
        if ($collecting) { break }
        $collecting = $line -match ('^### ' + [regex]::Escape($Tag) + '(\s|$)')
        continue
    }
    if ($collecting) { $section.Add($line) }
}

$text = ($section -join "`n").Trim()
if (-not $text) {
    Write-Host "No release notes for $Tag in $Readme"
    exit 1
}
Set-Content -LiteralPath $Out -Value $text -Encoding UTF8
Write-Host "Release notes for $Tag written to $Out"
exit 0
