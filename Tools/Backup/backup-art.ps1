<#
.SYNOPSIS
    Copies the files that exist only on this laptop (see docs/storage.md) to a backup folder.

.DESCRIPTION
    Z-7 (D34). For each laptop-only folder it runs robocopy in "copy and update" mode: new and changed files are
    copied, nothing is ever deleted from the source, and nothing is deleted from the backup either (a file removed
    on the laptop stays in the backup). It also copies the player data folder and the saves in Documents.

    It writes a log under <Target>\backup-logs and prints how many files and gigabytes were copied.

.PARAMETER Target
    The backup folder, for example E:\CRPG-Backup. It is created if it doesn't exist.

.PARAMETER DryRun
    Lists what would be copied without copying anything.

.EXAMPLE
    .\Tools\Backup\backup-art.ps1 -Target E:\CRPG-Backup

.EXAMPLE
    .\Tools\Backup\backup-art.ps1 -Target E:\CRPG-Backup -DryRun
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$Target,

    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'

# The repository is two folders up from this script (Tools\Backup).
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path

# What to copy: where it is, where it goes under the target, and (optionally) which files.
# Keep this list in step with the "Laptop-only files" table in docs/storage.md.
$items = @(
    @{ Name = 'Bot kit exports and working files';  Source = Join-Path $repo 'Tools\Blender\Imported';                      Dest = 'repo\Tools\Blender\Imported' },
    @{ Name = 'Blender models (binaries not in Git)'; Source = Join-Path $repo 'Tools\Blender\Models';                      Dest = 'repo\Tools\Blender\Models' },
    @{ Name = 'Blender sources';                     Source = Join-Path $repo 'Tools\Blender\Sources';                      Dest = 'repo\Tools\Blender\Sources' },
    @{ Name = 'Bot kits inside Unity';               Source = Join-Path $repo 'Assets\_Project\Art\Generated\Bot';          Dest = 'repo\Assets\_Project\Art\Generated\Bot' },
    @{ Name = 'Meshy character files';               Source = Join-Path $repo 'Tools\Meshy';                                Dest = 'repo\Tools\Meshy' },
    @{ Name = 'Mixamo downloads (and _incoming)';    Source = Join-Path $repo 'Tools\Mixamo';                               Dest = 'repo\Tools\Mixamo' },
    @{ Name = 'Animation downloads (and Life clips)'; Source = Join-Path $repo 'Assets\ThirdParty';                         Dest = 'repo\Assets\ThirdParty' },
    @{ Name = 'Blender 2 and r3 pieces inside Unity'; Source = Join-Path $repo 'Assets\_Project\Art\Generated\Blender';     Dest = 'repo\Assets\_Project\Art\Generated\Blender'; Files = @('*.fbx', '*.png') },
    @{ Name = 'UMA 3.1.7';                           Source = Join-Path $repo 'Assets\UMA';                                 Dest = 'repo\Assets\UMA' },
    @{ Name = 'UMA release download';                Source = Join-Path $env:USERPROFILE 'CRPG-downloads';                   Dest = 'outside\CRPG-downloads' },
    @{ Name = 'Blender and Meshy output';            Source = Join-Path $env:USERPROFILE 'CRPG-blender-out';                 Dest = 'outside\CRPG-blender-out' },
    @{ Name = 'Asset Store: Hovl Studio';            Source = Join-Path $repo 'Assets\Hovl Studio';                         Dest = 'repo\Assets\Hovl Studio' },
    @{ Name = 'Asset Store: Kevin Iglesias';         Source = Join-Path $repo 'Assets\Kevin Iglesias';                      Dest = 'repo\Assets\Kevin Iglesias' },
    @{ Name = 'Asset Store: Polytope Studio';        Source = Join-Path $repo 'Assets\Polytope Studio';                     Dest = 'repo\Assets\Polytope Studio' },
    @{ Name = 'Asset Store: hand-painted dungeon';   Source = Join-Path $repo 'Assets\StylizedHandPaintedDungeon(Free)';    Dest = 'repo\Assets\StylizedHandPaintedDungeon(Free)' },
    @{ Name = 'Music: adventure pack';               Source = Join-Path $repo 'Assets\FREE Adventure Music Pack';           Dest = 'repo\Assets\FREE Adventure Music Pack' },
    @{ Name = 'Music: tavern pack';                  Source = Join-Path $repo 'Assets\Fantasy Tavern Music Pack';           Dest = 'repo\Assets\Fantasy Tavern Music Pack' },
    @{ Name = 'Release zips';                        Source = Join-Path $repo 'Builds';                                     Dest = 'repo\Builds'; Files = @('*.zip'); TopOnly = $true },
    @{ Name = 'Player data (saves, options, logs)';  Source = Join-Path $env:USERPROFILE 'AppData\LocalLow\Roy Games\CRPG'; Dest = 'player-data\LocalLow\Roy Games\CRPG' },
    @{ Name = 'Saves in Documents';                  Source = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'CRPG\Saves'; Dest = 'player-data\Documents\CRPG\Saves' }
)

