<#
.SYNOPSIS
  Builds the Chocolatey package of Agents tray: publishes the Windows app and CLI
  (publish-windows.ps1), puts them as a zip into the package's tools\ next to deploy.ps1 and runs
  `choco pack`. The version is <Version> from Directory.Build.props.

.PARAMETER OutDir
  Where the .nupkg goes (default: out\ in the repository).

.PARAMETER Tag
  The git tag being released (default: GITHUB_REF_NAME in GitHub Actions tag runs, else empty); it must be
  v<Version>. (CI does not pass it: Windows PowerShell drops an empty "" argument to a native program.)
#>
param(
    [string]$OutDir = (Join-Path (Split-Path -Parent $PSScriptRoot) 'out'),
    [string]$Tag = $(if ($env:GITHUB_REF_TYPE -eq 'tag') { $env:GITHUB_REF_NAME } else { '' })
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$id = 'agents-tray'

[xml]$props = Get-Content -Raw (Join-Path $repo 'Directory.Build.props')
$version = @($props.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ })[0]
if (-not $version) { throw 'No <Version> in Directory.Build.props' }
if ($Tag) {
    if ($Tag -notmatch '^v(\d+\.\d+\.\d+)$') { throw "Tag '$Tag' is not vX.Y.Z" }
    if ($Matches[1] -ne $version) { throw "Tag $Tag does not match <Version>$version</Version> in Directory.Build.props" }
}

$work = Join-Path $OutDir 'package'
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
$payload = Join-Path $work 'payload'
$choco = Join-Path $work 'choco'
$tools = Join-Path $choco 'tools'
New-Item -ItemType Directory -Force $tools | Out-Null

& (Join-Path $PSScriptRoot 'publish-windows.ps1') -Output $payload

Copy-Item (Join-Path $repo "packaging\choco\$id.nuspec") $choco
Copy-Item (Join-Path $repo 'packaging\choco\tools\*') $tools
Copy-Item (Join-Path $PSScriptRoot 'deploy.ps1') $tools
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($payload, (Join-Path $tools "$id-win-x64.zip"), 'Optimal', $false)

choco pack (Join-Path $choco "$id.nuspec") --version $version --outputdirectory $OutDir --limit-output
if ($LASTEXITCODE -ne 0) { throw "choco pack failed (exit code $LASTEXITCODE)" }
Remove-Item $work -Recurse -Force
Get-ChildItem $OutDir -Filter "$id.*.nupkg" | Sort-Object LastWriteTime | Select-Object -Last 1 |
    ForEach-Object { Write-Host "Package: $($_.FullName)" }
