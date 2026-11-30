#requires -Version 7
<#
.SYNOPSIS
  CI only (GitHub Actions tag runs, PowerShell 7 on any OS): attaches the release archive to the GitHub
  release of the tag (win/X.Y.Z, linux/X.Y.Z or mac/X.Y.Z), creating the release when it does not exist
  yet; a new release's text is its version's section of CHANGELOG.md, then a line about the archive. Each
  archive gets a <name>.sha256
  beside it (sha256sum format). A re-run attaches only what is missing; an upload that broke off earlier
  is deleted and sent again. Authenticates with GITHUB_TOKEN (job permission contents: write).

.PARAMETER Directory
  Folder with the archives (the platform jobs' artifacts).
#>
param([Parameter(Mandatory)][string]$Directory)

$ErrorActionPreference = 'Stop'
foreach ($variable in 'GITHUB_TOKEN', 'GITHUB_REPOSITORY', 'GITHUB_REF_NAME', 'GITHUB_API_URL') {
    if (-not [Environment]::GetEnvironmentVariable($variable)) { throw "$variable is not set: this script runs in GitHub Actions tag runs" }
}
if ($env:GITHUB_REF_TYPE -ne 'tag') { throw "Not a tag run (GITHUB_REF_TYPE=$env:GITHUB_REF_TYPE)" }
$tag = $env:GITHUB_REF_NAME
$api = "$env:GITHUB_API_URL/repos/$env:GITHUB_REPOSITORY"
$headers = @{ Authorization = "Bearer $env:GITHUB_TOKEN"; Accept = 'application/vnd.github+json'; 'X-GitHub-Api-Version' = '2022-11-28' }

function Get-StatusCode($ErrorRecord) {
    $response = $ErrorRecord.Exception.Response
    if ($response) { return [int]$response.StatusCode } else { return 0 }
}

function Get-Release {
    try { return Invoke-RestMethod -Uri "$api/releases/tags/$tag" -Headers $headers }
    catch { if ((Get-StatusCode $_) -eq 404) { return $null } else { throw } }
}

function Get-Notes([string]$Version) {
    # The version's section of CHANGELOG.md: the lines after "## X.Y.Z" up to the next "## "; empty without one.
    $changelog = Join-Path $PSScriptRoot '..' 'CHANGELOG.md'
    if (-not (Test-Path $changelog)) { return '' }
    $lines = @(Get-Content $changelog)
    $header = $lines | Select-String -Pattern "^## $([regex]::Escape($Version))(\s|$)" | Select-Object -First 1
    if (-not $header -or $header.LineNumber -ge $lines.Count) { return '' }
    $rest = $lines[$header.LineNumber..($lines.Count - 1)]
    $next = $rest | Select-String -Pattern '^## ' | Select-Object -First 1
    if ($next -and $next.LineNumber -le 1) { return '' }
    $section = if ($next) { $rest[0..($next.LineNumber - 2)] } else { $rest }
    return ($section -join "`n").Trim()
}

function Get-OrCreateRelease {
    $release = Get-Release
    if ($release) { return $release }
    # Tags are win/X.Y.Z, linux/X.Y.Z or mac/X.Y.Z: one OS per release.
    $os, $version = $tag -split '/', 2
    $osName = @{ win = 'Windows'; linux = 'Linux'; mac = 'macOS' }[$os]
    if (-not $osName -or $version -notmatch '^\d+\.\d+\.\d+$') { throw "Tag $tag is not win/X.Y.Z, linux/X.Y.Z or mac/X.Y.Z" }
    $archiveLine = if ($os -eq 'mac') {
        "The macOS archive holds Agents Tray.app, which installs its helper when it starts; see Install in README.md. Its SHA-256 is in <archive>.sha256."
    }
    else {
        "The $osName archive with an install script inside; see Install in README.md. Its SHA-256 is in <archive>.sha256."
    }
    $notes = Get-Notes $version
    $body = @{
        tag_name = $tag
        name     = "Agents tray $version ($osName)"
        body     = if ($notes) { "$notes`n`n$archiveLine" } else { $archiveLine }
    } | ConvertTo-Json
    try {
        $release = Invoke-RestMethod -Method Post -Uri "$api/releases" -Headers $headers -Body $body -ContentType 'application/json'
        Write-Host "Release $tag created"
        return $release
    }
    catch {
        # 422: another job created the release a moment ago.
        if ((Get-StatusCode $_) -eq 422) { $release = Get-Release; if ($release) { return $release } }
        throw
    }
}

$archives = @(Get-ChildItem $Directory -File | Where-Object { $_.Extension -ne '.sha256' })
if ($archives.Count -eq 0) { throw "No archives in $Directory" }
foreach ($archive in $archives) {
    $hash = (Get-FileHash $archive.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$($archive.FullName).sha256", "$hash  $($archive.Name)`n")
}

$release = Get-OrCreateRelease
$upload = $release.upload_url -replace '\{.*\}$', ''
foreach ($file in Get-ChildItem $Directory -File | Sort-Object Name) {
    $existing = @($release.assets | Where-Object { $_.name -eq $file.Name })
    if ($existing | Where-Object { $_.state -eq 'uploaded' }) { Write-Host "$($file.Name) is already attached"; continue }
    foreach ($broken in $existing) {
        Invoke-RestMethod -Method Delete -Uri "$api/releases/assets/$($broken.id)" -Headers $headers | Out-Null
        Write-Host "Deleted an unfinished upload of $($file.Name)"
    }
    $uri = "${upload}?name=$([uri]::EscapeDataString($file.Name))"
    Invoke-RestMethod -Method Post -Uri $uri -Headers $headers -InFile $file.FullName -ContentType 'application/octet-stream' -TimeoutSec 900 | Out-Null
    Write-Host ("Attached {0} ({1:N1} MB)" -f $file.Name, ($file.Length / 1MB))
}
