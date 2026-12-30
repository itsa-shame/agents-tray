<#
.SYNOPSIS
Records one agent's traffic through headless Burp Suite Community and the Agents Toolkit recorder extension, then turns
the raw recording into a scrubbed fixture (record/import.ts) and deletes the raw file, which holds credentials.
Windows (PowerShell 5.1 or later); Linux and macOS: record.sh. Setup and notes: docs/testing/harness/README.md,
"Recording through Burp".

.DESCRIPTION
Environment: BURP_HOME (the install folder; default: the per-user, then the per-machine install), BURP_PORT (default
8080), RECORD_DIR (where fixtures go, default %USERPROFILE%\agents-toolkit-recordings), RECORDER_JAR (default
build\agents-toolkit-recorder.jar here), RECORD_TIMEOUT (seconds the agent may take, default 180), RECORD_KEEP_RAW
(1: keep the raw recording next to the fixture, for checking the scrubbing; it holds credentials).

An agent that keeps its sign-in in Windows Credential Manager (Codex, Antigravity) needs an interactive session: run
the script there, not over SSH. Antigravity (Go) trusts only the Windows certificate store, not SSL_CERT_FILE.

.EXAMPLE
.\record.ps1 claude claude -p 'Reply with exactly one word: ready' --model haiku

.EXAMPLE
.\record.ps1 codex codex exec --skip-git-repo-check 'Reply with exactly one word: ready'
#>
$ErrorActionPreference = 'Stop'
# Plain arguments, not a param block: the agent's own options (-p, --model) pass through untouched.
if ($args.Count -lt 2) { throw 'usage: record.ps1 <name> <command...>' }
$Name = [string]$args[0]
$Command = @($args | Select-Object -Skip 1 | ForEach-Object { [string]$_ })

function Get-Setting([string]$Variable, [string]$Default) {
    $value = [Environment]::GetEnvironmentVariable($Variable)
    if ([string]::IsNullOrWhiteSpace($value)) { return $Default }
    return $value
}

function Find-BurpHome {
    $candidates = @((Get-Setting 'BURP_HOME' ''), "$env:LOCALAPPDATA\Programs\BurpSuiteCommunity",
        "$env:ProgramFiles\BurpSuiteCommunity") | Where-Object { $_ }
    foreach ($candidate in $candidates) {
        if (Test-Path (Join-Path $candidate 'jre\bin\java.exe')) { return $candidate }
    }
    throw "no Burp Suite found (looked in: $($candidates -join ', ')); set BURP_HOME"
}

# One argument as CommandLineToArgvW reads it back: quoted when it holds a space or a quote.
function ConvertTo-Argument([string]$Value) {
    if ($Value -ne '' -and $Value -notmatch '[\s"]') { return $Value }
    $escaped = [regex]::Replace($Value, '(\\*)"', { param($m) $m.Groups[1].Value * 2 + '\"' })
    $escaped = [regex]::Replace($escaped, '(\\+)$', { param($m) $m.Groups[1].Value * 2 })
    return '"' + $escaped + '"'
}

function ConvertTo-Pem([byte[]]$Der) {
    $base64 = [Convert]::ToBase64String($Der, [Base64FormattingOptions]::InsertLineBreaks) -replace "`r`n", "`n"
    return "-----BEGIN CERTIFICATE-----`n$base64`n-----END CERTIFICATE-----`n"
}

function Save-Text([string]$Path, [string]$Text) {
    [IO.File]::WriteAllText($Path, $Text, (New-Object Text.UTF8Encoding $false))
}

