<#
.SYNOPSIS
  Publishes Agents tray for Windows into one folder: the MAUI app (agents-tray.exe), its helper
  agents-tray-cli.exe and the backend agents-tray-backend.exe the app starts. Used by install.ps1 and
  package-windows.ps1.

.PARAMETER Output
  Folder to publish into (created if missing).
#>
param([Parameter(Mandatory)][string]$Output)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

# The MAUI app: unpackaged, carrying the Windows App SDK; the .NET runtime is shared with the CLI.
dotnet publish (Join-Path $repo 'frontend\maui\src\AgentsTray.App.Windows\AgentsTray.App.Windows.csproj') -c Release `
    -p:RuntimeIdentifier=win-x64 `
    --self-contained false -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -p:PublishReadyToRun=true `
    -o $Output --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed for the app' }
dotnet publish (Join-Path $repo 'backend\src\AgentsTray.Cli\AgentsTray.Cli.csproj') -c Release -r win-x64 `
    --self-contained false -p:PublishReadyToRun=true -o $Output --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed for the CLI' }
dotnet publish (Join-Path $repo 'backend\src\AgentsTray.BackendHost\AgentsTray.BackendHost.csproj') -c Release -r win-x64 `
    --self-contained false -p:PublishReadyToRun=true -o $Output --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed for the backend' }
