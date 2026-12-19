# Portal backup and release retention
# Run from an elevated PowerShell session on the Portal server.
# Safe by default: preview only. Pass -Apply to remove files.
[CmdletBinding(SupportsShouldProcess=$true)]
param(
    [switch]$Apply,
    [int]$KeepDatabaseBackups = 5,
    [int]$KeepReleaseFolders = 3,
    [string]$BackupRoot = 'E:\SabaWorkPortal_Backups',
    [string]$ReleaseRoot = 'C:\SabaWorkPortal_Releases'
)
$ErrorActionPreference = 'Stop'
Import-Module WebAdministration
$site = Get-Website -Name 'SabaWorkPortal'
if (-not $site -or $site.State -ne 'Started') { throw 'SabaWorkPortal IIS site is not started; refusing cleanup.' }
$activePath = [IO.Path]::GetFullPath($site.PhysicalPath).TrimEnd('\')
$releaseRootFull = [IO.Path]::GetFullPath($ReleaseRoot).TrimEnd('\')
if (-not $activePath.StartsWith($releaseRootFull, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Active IIS path is outside the approved release root; refusing cleanup.'
}
$backupFiles = @(Get-ChildItem $BackupRoot -File -Recurse -Filter '*.bak' | Sort-Object LastWriteTime -Descending)
$keepBackups = @($backupFiles | Select-Object -First ([Math]::Max(1,$KeepDatabaseBackups)) | ForEach-Object FullName)
$qaBaseline = $backupFiles | Where-Object { $_.Name -match '^FinanceQA_' } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($qaBaseline) { $keepBackups += $qaBaseline.FullName }
$deleteBackups = @($backupFiles | Where-Object { $_.FullName -notin $keepBackups })
$releaseDirs = @(Get-ChildItem $ReleaseRoot -Directory | Sort-Object LastWriteTime -Descending)
$activeDir = Split-Path $activePath -Leaf
$keepReleases = @($activeDir) + @($releaseDirs | Where-Object Name -ne $activeDir | Select-Object -First ([Math]::Max(0,$KeepReleaseFolders - 1)) | ForEach-Object Name)
$deleteReleases = @($releaseDirs | Where-Object Name -notin $keepReleases)
$backupBytes = ($deleteBackups | Measure-Object Length -Sum).Sum
$releaseBytes = 0
foreach ($dir in $deleteReleases) {
    $releaseBytes += (Get-ChildItem $dir.FullName -File -Recurse -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum
}
Write-Host ("Database backups: keep {0}, remove {1} ({2:N2} GB)" -f $keepBackups.Count,$deleteBackups.Count,($backupBytes/1GB))
Write-Host ("Release folders: keep {0}, remove {1} ({2:N2} GB)" -f $keepReleases.Count,$deleteReleases.Count,($releaseBytes/1GB))
if (-not $Apply) { Write-Host 'Preview only. Re-run with -Apply to perform the cleanup.'; return }
foreach ($file in $deleteBackups) {
    if ($PSCmdlet.ShouldProcess($file.FullName,'Delete expired database backup')) {
        Remove-Item -LiteralPath $file.FullName -Force
    }
}
foreach ($dir in $deleteReleases) {
    if ($PSCmdlet.ShouldProcess($dir.FullName,'Delete old release folder')) {
        Remove-Item -LiteralPath $dir.FullName -Recurse -Force
    }
}
Write-Host 'Retention cleanup completed.'
