<#
.SYNOPSIS
  Builds the IDE plugins before the backend is published, so the backend's publish carries them (plugins\ beside it).
.DESCRIPTION
  plugins\vscode: npm ci + npm run package -> build\agents-toolkit-launcher.vsix (Node 22+).
  plugins\jetbrains: gradlew buildPlugin -> build\distributions\agents-toolkit-launcher.zip (a JDK 17+ runs Gradle: JAVA_HOME,
  the java on PATH, else a JetBrains IDE's own runtime; it compiles with JDK 21, an installed one or one it downloads).
  A plugin whose toolchain is missing is left out with a warning: those IDEs then cannot get it from this build. Used by
  publish-windows.ps1 (scripts/build-ide-plugins.sh on Linux and macOS).
  AGENTS_TOOLKIT_PREBUILT_PLUGINS=1: nothing is built; both files must be there already (CI builds them once a run, on
  Linux, and each OS's package job downloads them), and a missing one is an error, not a warning.
#>
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

if ($env:AGENTS_TOOLKIT_PREBUILT_PLUGINS -eq '1') {
    foreach ($plugin in 'plugins\vscode\build\agents-toolkit-launcher.vsix',
            'plugins\jetbrains\build\distributions\agents-toolkit-launcher.zip') {
        if (-not (Test-Path (Join-Path $repo $plugin))) {
            throw "No prebuilt $plugin (AGENTS_TOOLKIT_PREBUILT_PLUGINS=1)."
        }
    }
    return
}

$npm = Get-Command npm.cmd, npm -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if ($npm) {
    Push-Location (Join-Path $repo 'plugins\vscode')
    try {
        & $npm.Source ci --no-audit --no-fund --loglevel=error | Out-Null
        if ($LASTEXITCODE -eq 0) { & $npm.Source run --silent package | Out-Null }
        if ($LASTEXITCODE -ne 0) { Write-Warning 'The VS Code extension did not build (Node 22+ is needed): VS Code cannot get it from this build.' }
    } finally {
        Pop-Location
    }
} else {
    Write-Warning 'No npm: the VS Code extension is not built, VS Code cannot get it from this build.'
}

$javaHome = $env:JAVA_HOME
if (-not $javaHome -and -not (Get-Command java -CommandType Application -ErrorAction SilentlyContinue)) {
    $runtime = @(
        Get-ChildItem (Join-Path $env:LOCALAPPDATA 'Programs\*\jbr\bin\java.exe') -ErrorAction SilentlyContinue
        Get-ChildItem (Join-Path $env:ProgramFiles 'JetBrains\*\jbr\bin\java.exe') -ErrorAction SilentlyContinue
    ) | Select-Object -First 1
    if ($runtime) { $javaHome = Split-Path -Parent (Split-Path -Parent $runtime.FullName) }
}
if ($javaHome -or (Get-Command java -CommandType Application -ErrorAction SilentlyContinue)) {
    $saved = $env:JAVA_HOME
    $env:JAVA_HOME = $javaHome
    try {
        $project = Join-Path $repo 'plugins\jetbrains'
        & (Join-Path $project 'gradlew.bat') -p $project --quiet --console=plain --no-daemon buildPlugin | Out-Null
        if ($LASTEXITCODE -ne 0) { Write-Warning 'The JetBrains plugin did not build (a JDK 17+ is needed): JetBrains IDEs cannot get it from this build.' }
    } finally {
        $env:JAVA_HOME = $saved
    }
} else {
    Write-Warning 'No JDK: the JetBrains plugin is not built, JetBrains IDEs cannot get it from this build.'
}