# Burp's CA: on top of Node's own roots (Claude Code), and in a bundle with the machine's roots for SSL_CERT_FILE (Codex).
function Save-CaFiles([string]$Work, [string]$Proxy) {
    $der = Join-Path $Work 'burp-ca.der'
    for ($attempt = 0; $attempt -lt 90; $attempt++) {
        try {
            Invoke-WebRequest -Uri 'http://burp/cert' -Proxy $Proxy -OutFile $der -UseBasicParsing -TimeoutSec 5
            if ((Get-Item $der).Length -gt 0) { break }
        } catch {
            Start-Sleep -Seconds 1
        }
    }
    if (-not (Test-Path $der)) { throw "Burp did not start; its log: $(Get-Content (Join-Path $Work 'burp.log') -Tail 20 -ErrorAction SilentlyContinue)" }
    $burpPem = ConvertTo-Pem ([IO.File]::ReadAllBytes($der))
    Save-Text (Join-Path $Work 'burp-ca.pem') $burpPem
    $roots = Get-ChildItem Cert:\LocalMachine\Root, Cert:\CurrentUser\Root | ForEach-Object { ConvertTo-Pem $_.RawData }
    Save-Text (Join-Path $Work 'ca-bundle.pem') (($roots -join '') + $burpPem)
}

function Start-Burp([string]$BurpHome, [string]$Work, [string]$Jar, [string]$ProjectOptions, [string]$Raw) {
    $userOptions = @{ user_options = @{ extender = @{ extensions = @(@{
        errors = 'console'; extension_file = $Jar; extension_type = 'java'; loaded = $true
        name = 'Agents Toolkit recorder'; output = 'console' }) } } }
    Save-Text (Join-Path $Work 'user-options.json') ($userOptions | ConvertTo-Json -Depth 6)
    # A first start asks to accept the licence on stdin: "y".
    Save-Text (Join-Path $Work 'licence-answer.txt') "y`n"
    $burpJar = Get-ChildItem $BurpHome -Filter 'burpsuite*.jar' | Select-Object -First 1
    $arguments = @('-Djava.awt.headless=true', '-jar', $burpJar.FullName,
        "--user-config-file=$(Join-Path $Work 'user-options.json')", "--config-file=$ProjectOptions",
        '--disable-auto-update') | ForEach-Object { ConvertTo-Argument $_ }
    $env:AGENTS_TOOLKIT_RECORD_RAW = $Raw
    try {
        return Start-Process -FilePath (Join-Path $BurpHome 'jre\bin\java.exe') -ArgumentList ($arguments -join ' ') `
            -RedirectStandardInput (Join-Path $Work 'licence-answer.txt') -RedirectStandardOutput (Join-Path $Work 'burp.log') `
            -RedirectStandardError (Join-Path $Work 'burp-error.log') -WindowStyle Hidden -PassThru
    } finally {
        Remove-Item Env:\AGENTS_TOOLKIT_RECORD_RAW -ErrorAction SilentlyContinue
    }
}

# The agent from a folder of its own (nothing of this checkout in its prompt), through the proxy, its sign-in as it is.
function Invoke-Agent([string]$Work, [string]$Proxy, [string[]]$Command, [int]$TimeoutSeconds) {
    $saved = @{}
    $settings = @{ HTTPS_PROXY = $Proxy; HTTP_PROXY = $Proxy; NO_PROXY = $null
        NODE_EXTRA_CA_CERTS = (Join-Path $Work 'burp-ca.pem'); SSL_CERT_FILE = (Join-Path $Work 'ca-bundle.pem') }
    foreach ($key in $settings.Keys) {
        $saved[$key] = [Environment]::GetEnvironmentVariable($key)
        [Environment]::SetEnvironmentVariable($key, $settings[$key])
    }
    $cwd = New-Item -ItemType Directory -Path (Join-Path $Work 'cwd')
    try {
        $program = (Get-Command $Command[0] -CommandType Application | Select-Object -First 1).Source
        $rest = @($Command | Select-Object -Skip 1 | ForEach-Object { ConvertTo-Argument $_ })
        if ($program -match '\.(cmd|bat)$') {
            $line = '/d /s /c "' + (ConvertTo-Argument $program) + ' ' + ($rest -join ' ') + '"'
            $process = Start-Process -FilePath $env:ComSpec -ArgumentList $line -WorkingDirectory $cwd.FullName -NoNewWindow -PassThru
        } else {
            $process = Start-Process -FilePath $program -ArgumentList ($rest -join ' ') -WorkingDirectory $cwd.FullName -NoNewWindow -PassThru
        }
        $null = $process.Handle  # keeps the exit code readable after the process ends
        if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
            Stop-Process -Id $process.Id -Force
            return 124
        }
        return $process.ExitCode
    } finally {
        foreach ($key in $saved.Keys) { [Environment]::SetEnvironmentVariable($key, $saved[$key]) }
    }
}

