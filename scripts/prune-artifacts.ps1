<#
.SYNOPSIS
  CI only (GitHub Actions, Windows PowerShell 5.1 or PowerShell 7): keeps the newest artifact of one
  name (a platform's release archive) and deletes the older ones. Artifacts count against the
  account's storage in a private repository, and every build makes a 60-100 MB archive.

  Kept besides -KeepId (the artifact this job has just uploaded):
  - artifacts of runs still in progress: a tag run's publish job downloads its artifact, and the
    package job of another run may finish in between;
  - artifacts of tag runs that did not succeed: re-running their failed publish job needs them.
  Authenticates with GITHUB_TOKEN (job permission actions: write). A failure only warns: the package
  is built and uploaded by then.

.PARAMETER KeepId
  Id of the artifact to keep (the upload-artifact step's artifact-id output).

.PARAMETER Name
  Name of the artifacts to prune (default: package).

.PARAMETER DryRun
  Lists what would be deleted and deletes nothing (a check outside CI, with a token that reads Actions).
#>
param(
    [Parameter(Mandatory)][ValidateRange(1, [long]::MaxValue)][long]$KeepId,
    [ValidatePattern('^[A-Za-z0-9._-]+$')][string]$Name = 'package',
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
foreach ($variable in 'GITHUB_TOKEN', 'GITHUB_REPOSITORY', 'GITHUB_API_URL') {
    if (-not [Environment]::GetEnvironmentVariable($variable)) { throw "$variable is not set: this script runs in GitHub Actions" }
}
$actions = "$env:GITHUB_API_URL/repos/$env:GITHUB_REPOSITORY/actions"
$headers = @{
    Authorization          = "Bearer $env:GITHUB_TOKEN"
    Accept                 = 'application/vnd.github+json'
    'X-GitHub-Api-Version' = '2022-11-28'
}

function Invoke-GitHub([string]$Method, [string]$Uri) {
    Invoke-RestMethod -Method $Method -Uri $Uri -Headers $headers -TimeoutSec 60 -UseBasicParsing
}

function Test-Removable($Run) {
    # A run still going may need its artifact; so may a tag run whose publish failed (re-run).
    if ($Run.status -ne 'completed') { return $false }
    $tagRun = $Run.event -eq 'push' -and $Run.head_branch -match '^v\d+\.\d+\.\d+$'
    return (-not $tagRun) -or $Run.conclusion -eq 'success'
}

try {
    $artifacts = @((Invoke-GitHub 'GET' "$actions/artifacts?name=$Name&per_page=100").artifacts |
        Where-Object { $_.id -ne $KeepId -and -not $_.expired })
    foreach ($artifact in $artifacts) {
        $run = Invoke-GitHub 'GET' "$actions/runs/$($artifact.workflow_run.id)"
        $what = "$Name $($artifact.id) of run $($run.id) ($($run.head_branch), $($run.status) $($run.conclusion))"
        if (-not (Test-Removable $run)) { Write-Host "Kept $what"; continue }
        if ($DryRun) { Write-Host "Would delete $what"; continue }
        $null = Invoke-GitHub 'DELETE' "$actions/artifacts/$($artifact.id)"
        Write-Host "Deleted $what"
    }
    Write-Host "The repository keeps $Name artifact $KeepId (and any listed as kept above)"
} catch {
    Write-Host "::warning::Pruning old $Name artifacts failed: $($_.Exception.Message)"
}
