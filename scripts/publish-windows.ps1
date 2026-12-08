<#
.SYNOPSIS
  Publishes Agents tray for Windows into one folder: the WinUI client (agents-tray.exe, NativeAOT, carrying the Windows
  App SDK), its helper agents-tray-cli.exe and the backend agents-tray-backend.exe the client starts. Used by
  install.ps1 and package-windows.ps1.

.PARAMETER Output
  Folder to publish into (created if missing).
#>
param([Parameter(Mandatory)][string]$Output)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

# NativeAOT links with the MSVC tools; the IL compiler finds them through vswhere, which it calls from PATH.
$installer = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
if ((Test-Path (Join-Path $installer 'vswhere.exe')) -and ($env:PATH -notlike "*$installer*")) {
    $env:PATH = "$installer;$env:PATH"
}

# The client: NativeAOT (no .NET runtime to load), unpackaged, carrying the Windows App SDK.
dotnet publish (Join-Path $repo 'frontend\windows\src\AgentsTray.WinUI\AgentsTray.WinUI.csproj') -c Release `
    -r win-x64 -p:Platform=x64 -o $Output --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed for the client' }
# The helpers run on the shared .NET runtime.
dotnet publish (Join-Path $repo 'backend\src\AgentsTray.Cli\AgentsTray.Cli.csproj') -c Release -r win-x64 `
    --self-contained false -p:PublishReadyToRun=true -o $Output --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed for the CLI' }
# The JetBrains plugin goes beside the backend (helpers\): built first, so the backend's publish carries it.
# The Store's python3 / python aliases (WindowsApps) only offer to install Python: skipped.
$python = Get-Command python, python3 -CommandType Application -ErrorAction SilentlyContinue |
    Where-Object { $_.Source -notlike '*\WindowsApps\*' } | Select-Object -First 1
if ($python) {
    & $python.Source -I (Join-Path $repo 'helpers\jetbrains\build.py')
    if ($LASTEXITCODE -ne 0) { Write-Warning 'The JetBrains plugin did not build: JetBrains IDEs cannot get it from this build.' }
} else {
    Write-Warning 'No Python: the JetBrains plugin is not built, JetBrains IDEs cannot get it from this build.'
}
dotnet publish (Join-Path $repo 'backend\src\AgentsTray.BackendHost\AgentsTray.BackendHost.csproj') -c Release -r win-x64 `
    --self-contained false -p:PublishReadyToRun=true -o $Output --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed for the backend' }
