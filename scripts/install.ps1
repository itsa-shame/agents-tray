<#
.SYNOPSIS
  Builds Agents Toolkit for Windows from this clone and installs it into
  %LOCALAPPDATA%\Programs\AgentsToolkit (publish-windows.ps1 + deploy.ps1; the server part of remote
  agents in server\, built through Git for Windows' bash): registers its status-line helper in Claude
  Code's settings.json (and in the Antigravity CLI's, when that is installed) and starts it. See README.md.

.PARAMETER Autostart
  Also put a shortcut into the user's Startup folder.

.PARAMETER NoStatusLine
  Do not touch Claude Code's or the Antigravity CLI's settings.json.

.PARAMETER NoStart
  Do not start the app after installing.

.PARAMETER Target
  Install somewhere else (default: %LOCALAPPDATA%\Programs\AgentsToolkit).
#>
param(
    [switch]$Autostart,
    [switch]$NoStatusLine,
    [switch]$NoStart,
    [string]$Target = (Join-Path $env:LOCALAPPDATA 'Programs\AgentsToolkit')
)

$ErrorActionPreference = 'Stop'
$stage = Join-Path ([IO.Path]::GetTempPath()) ('agents-toolkit-publish-' + [Guid]::NewGuid().ToString('N'))
try {
    & (Join-Path $PSScriptRoot 'publish-windows.ps1') -Output $stage
    & (Join-Path $PSScriptRoot 'deploy.ps1') -Source $stage -Target $Target `
        -Autostart:$Autostart -NoStatusLine:$NoStatusLine -NoStart:$NoStart
}
finally {
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue }
}
