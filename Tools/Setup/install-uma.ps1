<#
HH-8 (owner, 2026-12-18): UMA lives in this project but not in git. On a fresh checkout, run this once (Unity Hub
open, the project closed in the editor) to download the same UMA release from the UMA Steering Group's official
GitHub releases and import it into Assets/UMA. The download is kept in C:\Users\<you>\CRPG-downloads so it is only
fetched once, and checked against the SHA-256 below so a changed file is never imported.

  powershell -NoProfile -ExecutionPolicy Bypass -File Tools\Setup\install-uma.ps1

UMA is MIT-licensed (see docs/third-party-assets.md). Packages it needs (Timeline, Burst, Collections, Mathematics,
Shader Graph) are in Packages/manifest.json, so Unity fetches them itself.

Q-6 (owner, 2026-12-19): UMA's own test folders are taken out after the import, so its 1,164 editor tests (29 of
which fail on its own tools) stay out of our EditMode and PlayMode runs. An install made before this can be cleaned
without importing again:

  powershell -NoProfile -ExecutionPolicy Bypass -File Tools\Setup\install-uma.ps1 -RemoveTestsOnly

Playtest 2026-12-19 #11: the import also turns off UMA's "Welcome to UMA" window at startup (and so does
-RemoveTestsOnly, for an install made before this).
#>
param(
    [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe",
    [string]$Downloads = (Join-Path $env:USERPROFILE "CRPG-downloads\uma-3.1.7"),
    [switch]$RemoveTestsOnly
)
$ErrorActionPreference = "Stop"
$version = "3.1.7"
$file = "UMA31_f7_NoPackages.unitypackage"
$url = "https://github.com/umasteeringgroup/UMA/releases/download/v$version/$file"
$sha256 = "11b5f5c80f5b5d06885ad985280755408bb77f39de48bb8ae8853e36352d8e8b"
$project = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path

# UMA's own test assemblies (their folders and .meta files). UMA's test window back end
# (Core\Editor\TestRunnerIntegration) holds no tests and stays.
$umaTestFolders = @("Assets\UMA\Core\Editor\Tests", "Assets\UMA\Core\Tests", "Assets\UMA\UMA3\Tests")
function Remove-UmaTests {
    foreach ($folder in $umaTestFolders) {
        $path = Join-Path $project $folder
        if (Test-Path $path) { Remove-Item -Recurse -Force $path; Write-Host "Removed $folder" }
        if (Test-Path "$path.meta") { Remove-Item -Force "$path.meta" }
    }
}
# Playtest 2026-12-19 #11: UMA ships with its "Welcome to UMA" window set to open whenever the editor starts.
# Turn that toggle off in its settings asset (what UMA's own "Don't Show at Startup" button does); the editor hook
# Crpg.Editor.Uma.UmaWelcomeOff keeps it off from then on. The file is UTF-8 YAML with no BOM, kept as it is.
$umaSettings = "Assets\UMA\InternalDataStore\InGame\Resources\UMASettings.asset"
function Set-UmaWelcomeOff {
    $path = Join-Path $project $umaSettings
    if (-not (Test-Path $path)) { Write-Host "No $umaSettings to update."; return }
    $text = [System.IO.File]::ReadAllText($path)
    $quiet = $text -replace "(?m)^(\s*showWelcomeToUMA:\s*)1", '${1}0'
    if ($quiet -ne $text) {
        [System.IO.File]::WriteAllText($path, $quiet, (New-Object System.Text.UTF8Encoding($false)))
        Write-Host "Turned off UMA's welcome window at startup."
    }
}
if ($RemoveTestsOnly) {
    Remove-UmaTests
    Set-UmaWelcomeOff
    exit 0
}

if (Test-Path (Join-Path $project "Assets\UMA\Core\UMA_Core.asmdef")) {
    Write-Host "UMA is already in Assets\UMA. Delete that folder first to import it again."
    exit 0
}
New-Item -ItemType Directory -Force $Downloads | Out-Null
$package = Join-Path $Downloads $file
if (-not (Test-Path $package)) {
    Write-Host "Downloading UMA $version (about 830 MB) from $url"
    Invoke-WebRequest -Uri $url -OutFile $package -UseBasicParsing
}
$hash = (Get-FileHash $package -Algorithm SHA256).Hash.ToLowerInvariant()
if ($hash -ne $sha256) {
    throw "The UMA download's SHA-256 is $hash, not $sha256. Delete $package and run again."
}
if (-not (Test-Path $Unity)) { throw "Unity not found at $Unity. Pass -Unity <path to Unity.exe>." }
$log = Join-Path $project "Logs\install-uma.log"
New-Item -ItemType Directory -Force (Join-Path $project "Logs") | Out-Null
Write-Host "Importing into $project (log: $log). This takes several minutes."
$p = Start-Process -FilePath $Unity -Wait -PassThru -ArgumentList @(
    "-batchmode", "-quit", "-projectPath", "`"$project`"", "-logFile", "`"$log`"", "-importPackage", "`"$package`"")
if ($p.ExitCode -ne 0) { throw "Unity exited with $($p.ExitCode); see $log." }
Remove-UmaTests
Set-UmaWelcomeOff
Write-Host "UMA $version imported. Next: Crpg > Characters > Rebuild UMA library (or the batch method in docs/building.md)."