# Burp's own output (no exchanges, no credentials) next to the fixture, when a run went wrong.
function Save-BurpLog([string]$Work, [string]$OutDir, [string]$Name) {
    $logs = @('burp.log', 'burp-error.log') | ForEach-Object { Join-Path $Work $_ } | Where-Object { Test-Path $_ }
    Get-Content $logs | Set-Content -Encoding UTF8 (Join-Path $OutDir "$Name.burp.log")
    Write-Output "Burp's log: $(Join-Path $OutDir "$Name.burp.log")"
}

$e2e = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$jar = Get-Setting 'RECORDER_JAR' (Join-Path $PSScriptRoot 'build\agents-toolkit-recorder.jar')
$importer = Join-Path $e2e '.build\record\import.js'
$projectOptions = Join-Path $PSScriptRoot 'project-options.json'
foreach ($file in @($jar, $importer, $projectOptions)) {
    if (-not (Test-Path $file)) {
        throw "missing $file (build: node scripts/build-burp-extension.mjs; pnpm exec tsc -p tsconfig.record.json)"
    }
}
$burpHome = Find-BurpHome
$proxy = "http://127.0.0.1:$(Get-Setting 'BURP_PORT' '8080')"
$outDir = New-Item -ItemType Directory -Force -Path (Get-Setting 'RECORD_DIR' "$env:USERPROFILE\agents-toolkit-recordings")
$work = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) "agents-toolkit-record-$([guid]::NewGuid().ToString('N'))")
$raw = Join-Path $work.FullName 'raw.jsonl'
$burp = $null
try {
    $burp = Start-Burp $burpHome $work.FullName $jar $projectOptions $raw
    Save-CaFiles $work.FullName $proxy
    $status = Invoke-Agent $work.FullName $proxy $Command ([int](Get-Setting 'RECORD_TIMEOUT' '180'))
    Write-Output "$Name exited with $status"
    if ($status -ne 0) { Save-BurpLog $work.FullName $outDir.FullName $Name }

    # The extension writes the proxy history every 2 s: let it catch the last exchanges, then stop Burp.
    Start-Sleep -Seconds 5
    Stop-Process -Id $burp.Id -Force
    $burp.WaitForExit(10000) | Out-Null
    $burp = $null
    if (-not (Test-Path $raw) -or (Get-Item $raw).Length -eq 0) {
        Save-BurpLog $work.FullName $outDir.FullName $Name
        throw 'nothing recorded'
    }
    & node $importer $raw (Join-Path $outDir.FullName "$Name.jsonl") --keep-raw
    if ($LASTEXITCODE -ne 0) { throw "the import failed ($LASTEXITCODE)" }
    if ((Get-Setting 'RECORD_KEEP_RAW' '') -eq '1') {
        Move-Item -Force $raw (Join-Path $outDir.FullName "$Name.raw.jsonl")
        Write-Warning "kept $(Join-Path $outDir.FullName "$Name.raw.jsonl"): it holds credentials, delete it when done"
    }
} finally {
    if ($burp -and -not $burp.HasExited) { Stop-Process -Id $burp.Id -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Milliseconds 500
    Remove-Item -Recurse -Force $work.FullName -ErrorAction SilentlyContinue
}
