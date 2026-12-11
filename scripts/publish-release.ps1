<#
.SYNOPSIS
  CI only (GitHub Actions tag runs; Windows PowerShell 5.1 or PowerShell 7): publishes the archives of one OS's
  tag (win/X.Y.Z, linux/X.Y.Z or mac/X.Y.Z) in the version's single GitHub release, vX.Y.Z. The first OS to
  publish a version creates that release, which tags the run's commit vX.Y.Z; the others add their archives to
  it. An archive already there under the same name (a re-run, or a tag moved to a new build) is replaced. The
  release's text is the version's section of CHANGELOG.md and a table of the archives, written again at
  every publish. Each archive gets a <name>.sha256 beside it (sha256sum format). Authenticates with GITHUB_TOKEN
  (job permission contents: write).

.PARAMETER Directory
  Folder with the archives (the platform jobs' artifacts).

.PARAMETER NotesFor
  Prints the release text of that version (X.Y.Z) and quits: a look at it before tagging, with no GitHub access.
#>
param([string]$Directory, [string]$NotesFor)

$ErrorActionPreference = 'Stop'

function Get-Notes([string]$Version) {
    # The version's section of CHANGELOG.md: the lines after "## X.Y.Z" up to the next "## "; empty without one.
    $changelog = [IO.Path]::Combine($PSScriptRoot, '..', 'CHANGELOG.md')
    if (-not (Test-Path $changelog)) { return '' }
    $lines = @(Get-Content $changelog -Encoding UTF8)
    $header = $lines | Select-String -Pattern "^## $([regex]::Escape($Version))(\s|$)" | Select-Object -First 1
    if (-not $header -or $header.LineNumber -ge $lines.Count) { return '' }
    $rest = $lines[$header.LineNumber..($lines.Count - 1)]
    $next = $rest | Select-String -Pattern '^## ' | Select-Object -First 1
    if ($next -and $next.LineNumber -le 1) { return '' }
    $section = if ($next) { $rest[0..($next.LineNumber - 2)] } else { $rest }
    return ($section -join "`n").Trim()
}

function Get-Body([string]$Version) {
    $archives = @(
        '### Archives'
        ''
        '| System | Archive | Install |'
        '|---|---|---|'
        "| Windows 10/11, x64 | ``agents-tray-$Version-win-x64.zip`` | unpack, run ``install.ps1`` (needs the .NET 10 Runtime) |"
        "| Linux, x64 | ``agents-tray-$Version-linux-x64.tar.gz`` | unpack, run ``install.sh`` |"
        "| macOS 14+, Apple silicon | ``agents-tray-$Version-macos-arm64.tar.gz`` | holds ``Agents Tray.app``: move it into Applications and open it |"
        "| Server part for remote agents (Debian 12+, Ubuntu 22.04+), x64 / arm64 | ``agents-tray-server-$Version-linux-x64.tar.gz``, ``agents-tray-server-$Version-linux-arm64.tar.gz`` | the backend and the CLI a server runs; not installed by hand |"
        ''
        "Each archive's SHA-256 is in ``<archive>.sha256``; see Install in README.md. Each system is built from its own tag"
        "(``win/$Version``, ``linux/$Version``, ``mac/$Version``), and its archive appears here once that build is done."
    ) -join "`n"
    $notes = Get-Notes $Version
    if ($notes) { return "$notes`n`n$archives" } else { return $archives }
}

if ($NotesFor) {
    Get-Body $NotesFor
    return
}
if (-not $Directory) { throw 'Expected -Directory <folder with the archives> (or -NotesFor <version>).' }
foreach ($variable in 'GITHUB_TOKEN', 'GITHUB_REPOSITORY', 'GITHUB_REF_NAME', 'GITHUB_API_URL', 'GITHUB_SHA') {
    if (-not [Environment]::GetEnvironmentVariable($variable)) { throw "$variable is not set: this script runs in GitHub Actions tag runs" }
}
if ($env:GITHUB_REF_TYPE -ne 'tag') { throw "Not a tag run (GITHUB_REF_TYPE=$env:GITHUB_REF_TYPE)" }

# Tags are win/X.Y.Z, linux/X.Y.Z or mac/X.Y.Z: each builds one OS; all of a version go to the release vX.Y.Z.
$os, $version = $env:GITHUB_REF_NAME -split '/', 2
if (@('win', 'linux', 'mac') -notcontains $os -or $version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Tag $env:GITHUB_REF_NAME is not win/X.Y.Z, linux/X.Y.Z or mac/X.Y.Z"
}
$releaseTag = "v$version"
$api = "$env:GITHUB_API_URL/repos/$env:GITHUB_REPOSITORY"
$headers = @{ Authorization = "Bearer $env:GITHUB_TOKEN"; Accept = 'application/vnd.github+json'; 'X-GitHub-Api-Version' = '2022-11-28' }

function Get-StatusCode($ErrorRecord) {
    $response = $ErrorRecord.Exception.Response
    if ($response) { return [int]$response.StatusCode } else { return 0 }
}

# JSON goes out as UTF-8 bytes: Windows PowerShell would send a string body as ISO-8859-1.
function Send-Json([string]$Method, [string]$Uri, $Value) {
    $bytes = [Text.Encoding]::UTF8.GetBytes(($Value | ConvertTo-Json))
    return Invoke-RestMethod -Method $Method -Uri $Uri -Headers $headers -Body $bytes -ContentType 'application/json; charset=utf-8'
}

function Get-Release {
    try { return Invoke-RestMethod -Uri "$api/releases/tags/$releaseTag" -Headers $headers }
    catch { if ((Get-StatusCode $_) -eq 404) { return $null } else { throw } }
}

# The version's release: found, or created on this run's commit (GitHub tags the commit vX.Y.Z then; a vX.Y.Z tag
# that exists already is kept). Its text is written again, so a CHANGELOG fix reaches it with the next publish.
function Get-OrCreateRelease([string]$Body) {
    $release = Get-Release
    if (-not $release) {
        try {
            $release = Send-Json Post "$api/releases" @{
                tag_name         = $releaseTag
                target_commitish = $env:GITHUB_SHA
                name             = "Agents tray $version"
                body             = $Body
            }
            Write-Host "Release $releaseTag created on $($env:GITHUB_SHA.Substring(0, 7))"
            return $release
        }
        catch {
            # 422: another OS's job created the release a moment ago.
            if ((Get-StatusCode $_) -ne 422) { throw }
            $release = Get-Release
            if (-not $release) { throw }
        }
    }
    if ($release.body -ne $Body) {
        $release = Send-Json Patch "$api/releases/$($release.id)" @{ body = $Body }
        Write-Host "Release $releaseTag text updated"
    }
    return $release
}

$archives = @(Get-ChildItem $Directory -File | Where-Object { $_.Extension -ne '.sha256' })
if ($archives.Count -eq 0) { throw "No archives in $Directory" }
foreach ($archive in $archives) {
    $hash = (Get-FileHash $archive.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$($archive.FullName).sha256", "$hash  $($archive.Name)`n")
}

$release = Get-OrCreateRelease (Get-Body $version)
$upload = $release.upload_url -replace '\{.*\}$', ''
foreach ($file in Get-ChildItem $Directory -File | Sort-Object Name) {
    foreach ($existing in @($release.assets | Where-Object { $_.name -eq $file.Name })) {
        Invoke-RestMethod -Method Delete -Uri "$api/releases/assets/$($existing.id)" -Headers $headers | Out-Null
        Write-Host "Replacing $($file.Name)"
    }
    $uri = "${upload}?name=$([uri]::EscapeDataString($file.Name))"
    Invoke-RestMethod -Method Post -Uri $uri -Headers $headers -InFile $file.FullName -ContentType 'application/octet-stream' -TimeoutSec 900 | Out-Null
    Write-Host ("Attached {0} ({1:N1} MB) to {2}" -f $file.Name, ($file.Length / 1MB), $releaseTag)
}