if (-not (Test-Path $Target)) {
    New-Item -ItemType Directory -Force -Path $Target | Out-Null
}

$Target = (Resolve-Path $Target).Path
$logFolder = Join-Path $Target 'backup-logs'
New-Item -ItemType Directory -Force -Path $logFolder | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$suffix = ''
if ($DryRun) { $suffix = '-dryrun' }
$log = Join-Path $logFolder "backup-$stamp$suffix.log"

$mode = 'Backup'
if ($DryRun) { $mode = 'Dry run (nothing is copied)' }
"$mode started $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), from $repo to $Target" | Out-File -FilePath $log -Encoding utf8

$totalFiles = 0
$totalBytes = 0
$failed = @()
$missing = @()

foreach ($item in $items) {
    if (-not (Test-Path $item.Source)) {
        $missing += $item.Name
        "SKIPPED (not on this laptop): $($item.Name) at $($item.Source)" | Out-File -FilePath $log -Append -Encoding utf8
        continue
    }

    $dest = Join-Path $Target $item.Dest
    $files = @('*.*')
    if ($item.Files) { $files = $item.Files }

    # /E: all subfolders (never /MIR or /PURGE: those delete). /XO: don't replace a newer file in the backup with an
    # older one. /XJ: don't follow junctions. /R:1 /W:1: one quick retry on a locked file. /BYTES: sizes in bytes.
    $options = @('/E', '/XO', '/XJ', '/COPY:DAT', '/DCOPY:DAT', '/R:1', '/W:1', '/NP', '/BYTES', '/NJH', "/LOG+:$log", '/TEE')
    if ($item.TopOnly) { $options = $options | Where-Object { $_ -ne '/E' } }
    if ($DryRun) { $options += '/L' }

    "" | Out-File -FilePath $log -Append -Encoding utf8
    "=== $($item.Name): $($item.Source) -> $dest" | Out-File -FilePath $log -Append -Encoding utf8

    $output = & robocopy $item.Source $dest $files $options
    $code = $LASTEXITCODE

    # Robocopy's exit codes below 8 all mean "worked" (1 = files copied, 2 = extra files in the backup, and so on).
    if ($code -ge 8) {
        $failed += "$($item.Name) (robocopy exit code $code)"
    }

    # The summary lines read "Files : total copied skipped mismatch failed extras" (and the same for Bytes).
    $copiedFiles = 0
    $copiedBytes = 0
    foreach ($line in $output) {
        if ($line -match '^\s*Files\s*:\s*(\d+)\s+(\d+)') { $copiedFiles = [long]$Matches[2] }
        if ($line -match '^\s*Bytes\s*:\s*(\d+)\s+(\d+)') { $copiedBytes = [long]$Matches[2] }
    }

    $totalFiles += $copiedFiles
    $totalBytes += $copiedBytes
    Write-Host ("{0,-40} {1,8} files  {2,8:N2} GB" -f $item.Name, $copiedFiles, ($copiedBytes / 1GB))
}

$verb = 'Copied'
if ($DryRun) { $verb = 'Would copy' }
$summary = "{0} {1} files, {2:N2} GB." -f $verb, $totalFiles, ($totalBytes / 1GB)
Write-Host ''
Write-Host $summary
if ($missing.Count -gt 0) { Write-Host ("Not on this laptop (skipped): " + ($missing -join '; ')) }
if ($failed.Count -gt 0) { Write-Host ("FAILED: " + ($failed -join '; ')) }
Write-Host "Log: $log"

"" | Out-File -FilePath $log -Append -Encoding utf8
$summary | Out-File -FilePath $log -Append -Encoding utf8

if ($failed.Count -gt 0) { exit 1 }
exit 0
