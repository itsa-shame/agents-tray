# Chocolatey install/upgrade: unpacks the published app and hands it to deploy.ps1 (the same script
# the source installer uses). Package parameters: /Autostart /NoStatusLine /NoStart.
$ErrorActionPreference = 'Stop'
$toolsDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$payload = Join-Path $toolsDir 'agents-tray-win-x64.zip'

# Framework-dependent publish: the app needs the .NET 10 runtime with the Windows Desktop framework.
$runtimes = & dotnet --list-runtimes 2>$null
if (-not ($runtimes -match '^Microsoft\.WindowsDesktop\.App 10\.')) {
    throw 'Agents tray needs the .NET 10 Desktop Runtime (or the .NET 10 SDK): https://dotnet.microsoft.com/download/dotnet/10.0'
}

$params = Get-PackageParameters
$stage = Join-Path $env:TEMP ('agents-tray-' + [Guid]::NewGuid().ToString('N'))
try {
    Get-ChocolateyUnzip -FileFullPath $payload -Destination $stage -PackageName $env:ChocolateyPackageName | Out-Null
    $deploy = @{ Source = $stage }
    if ($params['Autostart']) { $deploy.Autostart = $true }
    if ($params['NoStatusLine']) { $deploy.NoStatusLine = $true }
    if ($params['NoStart']) { $deploy.NoStart = $true }
    & (Join-Path $toolsDir 'deploy.ps1') @deploy
}
finally {
    Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
}
# The files live in %LOCALAPPDATA%\Programs\AgentsTray now; the archive would only take space.
Remove-Item $payload -Force -ErrorAction SilentlyContinue
