<#
.SYNOPSIS
  Installs an already published Agents Toolkit (see publish-windows.ps1) into
  %LOCALAPPDATA%\Programs\AgentsToolkit, registers its status-line helper in Claude Code's settings.json
  (and in the Antigravity CLI's, when that is installed) and starts it; or uninstalls it.
  Used by install.ps1; in the release archive this script is install.ps1 itself. See README.md.

.PARAMETER Source
  Folder with the published app and agents-toolkit-cli.exe (default: app\ beside this script, as in the
  release archive). Everything in it is copied, server\ (the server part of remote agents) included;
  an update removes the old files first, so server\ holds this version's archives only.

.PARAMETER Autostart
  Also put a shortcut into the user's Startup folder.

.PARAMETER NoStatusLine
  Do not touch Claude Code's or the Antigravity CLI's settings.json.

.PARAMETER NoStart
  Do not start the app after installing.

.PARAMETER Target
  Install somewhere else (default: %LOCALAPPDATA%\Programs\AgentsToolkit).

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
    [string]$Target = (Join-Path $env:LOCALAPPDATA 'Programs\AgentsToolkit')
)

$ErrorActionPreference = 'Stop'
# Windows PowerShell leaves $PSScriptRoot empty in parameter defaults, so the default is set here.
if (-not $Source) { $Source = Join-Path $PSScriptRoot 'app' }
$appExe = Join-Path $Target 'agents-toolkit.exe'
$cliExe = Join-Path $Target 'agents-toolkit-cli.exe'
$shortcut = Join-Path ([Environment]::GetFolderPath('Startup')) 'Agents Toolkit.lnk'
# The app was Agents Tray until 0.13.0: an install into the usual place takes over from the one there.
$usualTarget = Join-Path $env:LOCALAPPDATA 'Programs\AgentsToolkit'
$oldTarget = Join-Path $env:LOCALAPPDATA 'Programs\AgentsTray'
$oldShortcut = Join-Path ([Environment]::GetFolderPath('Startup')) 'Agents Tray.lnk'

# Ask a running copy to quit (it removes its tray icon), then wait for it.
function Stop-App([string]$Folder = $Target, [string]$Name = 'agents-toolkit') {
    $exe = Join-Path $Folder "$Name.exe"
    if (Test-Path $exe) {
        $exit = Start-Process -FilePath $exe -ArgumentList '--exit' -PassThru
        [void]$exit.WaitForExit(15000)
    }
    # The backend goes with the app (asked to on its exit, else a few seconds after its last client).
    foreach ($process in Get-Process -Name $Name, "$Name-backend" -ErrorAction SilentlyContinue) {
        if ($process.Path -and -not $process.Path.StartsWith($Folder, [StringComparison]::OrdinalIgnoreCase)) { continue }
        if (-not $process.WaitForExit(5000)) {
            Write-Warning "$($process.ProcessName) (pid $($process.Id)) did not exit; stopping it."
            $process.Kill()
        }
    }
    # Mutagen's daemon (folder mappings) goes with the backend, a killed one too (a job ends it); one left over by an
    # older build is ended here. Only the tray's own: its executable lives in the tray's data folder.
    foreach ($process in Get-Process -Name 'mutagen' -ErrorAction SilentlyContinue) {
        foreach ($data in 'AgentsToolkit', 'AgentsTray') {
            $mutagen = Join-Path $env:LOCALAPPDATA "$data\mutagen\"
            if ($process.Path -and $process.Path.StartsWith($mutagen, [StringComparison]::OrdinalIgnoreCase)) {
                Write-Warning "Mutagen's daemon of the tray (pid $($process.Id)) is still running; stopping it."
                $process.Kill()
            }
        }
    }
}

# Every agent started from the tray keeps an agents-toolkit-cli process (and its DLLs) loaded. Loaded
# files cannot be overwritten or deleted, but they can be moved: park them in .replaced\ so new
# copies can be written; the running processes keep using the parked ones. Everything else goes, so
# files of an older version do not linger.
function Clear-Target([string]$Folder = $Target) {
    $parking = Join-Path $Folder '.replaced'
    if (Test-Path $parking) {
        Get-ChildItem $parking -File | ForEach-Object { Remove-Item $_.FullName -Force -ErrorAction SilentlyContinue }
    }
    if (-not (Test-Path $Folder)) { return }
    $stamp = Get-Date -Format 'yyyyMMddHHmmss'
    foreach ($file in Get-ChildItem $Folder -File -Recurse | Where-Object { -not $_.FullName.StartsWith($parking) }) {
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

# Whether this install takes over from an Agents Tray in its usual place.
function Test-OldInstall {
    return [string]::Equals($Target.TrimEnd('\'), $usualTarget, [StringComparison]::OrdinalIgnoreCase) -and
        (Test-Path (Join-Path $oldTarget 'agents-tray.exe'))
}

# The old app's files and Startup shortcut. Its data folder stays: the new app goes on in it. What running agents still
# hold stays parked until the folder is deleted.
function Remove-OldInstall {
    Clear-Target $oldTarget
    if (Test-Path $oldShortcut) { Remove-Item $oldShortcut -Force }
    if (@(Get-ChildItem $oldTarget -File -Recurse -Force -ErrorAction SilentlyContinue).Count -eq 0) {
        Remove-Item $oldTarget -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host "Removed Agents Tray from $oldTarget"
    }
    else {
        Write-Host "Some files in $oldTarget are still used by running agents; delete the folder after they exit."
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
    $help = 'Agents Toolkit needs the .NET 10 Runtime: winget install Microsoft.DotNet.Runtime.10 (or https://dotnet.microsoft.com/download/dotnet/10.0).'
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

if (-not (Test-Path (Join-Path $Source 'agents-toolkit.exe'))) { throw "No agents-toolkit.exe in $Source" }
Assert-DotnetRuntime
$takesOver = Test-OldInstall
if ($takesOver) {
    # Autostart goes over with the app.
    if (Test-Path $oldShortcut) { $Autostart = $true }
    Stop-App $oldTarget 'agents-tray'
}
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

if ($takesOver) { Remove-OldInstall }

if (-not $NoStart) {
    # Through Explorer, so the app gets the user's normal environment (and a normal, not elevated,
    # token) even when this runs inside a Claude Code session or an elevated package manager; Claude
    # Code's CLAUDE_CODE_* variables must not reach new agents.
    Start-Process -FilePath explorer.exe -ArgumentList "`"$appExe`""
}
