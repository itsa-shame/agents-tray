<#
.SYNOPSIS
  CI only (GitHub Actions, tag runs): publishes the Chocolatey package built by package.ps1.
  1. Adds <repository> to the nuspec inside the .nupkg. `choco pack` refuses that element, but
     GitHub Packages links a NuGet package to a repository by it, and only a linked package may be
     pushed and pruned with the workflow's GITHUB_TOKEN.
  2. Pushes the .nupkg to the NuGet registry of the repository owner (GitHub Packages): the
     Chocolatey feed https://nuget.pkg.github.com/<owner>/index.json.
  3. Creates the GitHub release for the tag with the .nupkg attached (or adds the asset if the
     release exists).
  4. Keeps the newest -Keep versions of the package in the registry; older ones stay in releases.
  Authenticates with GITHUB_TOKEN only (job permissions: contents: write, packages: write).

.PARAMETER Directory
  Folder holding exactly one .nupkg (the package job's artifact).

.PARAMETER Keep
  How many versions of the package stay in the registry (default 1: storage for private packages is
  limited and shared with Actions artifacts). Older versions stay in their releases; installing one
  means downloading its .nupkg and pointing choco at that folder.
#>
param(
    [Parameter(Mandatory)][string]$Directory,
    [ValidateRange(1, 100)][int]$Keep = 1
)

$ErrorActionPreference = 'Stop'
foreach ($name in 'GITHUB_TOKEN', 'GITHUB_REPOSITORY', 'GITHUB_REPOSITORY_OWNER', 'GITHUB_REF_NAME', 'GITHUB_SERVER_URL', 'GITHUB_API_URL') {
    if (-not [Environment]::GetEnvironmentVariable($name)) { throw "$name is not set: this script runs in GitHub Actions tag runs" }
}
if ($env:GITHUB_REF_TYPE -ne 'tag') { throw "Not a tag run (GITHUB_REF_TYPE=$env:GITHUB_REF_TYPE)" }
$token = $env:GITHUB_TOKEN
$owner = $env:GITHUB_REPOSITORY_OWNER
$repo = $env:GITHUB_REPOSITORY
$api = $env:GITHUB_API_URL
$tag = $env:GITHUB_REF_NAME
$version = $tag.TrimStart('v')

$packages = @(Get-ChildItem $Directory -Filter '*.nupkg')
if ($packages.Count -ne 1) { throw "Expected one .nupkg in $Directory, found $($packages.Count)" }
$file = $packages[0]
# NuGet drops a zero fourth part from the file name (1.2.3.0 -> 1.2.3).
$fileVersion = if ($version -match '^(\d+\.\d+\.\d+)\.0$') { $Matches[1] } else { $version }
if (-not $file.BaseName.EndsWith(".$fileVersion")) { throw "$($file.Name) is not version $version" }
$id = $file.BaseName.Substring(0, $file.BaseName.Length - $fileVersion.Length - 1)

function Invoke-GitHub([string]$Method, [string]$Uri, [string[]]$Extra = @(), [int[]]$Accept = @(), [switch]$Basic,
    [switch]$Retry, [int]$MaxSeconds = 120) {
    # curl with the token; returns @{ Code; Body }. Fails on HTTP errors except the codes in -Accept.
    # -Basic: user:token authentication, as the NuGet registry expects; otherwise a bearer token.
    # A safety net for a sick runner network: with Large Send Offload on in the win11 VM, uploads crawled at
    # ~130 KB/s and the 59 MB package push silently ran into the job's time limit (LSO is off now, see
    # AGENTS.md). Every request has a time limit, a transfer below 20 KB/s for 30 s is aborted, and -Retry
    # tries again on a fresh connection (only for requests that are safe to repeat).
    $out = Join-Path $env:RUNNER_TEMP ('gh-' + [guid]::NewGuid().ToString('N') + '.json')
    $auth = if ($Basic) { @('--user', "${env:GITHUB_ACTOR}:$token") } else { @('--header', "Authorization: Bearer $token") }
    $limits = @('--connect-timeout', '30', '--max-time', "$MaxSeconds", '--speed-limit', '20000', '--speed-time', '30')
    $again = if ($Retry) { @('--retry', '3', '--retry-all-errors', '--retry-delay', '5') } else { @() }
    $curlArgs = @('--silent', '--show-error', '--location', '--request', $Method, '--output', $out, '--write-out', '%{http_code}',
        '--header', 'Accept: application/vnd.github+json', '--header', 'X-GitHub-Api-Version: 2022-11-28') + $limits + $again + $auth + $Extra + @($Uri)
    $code = & curl.exe @curlArgs
    if ($LASTEXITCODE -ne 0) { throw "curl $Method $Uri failed (exit code $LASTEXITCODE)" }
    $body = if (Test-Path $out) { [IO.File]::ReadAllText($out); Remove-Item $out -Force } else { '' }
    $code = [int]$code
    if (($code -lt 200 -or $code -ge 300) -and $code -notin $Accept) { throw "$Method $Uri -> HTTP $code $body" }
    return @{ Code = $code; Body = $body }
}

function Add-RepositoryToNuspec([string]$Path, [string]$Url) {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::Open($Path, 'Update')
    try {
        $entry = $zip.Entries | Where-Object { $_.FullName -notmatch '/' -and $_.Name -like '*.nuspec' } | Select-Object -First 1
        if (-not $entry) { throw "No .nuspec at the root of $Path" }
        $reader = New-Object IO.StreamReader($entry.Open())
        try { [xml]$xml = $reader.ReadToEnd() } finally { $reader.Dispose() }
        $ns = $xml.DocumentElement.NamespaceURI
        $metadata = $xml.DocumentElement.GetElementsByTagName('metadata') | Select-Object -First 1
        if ($metadata.GetElementsByTagName('repository').Count -gt 0) { return }
        $node = $xml.CreateElement('repository', $ns)
        $node.SetAttribute('type', 'git')
        $node.SetAttribute('url', $Url)
        $null = $metadata.AppendChild($node)
        $name = $entry.FullName
        $entry.Delete()
        $writer = New-Object IO.StreamWriter($zip.CreateEntry($name).Open(), (New-Object Text.UTF8Encoding($false)))
        try { $xml.Save($writer) } finally { $writer.Dispose() }
    } finally { $zip.Dispose() }
}

$repoUrl = "$env:GITHUB_SERVER_URL/$repo"
Add-RepositoryToNuspec $file.FullName $repoUrl
Write-Host "Linked $($file.Name) to $repoUrl"

# 2. Feed. 409: this version is already there (a re-run of the job, or a retry after a lost answer).
Write-Host ("Pushing {0} ({1:N1} MB) to the feed" -f $file.Name, ($file.Length / 1MB))
$push = Invoke-GitHub 'PUT' "https://nuget.pkg.github.com/$owner/" @('--form', "package=@$($file.FullName)") @(409) -Basic -Retry -MaxSeconds 150
if ($push.Code -eq 409) { Write-Host "::warning::$id $version is already in the feed; left as it is" }
else { Write-Host "Pushed $($file.Name) to https://nuget.pkg.github.com/$owner/index.json" }

# 3. Release with the package attached.
$existing = Invoke-GitHub 'GET' "$api/repos/$repo/releases/tags/$tag" @() @(404)
if ($existing.Code -eq 404) {
    $notes = "Chocolatey package ``$id`` $version. Install or update: ``choco upgrade $id``."
    $json = @{ tag_name = $tag; name = "$id $version"; body = $notes } | ConvertTo-Json -Compress
    $bodyFile = Join-Path $env:RUNNER_TEMP "release-$id.json"
    [IO.File]::WriteAllText($bodyFile, $json, (New-Object Text.UTF8Encoding($false)))
    $release = (Invoke-GitHub 'POST' "$api/repos/$repo/releases" @('--header', 'Content-Type: application/json', '--data-binary', "@$bodyFile")).Body | ConvertFrom-Json
    Remove-Item $bodyFile -Force
    Write-Host "Release $tag created"
} else {
    $release = $existing.Body | ConvertFrom-Json
    Write-Host "Release $tag exists"
}
if (@($release.assets | Where-Object { $_.name -eq $file.Name -and $_.state -eq 'uploaded' }).Count -eq 0) {
    # 422: an asset of that name exists (a retry after a lost answer); the check below tells whether it is complete.
    $upload = ($release.upload_url -replace '\{.*\}$', '') + "?name=$($file.Name)"
    $null = Invoke-GitHub 'POST' $upload @('--header', 'Content-Type: application/octet-stream', '--data-binary', "@$($file.FullName)") @(422) -Retry -MaxSeconds 150
    $assets = ((Invoke-GitHub 'GET' "$api/repos/$repo/releases/$($release.id)").Body | ConvertFrom-Json).assets
    if (@($assets | Where-Object { $_.name -eq $file.Name -and $_.state -eq 'uploaded' }).Count -eq 0) {
        throw "$($file.Name) did not finish uploading to release $tag; delete the incomplete asset and re-run the job"
    }
    Write-Host "Attached $($file.Name) to the release"
}

# 4. Prune the registry. A failure here does not undo the release: it shows as a warning.
try {
    $kind = ((Invoke-GitHub 'GET' "$api/users/$owner").Body | ConvertFrom-Json).type
    $base = if ($kind -eq 'Organization') { "$api/orgs/$owner/packages/nuget/$id" } else { "$api/user/packages/nuget/$id" }
    # Assign before piping: PS 5.1 ConvertFrom-Json emits a JSON array as ONE object.
    $list = (Invoke-GitHub 'GET' "$base/versions?per_page=100").Body | ConvertFrom-Json
    $versions = @($list | Sort-Object { [datetime]$_.created_at } -Descending)
    foreach ($v in ($versions | Select-Object -Skip $Keep)) {
        $null = Invoke-GitHub 'DELETE' "$base/versions/$($v.id)"
        Write-Host "Removed $id $($v.name) from the feed (kept in its release)"
    }
    Write-Host "Feed keeps $([Math]::Min($Keep, $versions.Count)) version(s) of $id"
} catch {
    Write-Host "::warning::Pruning old $id versions failed: $($_.Exception.Message)"
}
