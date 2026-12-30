<#
.SYNOPSIS
  Starts a fresh Debian or Ubuntu server in Docker for trying remote agents by hand: openssh-server, a login in the
  sudo group with a new random password, and host keys of its own. Prints the address, port, login, password and the
  host key's fingerprint to give to Add machine (or Add subscription, A new server). Any container this script started
  before under the same name is removed first, so each run is a new machine.
.PARAMETER Base
  The base image: a Debian or Ubuntu release (default ubuntu:24.04; debian:12-slim, ubuntu:26.04...).
.PARAMETER Port
  The port on this computer that leads to the server's SSH (default 2222).
.PARAMETER Listen
  The address the port is open on (default 127.0.0.1: this computer only; 0.0.0.0 lets other machines in, a virtual
  machine for one, with the password printed here).
.PARAMETER Name
  The container's name (default agents-toolkit-test-server).
.PARAMETER User
  The login (default admin). Its sudo asks for its password.
.PARAMETER Remove
  Only remove the container.
.EXAMPLE
  .\scripts\test-server.ps1
.EXAMPLE
  .\scripts\test-server.ps1 -Base debian:12-slim -Port 2223 -Name agents-toolkit-debian
#>
param(
    [string]$Base = 'ubuntu:24.04',
    [ValidateRange(1, 65535)][int]$Port = 2222,
    [string]$Listen = '127.0.0.1',
    [ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9_.-]*$')][string]$Name = 'agents-toolkit-test-server',
    [ValidatePattern('^[a-z_][a-z0-9_-]{0,31}$')][string]$User = 'admin',
    [switch]$Remove
)
$ErrorActionPreference = 'Stop'

# Two CPUs and 2 GiB: a server of modest size, as the tray's minimum asks; this computer keeps the rest.
$Cpus = '2'
$Memory = '2g'
$ReadyTimeoutSeconds = 60
$PasswordLength = 20
# Letters and digits without look-alikes (0/O, 1/l/I): the password is read off the console.
$PasswordAlphabet = 'abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789'

function Invoke-Docker {
    <# Runs docker with these arguments; a failure stops the script with what was being done. #>
    param([string]$What, [string[]]$Arguments)
    & docker @Arguments
    if ($LASTEXITCODE -ne 0) { throw "docker could not $What (exit $LASTEXITCODE)." }
}

function Test-ContainerExists {
    param([string]$ContainerName)
    $found = & docker ps -a --filter "name=^/$ContainerName$" --format '{{.Names}}'
    if ($LASTEXITCODE -ne 0) { throw 'docker could not list the containers.' }
    return [bool]$found
}

function New-Password {
    $bytes = New-Object byte[] $PasswordLength
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $random.GetBytes($bytes) } finally { $random.Dispose() }
    return -join ($bytes | ForEach-Object { $PasswordAlphabet[$_ % $PasswordAlphabet.Length] })
}

function Wait-SshBanner {
    <# Until the port answers with an SSH banner: Docker's port forwarding accepts a connection before sshd listens. #>
    param([string]$HostName, [int]$HostPort, [int]$TimeoutSeconds)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        $client = New-Object Net.Sockets.TcpClient
        try {
            $client.Connect($HostName, $HostPort)
            $stream = $client.GetStream()
            $stream.ReadTimeout = 2000
            $buffer = New-Object byte[] 64
            $read = $stream.Read($buffer, 0, $buffer.Length)
            if ($read -gt 0 -and [Text.Encoding]::ASCII.GetString($buffer, 0, $read).StartsWith('SSH-')) { return }
        }
        catch { }
        finally { $client.Close() }
        Start-Sleep -Milliseconds 500
    }
    throw "The server did not answer on ${HostName}:$HostPort within $TimeoutSeconds s (docker logs $Name)."
}

# Windows PowerShell turns a native program's stderr into errors once it is redirected: asked without 'Stop'.
$running = $false
try {
    $ErrorActionPreference = 'Continue'
    & docker version --format '{{.Server.Version}}' *> $null
    $running = $LASTEXITCODE -eq 0
}
catch { $running = $false }
finally { $ErrorActionPreference = 'Stop' }
if (-not $running) { throw 'Docker is not running (or docker is not on PATH): start Docker and run this again.' }

if (Test-ContainerExists $Name) {
    Write-Host "Removing the previous container $Name..."
    Invoke-Docker 'remove the previous container' @('rm', '-f', $Name) | Out-Null
}
if ($Remove) { Write-Host 'Removed.'; return }

$image = 'agents-toolkit-test-server:' + ($Base -replace '[^a-zA-Z0-9_.-]', '-')
Write-Host "Building $image from $Base (the first time takes a minute)..."
# Docker's own progress stays on the console: a failed apt shows why.
Invoke-Docker 'build the image' @('build', '--tag', $image, '--build-arg', "BASE=$Base",
    (Join-Path $PSScriptRoot 'test-server'))

Write-Host "Starting $Name..."
# Docker's default seccomp profile refuses new namespaces, which Codex's sandbox (bubblewrap) makes for every command
# it runs: without it Codex says its commands are blocked by the environment.
Invoke-Docker 'start the container (is the port taken?)' @('run', '--detach', '--name', $Name,
    '--hostname', 'test-server', '--publish', "${Listen}:${Port}:22", '--cpus', $Cpus, '--memory', $Memory,
    '--security-opt', 'seccomp=unconfined', $image) | Out-Null

$probeHost = if ($Listen -eq '0.0.0.0') { '127.0.0.1' } else { $Listen }
$password = New-Password
try {
    Invoke-Docker 'add the login' @('exec', $Name, 'useradd', '--create-home', '--shell', '/bin/bash',
        '--groups', 'sudo', $User)
    # The password goes in on stdin, never in a command line. Windows PowerShell may start the piped text with a
    # UTF-8 byte order mark and ends the line with CR LF: the container drops both before chpasswd reads it.
    "${User}:$password" | & docker exec -i $Name sh -c "tr -d '\r' | sed '1s/^\xEF\xBB\xBF//' | chpasswd"
    if ($LASTEXITCODE -ne 0) { throw "docker could not set the password (exit $LASTEXITCODE)." }

    Wait-SshBanner $probeHost $Port $ReadyTimeoutSeconds
    $fingerprint = (& docker exec $Name ssh-keygen -l -f /etc/ssh/ssh_host_ed25519_key.pub) -split ' ' |
        Where-Object { $_ -like 'SHA256:*' } | Select-Object -First 1
}
catch {
    # No half-made machine stays behind: without its login it is of no use.
    $failure = $_
    try { & docker rm -f $Name *> $null } catch { }
    throw $failure
}

Write-Host ''
Write-Host "Test server $Name is up ($Base, a new machine):"
Write-Host "  Address   $probeHost"
Write-Host "  Port      $Port"
Write-Host "  Login     $User (sudo asks for the password)"
Write-Host "  Password  $password"
Write-Host "  Host key  $fingerprint (ED25519)"
Write-Host ''
Write-Host "  ssh -p $Port $User@$probeHost"
if ($Listen -eq '0.0.0.0') { Write-Host "  Other machines reach it at this computer's address, port $Port." }
Write-Host '  A new machine on the same address and port has new host keys: the app shows the key as changed.'
Write-Host "  Remove it: $($MyInvocation.MyCommand.Path) -Remove$(if ($Name -ne 'agents-toolkit-test-server') { " -Name $Name" })"
