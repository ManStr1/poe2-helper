# Checks that the tag matches <Version> and writes the CHANGELOG section of that version to -Out.
param([Parameter(Mandatory)][string]$Tag, [Parameter(Mandatory)][string]$Out)
$ErrorActionPreference = 'Stop'

$version = $Tag.TrimStart('v')
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

$project = [IO.File]::ReadAllText((Join-Path $root 'src/PoeHelper.App/PoeHelper.App.csproj'))
$projectVersion = [regex]::Match($project, '<Version>([^<]*)</Version>').Groups[1].Value
if ($projectVersion -ne $version) { throw "Tag $Tag does not match <Version>$projectVersion</Version> in PoeHelper.App.csproj" }

$lines = [Collections.Generic.List[string]]([IO.File]::ReadAllText((Join-Path $root 'CHANGELOG.md')) -split '\r?\n')
$start = $lines.FindIndex([Predicate[string]] { param($l) $l -match "^## $([regex]::Escape($version))(\s|$)" })
if ($start -lt 0) { throw "CHANGELOG.md has no '## $version' section" }
$end = $lines.FindIndex($start + 1, [Predicate[string]] { param($l) $l -match '^## ' })
if ($end -lt 0) { $end = $lines.Count }
$notes = ($lines.GetRange($start + 1, $end - $start - 1) -join "`n").Trim()
[IO.File]::WriteAllText($Out, $notes, (New-Object System.Text.UTF8Encoding($false)))
