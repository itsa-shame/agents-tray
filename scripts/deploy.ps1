<#
.SYNOPSIS
  Installs an already published Agents tray (see publish-windows.ps1) into
  %LOCALAPPDATA%\Programs\AgentsTray, registers its status-line helper in Claude Code's settings.json
  (and in the Antigravity CLI's, when that is installed) and starts it; or uninstalls it.
  Used by install.ps1; in the release archive this script is install.ps1 itself. See README.md.

.PARAMETER Source
  Folder with the published app and agents-tray-cli.exe (default: app\ beside this script, as in the
  release archive). Everything in it is copied, server\ (the server part of remote agents) included;
  an update removes the old files first, so server\ holds this version's archives only.

.PARAMETER Autostart
  Also put a shortcut into the user's Startup folder.

.PARAMETER NoStatusLine
  Do not touch Claude Code's or the Antigravity CLI's settings.json.

.PARAMETER NoStart
  Do not start the app after installing.

.PARAMETER Target
  Install somewhere else (default: %LOCALAPPDATA%\Programs\AgentsTray).

.PARAMETER Uninstall
  Remove the status lines, the Startup shortcut and the installed files (server\ with them). The data
  folder stays.
#>
[CmdletBinding(DefaultParameterSetName = 'Install')]
param(
    [Parameter(ParameterSetName = 'Install')][string]$Source = '',
    [Parameter(ParameterSetName = 'Install')][switch]$Autostart,
    [Parameter(ParameterSetName = 'Install')][switch]$NoStatusLine,
    [Parameter(ParameterSetName = 'Install')][switch]$NoStart,
    [Parameter(Mandatory, ParameterSetName = 'Uninstall')][switch]$Uninstall,
    [string]$Target = (Join-Path $env:LOCALAPPDATA 'Programs\AgentsTray')
)

$ErrorActionPreference = 'Stop'
# Windows PowerShell leaves $PSScriptRoot empty in parameter defaults, so the default is set here.
if (-not $Source) { $Source = Join-Path $PSScriptRoot 'app' }
$appExe = Join-Path $Target 'agents-tray.exe'
$cliExe = Join-Path $Target 'agents-tray-cli.exe'
$parking = Join-Path $Target '.replaced'
$shortcut = Join-Path ([Environment]::GetFolderPath('Startup')) 'Agents tray.lnk'

# Ask a running copy to quit (it removes its tray icon), then wait for it.
function Stop-App {
    if (Test-Path $appExe) {
        $exit = Start-Process -FilePath $appExe -ArgumentList '--exit' -PassThru
        [void]$exit.WaitForExit(15000)
    }
    # The backend goes with the app (asked to on its exit, else a few seconds after its last client).
    foreach ($process in Get-Process -Name 'agents-tray', 'agents-tray-backend' -ErrorAction SilentlyContinue) {
        if ($process.Path -and -not $process.Path.StartsWith($Target, [StringComparison]::OrdinalIgnoreCase)) { continue }
        if (-not $process.WaitForExit(5000)) {
            Write-Warning "$($process.ProcessName) (pid $($process.Id)) did not exit; stopping it."
            $process.Kill()
        }
    }
    # Mutagen's daemon (folder mappings) goes with the backend, a killed one too (a job ends it); one left over by an
    # older build is ended here. Only the tray's own: its executable lives in the tray's data folder.
    $mutagen = Join-Path $env:LOCALAPPDATA 'AgentsTray\mutagen\'
    foreach ($process in Get-Process -Name 'mutagen' -ErrorAction SilentlyContinue) {
        if ($process.Path -and $process.Path.StartsWith($mutagen, [StringComparison]::OrdinalIgnoreCase)) {
            Write-Warning "Mutagen's daemon of the tray (pid $($process.Id)) is still running; stopping it."
            $process.Kill()
        }
    }
}

# Every agent started from the tray keeps an agents-tray-cli process (and its DLLs) loaded. Loaded
# files cannot be overwritten or deleted, but they can be moved: park them in .replaced\ so new
# copies can be written; the running processes keep using the parked ones. Everything else goes, so
# files of an older version do not linger.
function Clear-Target {
    if (Test-Path $parking) {
        Get-ChildItem $parking -File | ForEach-Object { Remove-Item $_.FullName -Force -ErrorAction SilentlyContinue }
    }
    if (-not (Test-Path $Target)) { return }
    $stamp = Get-Date -Format 'yyyyMMddHHmmss'
    foreach ($file in Get-ChildItem $Target -File -Recurse | Where-Object { -not $_.FullName.StartsWith($parking) }) {
        try {
            Remove-Item $file.FullName -Force
        }
        catch {
            New-Item -ItemType Directory -Force $parking | Out-Null
            Move-Item $file.FullName (Join-Path $parking "$($file.Name).$stamp") -Force
            Write-Host "In use, parked: $($file.Name)"
        }
    }
}

function Test-AgyInstalled {
    return (Test-Path (Join-Path $env:USERPROFILE '.gemini\antigravity-cli')) -or
        (Test-Path (Join-Path $env:LOCALAPPDATA 'agy\bin\agy.exe')) -or [bool](Get-Command agy -ErrorAction SilentlyContinue)
}

# The Startup shortcut belongs to an install only when it points at that install's app (a test
# install into another -Target must not take the real one away).
function Remove-OwnShortcut {
    if (-not (Test-Path $shortcut)) { return }
    $link = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut)
    if ($link.TargetPath -and [string]::Equals($link.TargetPath, $appExe, [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item $shortcut -Force
        Write-Host "Removed $shortcut"
    }
}

# The client is NativeAOT and needs no runtime; the CLI and the backend are framework-dependent: they need the .NET 10
# runtime (the .NET 10 SDK and the Desktop Runtime carry it too).
function Assert-DotnetRuntime {
    $help = 'Agents tray needs the .NET 10 Runtime: winget install Microsoft.DotNet.Runtime.10 (or https://dotnet.microsoft.com/download/dotnet/10.0).'
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw $help }
    $runtimes = & dotnet --list-runtimes 2>$null
    if (-not ($runtimes -match '^Microsoft\.NETCore\.App 10\.')) { throw $help }
}

function Invoke-Cli([string[]]$Arguments, [string]$What) {
    & $cliExe @Arguments
    if ($LASTEXITCODE -ne 0) { Write-Warning "$What (exit code $LASTEXITCODE)." }
}

if ($Uninstall) {
    Stop-App
    if (Test-Path $cliExe) {
        Invoke-Cli @('uninstall-statusline') 'The status line was not removed'
        Invoke-Cli @('uninstall-statusline', '--agent', 'antigravity') 'The Antigravity status line was not removed'
    }
    Remove-OwnShortcut
    Clear-Target
    $left = @(Get-ChildItem $Target -File -Recurse -ErrorAction SilentlyContinue)
    if ($left.Count -eq 0) {
        Remove-Item $Target -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host "Removed $Target"
    }
    else {
        Write-Warning "$($left.Count) files in $Target are still used by running agents; delete the folder after they exit."
    }
    return
}

if (-not (Test-Path (Join-Path $Source 'agents-tray.exe'))) { throw "No agents-tray.exe in $Source" }
Assert-DotnetRuntime
Stop-App
Clear-Target
New-Item -ItemType Directory -Force $Target | Out-Null
Get-ChildItem $Source | Copy-Item -Destination $Target -Recurse -Force
# Files from a downloaded archive carry the "from the internet" mark, and SmartScreen would stop the
# unsigned app at its first start.
Get-ChildItem $Target -Recurse -File | Unblock-File
Write-Host "Installed into $Target"

if (-not $NoStatusLine) {
    Invoke-Cli @('install-statusline') 'The status line was not installed'
    # The Antigravity CLI reports its sessions and quota the same way; only when it is installed.
    if (Test-AgyInstalled) {
        Invoke-Cli @('install-statusline', '--agent', 'antigravity') 'The Antigravity status line was not installed'
    }
}

if ($Autostart) {
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut($shortcut)
    $link.TargetPath = $appExe
    $link.WorkingDirectory = $Target
    $link.Save()
    Write-Host "Autostart shortcut: $shortcut"
}

if (-not $NoStart) {
    # Through Explorer, so the app gets the user's normal environment (and a normal, not elevated,
    # token) even when this runs inside a Claude Code session or an elevated package manager; Claude
    # Code's CLAUDE_CODE_* variables must not reach new agents.
    Start-Process -FilePath explorer.exe -ArgumentList "`"$appExe`""
}
