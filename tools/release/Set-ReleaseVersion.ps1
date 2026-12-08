# Sets <Version> in the app project and turns the unreleased CHANGELOG section into "## <version> - <date>".
param([Parameter(Mandatory)][string]$Version)
$ErrorActionPreference = 'Stop'

$Version = $Version.Trim().TrimStart('v')
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version must look like 1.2.3, got '$Version'" }
if (git tag --list "v$Version") { throw "Tag v$Version already exists" }

$utf8 = New-Object System.Text.UTF8Encoding($false)
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

$changelog = Join-Path $root 'CHANGELOG.md'
$lines = [Collections.Generic.List[string]]([IO.File]::ReadAllText($changelog) -split '\r?\n')
$start = $lines.FindIndex([Predicate[string]] { param($l) $l -match '^## ' })
if ($start -lt 0 -or $lines[$start] -match '^## \d') { throw 'CHANGELOG.md has no unreleased section at the top' }
$end = $lines.FindIndex($start + 1, [Predicate[string]] { param($l) $l -match '^## ' })
if ($end -lt 0) { $end = $lines.Count }
if (-not ($lines.GetRange($start + 1, $end - $start - 1) | Where-Object { $_ -match '^\s*-' })) { throw 'The unreleased section is empty' }
$lines[$start] = "## $Version $([char]0x2014) $((Get-Date).ToString('dd.MM.yyyy'))"

$project = Join-Path $root 'src/PoeHelper.App/PoeHelper.App.csproj'
$text = [IO.File]::ReadAllText($project)
if ($text -notmatch '<Version>[^<]*</Version>') { throw "No <Version> in $project" }

[IO.File]::WriteAllText($project, ($text -replace '<Version>[^<]*</Version>', "<Version>$Version</Version>"), $utf8)
[IO.File]::WriteAllText($changelog, ($lines -join "`n"), $utf8)
"Version set to $Version"
