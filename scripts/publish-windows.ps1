<#
.SYNOPSIS
  Publishes Agents Toolkit for Windows into one folder: the WinUI client (agents-toolkit.exe, NativeAOT, carrying the Windows
  App SDK), its helper agents-toolkit-cli.exe, the backend agents-toolkit-backend.exe the client starts, and in server\ the
  server part of remote agents for Linux x64 and arm64 (scripts/package-linux-server.sh, run through Git for Windows'
  bash). Used by install.ps1 and package-windows.ps1.

.PARAMETER Output
  Folder to publish into (created if missing).
#>
param([Parameter(Mandatory)][string]$Output)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

# Git for Windows' bash: bin\bash.exe of the Git install that git.exe belongs to (the launcher that puts Git's own tools,
# GNU tar among them, first on PATH), else the default install folder. Never `bash` from PATH: that may be WSL's
# System32\bash.exe, which would build in a Linux distribution with another SDK, or none.
function Find-GitBash {
    $roots = @()
    $git = Get-Command git.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($git) {
        $folder = Split-Path -Parent $git.Source
        for ($i = 0; $i -lt 3 -and $folder; $i++) {
            $roots += $folder
            $folder = Split-Path -Parent $folder
        }
    }
    $roots += Join-Path $env:ProgramFiles 'Git'
    foreach ($root in $roots) {
        $bash = Join-Path $root 'bin\bash.exe'
        if ((Test-Path $bash) -and (Test-Path (Join-Path $root 'usr\bin'))) { return $bash }
    }
    throw ('The server part of remote agents is built by scripts/package-linux-server.sh, which needs Git for Windows'' ' +
        'bash (bin\bash.exe beside git.exe). Install Git for Windows (winget install Git.Git) and run this again.')
}

# NativeAOT links with the MSVC tools; the IL compiler finds them through vswhere, which it calls from PATH.
$installer = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
if ((Test-Path (Join-Path $installer 'vswhere.exe')) -and ($env:PATH -notlike "*$installer*")) {
    $env:PATH = "$installer;$env:PATH"
}
# Found before the long publishes, so a machine without it fails at once.
$bash = Find-GitBash

# The client: NativeAOT (no .NET runtime to load), unpackaged, carrying the Windows App SDK.
dotnet publish (Join-Path $repo 'frontend\windows\src\AgentsToolkit.WinUI\AgentsToolkit.WinUI.csproj') -c Release `
    -r win-x64 -p:Platform=x64 -o $Output --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed for the client' }
# The helpers run on the shared .NET runtime.
dotnet publish (Join-Path $repo 'backend\src\AgentsToolkit.Cli\AgentsToolkit.Cli.csproj') -c Release -r win-x64 `
    --self-contained false -p:PublishReadyToRun=true -o $Output --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed for the CLI' }
# Mutagen's ssh and scp: the CLI under those names in mutagen-ssh\ (a folder mapping needs both: scp installs its agent).
foreach ($shim in 'ssh.exe', 'scp.exe') {
    if (-not (Test-Path (Join-Path $Output "mutagen-ssh\$shim"))) { throw "the CLI's publish has no mutagen-ssh\$shim" }
}
# The IDE plugins go beside the backend (plugins\): built first, so the backend's publish carries them.
& (Join-Path $PSScriptRoot 'build-ide-plugins.ps1')
dotnet publish (Join-Path $repo 'backend\src\AgentsToolkit.BackendHost\AgentsToolkit.BackendHost.csproj') -c Release -r win-x64 `
    --self-contained false -p:PublishReadyToRun=true -o $Output --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed for the backend' }

# The server part of remote agents (docs/remote-agents/PLAN.md, decision 23): both architectures' archives in server\
# beside the backend, which setup sends to a server. Built from this checkout like the rest, so its build string (the
# SDK's <Version>+<commit>) is the backend's. One script writes the archive's layout, modes and owner on every OS.
$script = (Join-Path $PSScriptRoot 'package-linux-server.sh') -replace '\\', '/'
$full = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$server = (Join-Path $full 'server') -replace '\\', '/'
foreach ($arch in 'x64', 'arm64') {
    & $bash $script $server $arch
    if ($LASTEXITCODE -ne 0) { throw "scripts/package-linux-server.sh failed for linux-$arch" }
}
