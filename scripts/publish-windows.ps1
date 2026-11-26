<#
.SYNOPSIS
  Publishes Agents tray for Windows into one folder: the MAUI app (agents-tray.exe) and its helper
  agents-tray-cli.exe. Used by install.ps1 and package-windows.ps1.

.PARAMETER Output
  Folder to publish into (created if missing).
#>
param([Parameter(Mandatory)][string]$Output)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

# The MAUI app: unpackaged, carrying the Windows App SDK; the .NET runtime is shared with the CLI.
# Only the Windows target is built, so restore does not look for a Mac Catalyst runtime for win-x64.
dotnet publish (Join-Path $repo 'src\AgentsTray.App\AgentsTray.App.csproj') -f net10.0-windows10.0.19041.0 -c Release `
    -p:AgentsTrayTargets=net10.0-windows10.0.19041.0 -p:RuntimeIdentifier=win-x64 `
    --self-contained false -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -p:PublishReadyToRun=true `
    -o $Output --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed for the app' }
dotnet publish (Join-Path $repo 'src\AgentsTray.Cli\AgentsTray.Cli.csproj') -c Release -r win-x64 `
    --self-contained false -p:PublishReadyToRun=true -o $Output --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed for the CLI' }
