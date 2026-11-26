# Chocolatey uninstall: status lines, Startup shortcut and installed files go; the data folder
# (%LOCALAPPDATA%\AgentsTray: settings, subscriptions, logs) stays.
$ErrorActionPreference = 'Stop'
$toolsDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
& (Join-Path $toolsDir 'deploy.ps1') -Uninstall
