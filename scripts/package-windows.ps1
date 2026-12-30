<#
.SYNOPSIS
  Builds the Windows release archive of Agents Toolkit: agents-toolkit-<version>-win-x64.zip holding the
  published app, CLI and backend in app\, with the server part of remote agents in app\server\
  (publish-windows.ps1; it needs Git for Windows' bash), and the installer install.ps1 (deploy.ps1, which
  installs from the app\ beside it). The version is <Version> from common/Directory.Build.props.

.PARAMETER OutDir
  Where the archive goes (default: out\ in the repository).

.PARAMETER Tag
  The git tag being released (default: GITHUB_REF_NAME in GitHub Actions tag runs, else empty); it must be
  win/<Version>. (CI does not pass it: Windows PowerShell drops an empty "" argument to a native program.)
#>
param(
    [string]$OutDir = (Join-Path (Split-Path -Parent $PSScriptRoot) 'out'),
    [string]$Tag = $(if ($env:GITHUB_REF_TYPE -eq 'tag') { $env:GITHUB_REF_NAME } else { '' })
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

[xml]$props = Get-Content -Raw (Join-Path $repo 'common/Directory.Build.props')
$version = @($props.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ })[0]
if (-not $version) { throw 'No <Version> in common/Directory.Build.props' }
if ($Tag) {
    if ($Tag -notmatch '^win/(\d+\.\d+\.\d+)$') { throw "Tag '$Tag' is not win/X.Y.Z" }
    if ($Matches[1] -ne $version) { throw "Tag $Tag does not match <Version>$version</Version> in common/Directory.Build.props" }
}

$name = "agents-toolkit-$version-win-x64"
$stage = Join-Path ([IO.Path]::GetTempPath()) ('agents-toolkit-package-' + [Guid]::NewGuid().ToString('N'))
try {
    & (Join-Path $PSScriptRoot 'publish-windows.ps1') -Output (Join-Path $stage 'app')
    Copy-Item (Join-Path $PSScriptRoot 'deploy.ps1') (Join-Path $stage 'install.ps1')

    New-Item -ItemType Directory -Force $OutDir | Out-Null
    $archive = Join-Path $OutDir "$name.zip"
    if (Test-Path $archive) { Remove-Item $archive -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, $archive, 'Optimal', $false)
    Write-Host "Archive: $archive"
}
finally {
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue }
}
