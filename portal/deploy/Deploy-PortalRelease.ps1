[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$PackagePath,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_$#@]*$')][string]$Database,
    [string]$ServerInstance = 'localhost',
    [string]$SiteName = 'SabaWorkPortal',
    [string]$ReleaseRoot = 'C:\SabaWorkPortal_Releases',
    [string]$BackupDirectory = 'E:\SabaWorkPortal_Backups',
    [string]$HealthUrl = 'https://192.168.10.10/health/ready',
    [string]$LoginUrl = 'https://192.168.10.10/Account/Login',
    [string]$SqlCmdPath = 'sqlcmd.exe',
    [switch]$AllowDestructiveMigrations,
    [switch]$AllowPendingMigrations
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function ConvertTo-SqlLiteral([string]$Value) { return "N'" + $Value.Replace("'", "''") + "'" }
function ConvertTo-SqlIdentifier([string]$Value) { return '[' + $Value.Replace(']', ']]') + ']' }

function Invoke-SqlChecked {
    param(
        [Parameter(Mandatory)][string]$Query,
        [Parameter(Mandatory)][string]$TargetDatabase
    )
    $output = & $SqlCmdPath -S $ServerInstance -E -C -b -r 0 -W -h -1 -d $TargetDatabase -Q $Query 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "sqlcmd failed for database '$TargetDatabase' (exit $LASTEXITCODE): $($output -join [Environment]::NewLine)"
    }
    return $output
}

function Test-HttpEndpoint {
    param([Parameter(Mandatory)][string]$Url, [Parameter(Mandatory)][string]$ExpectedCode)
    $bodyFile = Join-Path ([IO.Path]::GetTempPath()) ("portal-health-" + [guid]::NewGuid().ToString('N') + '.txt')
    try {
        $code = & curl.exe --ipv4 --silent --show-error --insecure --max-time 20 --output $bodyFile --write-out '%{http_code}' $Url
        if ($LASTEXITCODE -ne 0 -or (($code -join '').Trim() -ne $ExpectedCode)) {
            $body = if (Test-Path $bodyFile) { Get-Content $bodyFile -Raw } else { '' }
            throw "HTTP check failed for '$Url'. Expected $ExpectedCode, got $code. Body: $body"
        }
        $body = ''
        if (Test-Path $bodyFile) { $body = Get-Content $bodyFile -Raw }
        return $body
    }
    finally {
        Remove-Item -LiteralPath $bodyFile -Force -ErrorAction SilentlyContinue
    }
}

function Compress-ArchiveWithRetry {
    param([Parameter(Mandatory)][string]$Path, [Parameter(Mandatory)][string]$DestinationPath, [int]$Attempts = 6)
    for ($attempt = 1; $attempt -le $Attempts; $attempt++) {
        try {
            Compress-Archive -Path $Path -DestinationPath $DestinationPath -CompressionLevel Optimal -Force -ErrorAction Stop
            return
        }
        catch {
            if ($attempt -ge $Attempts) { throw }
            Start-Sleep -Seconds ([Math]::Min(15, 2 * $attempt))
        }
    }
}
function Wait-ForIisWorkerExit {
    param([Parameter(Mandatory)][string]$AppPoolName, [int]$TimeoutSeconds = 90)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $workers = @(Get-CimInstance Win32_Process -Filter "Name='w3wp.exe'" -ErrorAction SilentlyContinue |
            Where-Object { $_.CommandLine -match ('-ap\s+"' + [regex]::Escape($AppPoolName) + '"') })
        if ($workers.Count -eq 0) { return }
        Start-Sleep -Seconds 1
    } while ((Get-Date) -lt $deadline)
    $processIds = ($workers | ForEach-Object { $_.ProcessId }) -join ','
    throw "IIS worker process for application pool '$AppPoolName' did not exit within $TimeoutSeconds seconds. PID(s): $processIds"
}

function Set-IisAppPoolState {
    param(
        [Parameter(Mandatory)][string]$AppPoolName,
        [Parameter(Mandatory)][ValidateSet('Started','Stopped')][string]$DesiredState,
        [ValidateRange(1,180)][int]$TimeoutSeconds = 90
    )
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $lastError = ''
    do {
        try {
            $state = (Get-WebAppPoolState -Name $AppPoolName -ErrorAction Stop).Value
            if ($state -eq $DesiredState) { return }
            if ($DesiredState -eq 'Stopped' -and $state -notin @('Stopped','Stopping','Starting')) {
                Stop-WebAppPool -Name $AppPoolName -ErrorAction Stop
            }
            elseif ($DesiredState -eq 'Started' -and $state -notin @('Started','Starting','Stopping')) {
                Start-WebAppPool -Name $AppPoolName -ErrorAction Stop
            }
        }
        catch {
            # WAS can briefly reject control messages while a pool is transitioning.
            # Re-read its state and retry rather than failing the deployment mid-switch.
            $lastError = $_.Exception.Message
        }
        Start-Sleep -Seconds 1
    } while ((Get-Date) -lt $deadline)

    try { $finalState = (Get-WebAppPoolState -Name $AppPoolName -ErrorAction Stop).Value }
    catch { $finalState = 'Unknown' }
    throw "IIS application pool '$AppPoolName' did not reach '$DesiredState' within $TimeoutSeconds seconds. Final state: $finalState. Last error: $lastError"
}
if (-not (Get-Command $SqlCmdPath -ErrorAction SilentlyContinue)) { throw "sqlcmd was not found: $SqlCmdPath" }
if (-not (Get-Command curl.exe -ErrorAction SilentlyContinue)) { throw 'curl.exe is required for post-deployment health checks.' }
Import-Module WebAdministration -ErrorAction Stop

$PackagePath = (Resolve-Path -LiteralPath $PackagePath -ErrorAction Stop).Path
$manifestPath = Join-Path $PackagePath 'deployment-manifest.json'
$migrationPath = Join-Path $PackagePath 'database\Apply-Migrations.sql'
foreach ($required in @((Join-Path $PackagePath 'SabaWorkPortal.dll'), (Join-Path $PackagePath 'web.config'), $manifestPath, $migrationPath, (Join-Path $PackagePath 'wwwroot\analytics\main.js'), (Join-Path $PackagePath 'wwwroot\analytics\styles.css'), (Join-Path $PackagePath 'wwwroot\css\finance-ratios.css'))) {
    if (-not (Test-Path -LiteralPath $required -PathType Leaf)) { throw "Release package is incomplete: $required" }
}
if ((Get-Item (Join-Path $PackagePath 'wwwroot\analytics\main.js')).Length -lt 10000 -or
    (Get-Item (Join-Path $PackagePath 'wwwroot\analytics\styles.css')).Length -lt 1000) {
    throw 'Angular analytics bundles are unexpectedly small; refusing an incomplete release package.'
}

$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$releaseNotesPath = Join-Path $PackagePath 'wwwroot\release-notes.json'
if (-not (Test-Path -LiteralPath $releaseNotesPath -PathType Leaf)) { throw 'Release package is missing wwwroot\release-notes.json.' }
$releaseNotes = Get-Content -LiteralPath $releaseNotesPath -Raw | ConvertFrom-Json
if (-not $releaseNotes -or $releaseNotes.Count -lt 1) { throw 'Release history is empty or invalid.' }
$latestRelease = @($releaseNotes | Sort-Object { [DateTime]$_.releasedAtUtc } -Descending | Select-Object -First 1)[0]
if ([string]::IsNullOrWhiteSpace([string]$latestRelease.version)) { throw 'Latest release entry has no version.' }
if ($manifest.releaseVersion -and $manifest.releaseVersion -ne $latestRelease.version) {
    throw 'Deployment manifest releaseVersion does not match wwwroot/release-notes.json.'
}
$commit = [string]$manifest.commit
if ($commit -notmatch '^[0-9a-f]{40}$') { throw "Invalid commit SHA in deployment manifest: '$commit'" }
$migrationSql = Get-Content -LiteralPath $migrationPath -Raw
if ($migrationSql -match '(?im)^\s*USE\s+\[') {
    throw 'Migration SQL must not contain a hard-coded USE database statement. The target database is selected by sqlcmd -d.'
}
$migrationManifestPath = Join-Path $PackagePath 'database\MigrationManifest.json'
if (-not (Test-Path -LiteralPath $migrationManifestPath -PathType Leaf)) { throw 'MigrationManifest.json is missing from the release package.' }
$migrationManifest = Get-Content -LiteralPath $migrationManifestPath -Raw | ConvertFrom-Json
$scriptHash = (Get-FileHash -LiteralPath $migrationPath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($migrationManifest.sqlSha256 -ne $scriptHash) { throw 'Migration SQL SHA256 does not match MigrationManifest.json.' }
$expectedMigrations = @($migrationManifest.migrationIds | ForEach-Object { [string]$_ })
$legacyMigrations = @($migrationManifest.legacyMigrationIds | ForEach-Object { [string]$_ })
$acceptedMigrations = @($expectedMigrations + $legacyMigrations | Sort-Object -Unique)
if ($expectedMigrations.Count -eq 0 -or $migrationManifest.migrationCount -ne $expectedMigrations.Count -or
    $migrationManifest.latestMigration -ne ($expectedMigrations | Sort-Object | Select-Object -Last 1) -or
    @($expectedMigrations | Where-Object { $_ -in $legacyMigrations }).Count -gt 0) {
    throw 'Migration manifest contains an empty, overlapping, or inconsistent migration list.'
}
$scriptMigrationIds = @([regex]::Matches($migrationSql, "WHERE\s+\[MigrationId\]\s*=\s*N'([^']+)'") | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
if (@($scriptMigrationIds | Where-Object { $_ -notin $expectedMigrations }).Count -gt 0 -or
    @($expectedMigrations | Where-Object { $_ -notin $scriptMigrationIds }).Count -gt 0) {
    throw 'MigrationManifest.json does not match the migration IDs embedded in the SQL script.'
}

$site = Get-Website -Name $SiteName -ErrorAction Stop
$oldPath = [IO.Path]::GetFullPath([Environment]::ExpandEnvironmentVariables($site.PhysicalPath))
if (-not (Test-Path -LiteralPath $oldPath -PathType Container)) { throw "Current IIS physical path does not exist: $oldPath" }
$appPoolName = $site.ApplicationPool
$auditedReportRoot = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::CommonApplicationData)) 'SabaWorkPortal\AuditedReports'
New-Item -ItemType Directory -Path $auditedReportRoot -Force | Out-Null
& icacls.exe $auditedReportRoot /grant ("IIS AppPool\$appPoolName" + ':(OI)(CI)(M)') /T | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Could not grant IIS app pool '$appPoolName' access to audited report storage." }
$releaseRootFull = [IO.Path]::GetFullPath($ReleaseRoot)
$oldPrefix = $oldPath.TrimEnd('\') + '\'
if ($releaseRootFull.StartsWith($oldPrefix, [StringComparison]::OrdinalIgnoreCase) -or
    $releaseRootFull.Equals($oldPath, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'ReleaseRoot must be outside the current IIS application directory.'
}
$releasePath = Join-Path $releaseRootFull $commit
if (Test-Path -LiteralPath $releasePath) { throw "Release directory already exists; refusing to overwrite it: $releasePath" }

$databaseState = (Invoke-SqlChecked -TargetDatabase 'master' -Query "SET NOCOUNT ON; SELECT state_desc FROM sys.databases WHERE name = $(ConvertTo-SqlLiteral $Database);") -join ''
if ($databaseState.Trim() -ne 'ONLINE') { throw "Target database '$Database' is not ONLINE (state '$databaseState')." }

$historyQuery = "SET NOCOUNT ON; IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL THROW 51001, 'EF migration history table is missing.', 1; SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;"
$beforeOutput = Invoke-SqlChecked -TargetDatabase $Database -Query $historyQuery
$beforeMigrations = @($beforeOutput | ForEach-Object { "$_".Trim() } | Where-Object { $_ -match '^\d{14}_' })
$unknownBefore = @($beforeMigrations | Where-Object { $_ -notin $acceptedMigrations })
if ($unknownBefore.Count -gt 0) {
    throw "Database contains migrations not present in this release. Refusing a possible downgrade/divergent-branch deployment: $($unknownBefore -join ', ')"
}

$pendingMigrations = @($expectedMigrations | Where-Object { $_ -notin $beforeMigrations })
if ($pendingMigrations.Count -gt 0) {
    if (-not $AllowPendingMigrations) {
        throw "Pending EF migrations detected: $($pendingMigrations -join ', '). No database changes were made. Re-run only after explicit approval with -AllowPendingMigrations."
    }
    $destructiveMigrationPattern = '(?im)^\s*(?:DROP\s+TABLE\b|TRUNCATE\s+TABLE\b|DELETE\s+FROM\b|ALTER\s+TABLE[^\r\n]*\bDROP\s+COLUMN\b)'
    $destructiveStatements = @([regex]::Matches($migrationSql, $destructiveMigrationPattern))
    if ($destructiveStatements.Count -gt 0 -and -not $AllowDestructiveMigrations) {
        $examples = @($destructiveStatements | Select-Object -First 5 | ForEach-Object { $_.Value.Trim() })
        throw "Potentially destructive pending database migration detected. Explicit -AllowDestructiveMigrations approval is required. Matches: $($examples -join '; ')"
    }
}
else {
    Write-Host "No pending EF migrations detected; the database migration script will be skipped."
}

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
New-Item -ItemType Directory -Path $BackupDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $releaseRootFull -Force | Out-Null
$backupRootFull = [IO.Path]::GetFullPath($BackupDirectory)
$siteBackupFile = Join-Path $backupRootFull "$SiteName-$stamp-pre-$($commit.Substring(0,8))-site.zip"
$dpRoot = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::CommonApplicationData)) 'SabaWorkPortal'
$dpBackupFile = $null
$dpBackupHash = $null
$privateDataBackupFile = $null
$privateDataBackupHash = $null
$oldSettingsPath = Join-Path $oldPath 'appsettings.json'
$privateStorageRoot = $null
if (Test-Path -LiteralPath $oldSettingsPath -PathType Leaf) {
    $oldSettings = Get-Content -LiteralPath $oldSettingsPath -Raw | ConvertFrom-Json
    $portalSettingsProperty = $oldSettings.PSObject.Properties['Portal']
    if ($null -ne $portalSettingsProperty -and $null -ne $portalSettingsProperty.Value) {
        $privateStorageProperty = $portalSettingsProperty.Value.PSObject.Properties['PrivateStoragePath']
        if ($null -ne $privateStorageProperty) {
            $privateStorageRoot = [string]$privateStorageProperty.Value
        }
    }
}
if ([string]::IsNullOrWhiteSpace($privateStorageRoot)) {
    $privateStorageRoot = Join-Path ([IO.Path]::GetPathRoot($oldPath)) 'SabaWorkPortal_Data'
}
$privateStorageRoot = [IO.Path]::GetFullPath($privateStorageRoot)
$privateStoragePrefix = $oldPath.TrimEnd([char]92) + [char]92
$releaseRootPrefix = $releaseRootFull.TrimEnd([char]92) + [char]92
if ($privateStorageRoot.Equals($oldPath, [StringComparison]::OrdinalIgnoreCase) -or $privateStorageRoot.StartsWith($privateStoragePrefix, [StringComparison]::OrdinalIgnoreCase) -or $privateStorageRoot.Equals($releaseRootFull, [StringComparison]::OrdinalIgnoreCase) -or $privateStorageRoot.StartsWith($releaseRootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Portal:PrivateStoragePath must be outside all versioned IIS release directories.'
}
if (-not (Test-Path -LiteralPath $privateStorageRoot -PathType Container)) {
    New-Item -ItemType Directory -Path $privateStorageRoot -Force | Out-Null
}
$backupSiteWasStarted = (Get-WebsiteState -Name $SiteName).Value -eq 'Started'
$backupPoolWasStarted = (Get-WebAppPoolState -Name $appPoolName).Value -eq 'Started'
try {
    # Stop the site as well as its dedicated pool so incoming requests cannot
    # reactivate w3wp while the old publish directory is being archived.
    if ($backupSiteWasStarted) {
        Stop-Website -Name $SiteName
        $siteStopDeadline = (Get-Date).AddSeconds(90)
        while ((Get-WebsiteState -Name $SiteName).Value -ne 'Stopped' -and (Get-Date) -lt $siteStopDeadline) {
            Start-Sleep -Seconds 1
        }
        if ((Get-WebsiteState -Name $SiteName).Value -ne 'Stopped') {
            throw "IIS website '$SiteName' did not stop in time for a consistent backup."
        }
    }
    if ($backupPoolWasStarted) {
        Set-IisAppPoolState -AppPoolName $appPoolName -DesiredState 'Stopped' -TimeoutSeconds 90
    }
    Wait-ForIisWorkerExit -AppPoolName $appPoolName -TimeoutSeconds 90

    Compress-ArchiveWithRetry -Path (Join-Path $oldPath '*') -DestinationPath $siteBackupFile
    if (-not (Test-Path -LiteralPath $siteBackupFile -PathType Leaf) -or (Get-Item -LiteralPath $siteBackupFile).Length -lt 1024) {
        throw 'Pre-release site file backup is missing or unexpectedly small.'
    }
    $siteBackupHash = (Get-FileHash -LiteralPath $siteBackupFile -Algorithm SHA256).Hash

        # Move legacy release-local user files into the stable ProgramData store before backing it up.
    $profilePhotosRoot = Join-Path $dpRoot 'ProfilePhotos'
    $messageFilesRoot = Join-Path $dpRoot 'MessageFiles'
    New-Item -ItemType Directory -Path $profilePhotosRoot,$messageFilesRoot -Force | Out-Null

    $legacyProfilePhotos = Join-Path $oldPath 'wwwroot\uploads\profiles'
    if (Test-Path -LiteralPath $legacyProfilePhotos -PathType Container) {
        & robocopy.exe $legacyProfilePhotos $profilePhotosRoot /E /COPY:DAT /DCOPY:DAT /R:2 /W:1 /XJ /NFL /NDL /NP
        if ($LASTEXITCODE -ge 8) { throw 'Could not migrate legacy profile photos to persistent storage.' }
        $sourceCount = @(Get-ChildItem -LiteralPath $legacyProfilePhotos -File -Recurse -Force).Count
        $targetCount = @(Get-ChildItem -LiteralPath $profilePhotosRoot -File -Recurse -Force).Count
        if ($targetCount -lt $sourceCount) { throw 'Profile photo migration verification failed.' }
    }

    $legacyMessageFiles = Join-Path $oldPath 'App_Data\MessageFiles'
    if (Test-Path -LiteralPath $legacyMessageFiles -PathType Container) {
        & robocopy.exe $legacyMessageFiles $messageFilesRoot /E /COPY:DAT /DCOPY:DAT /R:2 /W:1 /XJ /NFL /NDL /NP
        if ($LASTEXITCODE -ge 8) { throw 'Could not migrate legacy message attachments to persistent storage.' }
        $sourceCount = @(Get-ChildItem -LiteralPath $legacyMessageFiles -File -Recurse -Force).Count
        $targetCount = @(Get-ChildItem -LiteralPath $messageFilesRoot -File -Recurse -Force).Count
        if ($targetCount -lt $sourceCount) { throw 'Message attachment migration verification failed.' }
    }
if (Test-Path -LiteralPath $dpRoot -PathType Container) {
        $dpBackupFile = Join-Path $backupRootFull "$SiteName-$stamp-pre-$($commit.Substring(0,8))-persistent.zip"
        Compress-ArchiveWithRetry -Path (Join-Path $dpRoot '*') -DestinationPath $dpBackupFile
        if (-not (Test-Path -LiteralPath $dpBackupFile -PathType Leaf) -or (Get-Item -LiteralPath $dpBackupFile).Length -lt 256) {
            throw 'Pre-release persistent data backup is missing or unexpectedly small.'
        }
        $dpBackupHash = (Get-FileHash -LiteralPath $dpBackupFile -Algorithm SHA256).Hash
    }

    if (Test-Path -LiteralPath $privateStorageRoot -PathType Container) {
        # Empty directories (for example, a newly provisioned PersonnelPhotos folder) are
        # not private data and can produce a tiny ZIP that is not a meaningful backup.
        # Require at least one file, including hidden files, before creating the archive.
        $privateStorageFiles = @(Get-ChildItem -LiteralPath $privateStorageRoot -File -Recurse -Force)
        if ($privateStorageFiles.Count -gt 0) {
            $privateDataBackupFile = Join-Path $backupRootFull "$SiteName-$stamp-pre-$($commit.Substring(0,8))-private-data.zip"
            Add-Type -AssemblyName System.IO.Compression.FileSystem -ErrorAction Stop
            [System.IO.Compression.ZipFile]::CreateFromDirectory($privateStorageRoot, $privateDataBackupFile, [System.IO.Compression.CompressionLevel]::Optimal, $false)
            if (-not (Test-Path -LiteralPath $privateDataBackupFile -PathType Leaf) -or (Get-Item -LiteralPath $privateDataBackupFile).Length -le 0) {
                throw 'Pre-release private storage backup file is missing or empty.'
            }
            $privateArchive = [System.IO.Compression.ZipFile]::OpenRead($privateDataBackupFile)
            try {
                if ($privateArchive.Entries.Count -lt 1) {
                    throw 'Pre-release private storage backup contains no file entries.'
                }
            }
            finally {
                $privateArchive.Dispose()
            }
            $privateDataBackupHash = (Get-FileHash -LiteralPath $privateDataBackupFile -Algorithm SHA256).Hash
        }
        else {
            Write-Host 'Private storage contains no files; empty directory structure will be retained without a data archive.'
        }
    }
}
finally {
    # Never leave the live site stopped if a backup step fails.
    if ($backupPoolWasStarted) {
        Set-IisAppPoolState -AppPoolName $appPoolName -DesiredState 'Started' -TimeoutSeconds 90
    }
    if ($backupSiteWasStarted -and (Get-WebsiteState -Name $SiteName).Value -ne 'Started') {
        Start-Website -Name $SiteName
    }
}
$backupFile = Join-Path ([IO.Path]::GetFullPath($BackupDirectory)) "$Database-$stamp-pre-$($commit.Substring(0,8)).bak"
$backupSqlPath = $backupFile.Replace('\','/')
$dbId = ConvertTo-SqlIdentifier $Database
$backupLiteral = ConvertTo-SqlLiteral $backupSqlPath

$runnerSql = Join-Path ([IO.Path]::GetTempPath()) ("portal-migrate-" + [guid]::NewGuid().ToString('N') + '.sql')
$lockResource = "Portal:${Database}:EFMigrations"
$lockSql = @"
SET NOCOUNT ON;
DECLARE @lockResult int;
EXEC @lockResult = sys.sp_getapplock @Resource = $(ConvertTo-SqlLiteral $lockResource), @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 60000;
IF @lockResult < 0 THROW 51002, 'Could not acquire the database migration lock.', 1;
GO
"@
$unlockSql = @"
GO
DECLARE @releaseResult int;
EXEC @releaseResult = sys.sp_releaseapplock @Resource = $(ConvertTo-SqlLiteral $lockResource), @LockOwner = 'Session';
IF @releaseResult < 0 THROW 51003, 'Could not release the database migration lock cleanly.', 1;
GO
"@
$siteSwitched = $false
$appPoolWasStarted = (Get-WebAppPoolState -Name $appPoolName).Value -eq 'Started'
$siteWasStarted = (Get-WebsiteState -Name $SiteName).Value -eq 'Started'
try {
    if ($appPoolWasStarted) {
        Set-IisAppPoolState -AppPoolName $appPoolName -DesiredState 'Stopped' -TimeoutSeconds 90
    }
    Wait-ForIisWorkerExit -AppPoolName $appPoolName -TimeoutSeconds 90

    # Refresh file backups after the final stop so DB rows and file assets share one quiescent window.
    if (Test-Path -LiteralPath $dpRoot -PathType Container) {
        Compress-ArchiveWithRetry -Path (Join-Path $dpRoot '*') -DestinationPath $dpBackupFile
        if (-not (Test-Path -LiteralPath $dpBackupFile -PathType Leaf) -or (Get-Item -LiteralPath $dpBackupFile).Length -lt 256) {
            throw 'Final persistent data backup is missing or unexpectedly small.'
        }
        $dpBackupHash = (Get-FileHash -LiteralPath $dpBackupFile -Algorithm SHA256).Hash
    }
    if (-not [string]::IsNullOrWhiteSpace([string]$privateDataBackupFile)) {
        Compress-Archive -Path (Join-Path $privateStorageRoot '*') -DestinationPath $privateDataBackupFile -CompressionLevel Optimal -Force
        if (-not (Test-Path -LiteralPath $privateDataBackupFile -PathType Leaf) -or (Get-Item -LiteralPath $privateDataBackupFile).Length -lt 256) {
            throw 'Final private storage backup is missing or unexpectedly small.'
        }
        $privateDataBackupHash = (Get-FileHash -LiteralPath $privateDataBackupFile -Algorithm SHA256).Hash
    }

    if ($PSCmdlet.ShouldProcess("$ServerInstance / $Database", "Create and verify pre-release SQL backup '$backupFile'")) {
        $engineEditionOutput = Invoke-SqlChecked -TargetDatabase 'master' -Query "SET NOCOUNT ON; SELECT CAST(SERVERPROPERTY('EngineEdition') AS int);"
        $engineEdition = [int](($engineEditionOutput -join '').Trim())
        $backupOptions = if ($engineEdition -eq 4) { 'COPY_ONLY, CHECKSUM, INIT' } else { 'COPY_ONLY, COMPRESSION, CHECKSUM, INIT' }
        Write-Host "SQL Server EngineEdition=$engineEdition; backup options: $backupOptions"
        Invoke-SqlChecked -TargetDatabase 'master' -Query "BACKUP DATABASE $dbId TO DISK = $backupLiteral WITH $backupOptions;" | Out-Null
        Invoke-SqlChecked -TargetDatabase 'master' -Query "RESTORE VERIFYONLY FROM DISK = $backupLiteral WITH CHECKSUM;" | Out-Null
        if (-not (Test-Path -LiteralPath $backupFile -PathType Leaf)) { throw 'SQL Server reported backup success but the backup file is not visible on this host.' }
        $backupHash = (Get-FileHash -LiteralPath $backupFile -Algorithm SHA256).Hash
    }
    else {
        throw 'SQL backup step was not approved; deployment cancelled.'
    }

    if ($pendingMigrations.Count -gt 0) {
        if (-not $PSCmdlet.ShouldProcess("$ServerInstance / $Database", "Apply approved EF migrations under SQL application lock")) {
            throw 'Database migration step was not approved; deployment cancelled.'
        }
        Set-Content -LiteralPath $runnerSql -Value $lockSql -Encoding UTF8
        Get-Content -LiteralPath $migrationPath | Add-Content -LiteralPath $runnerSql -Encoding UTF8
        Add-Content -LiteralPath $runnerSql -Value $unlockSql -Encoding UTF8
        $output = & $SqlCmdPath -S $ServerInstance -E -C -I -b -r 0 -d $Database -i $runnerSql 2>&1
        if ($LASTEXITCODE -ne 0) { throw "EF migration script failed for '$Database' (exit $LASTEXITCODE): $($output -join [Environment]::NewLine)" }
    }
    else {
        Write-Host "No pending EF migrations; SQL migration execution skipped."
    }

    $afterOutput = Invoke-SqlChecked -TargetDatabase $Database -Query $historyQuery
$afterMigrations = @($afterOutput | ForEach-Object { "$_".Trim() } | Where-Object { $_ -match '^\d{14}_' })
    $missing = @($expectedMigrations | Where-Object { $_ -notin $afterMigrations })
    $unknownAfter = @($afterMigrations | Where-Object { $_ -notin $acceptedMigrations })
    if ($missing.Count -gt 0 -or $unknownAfter.Count -gt 0) {
        throw "Migration history verification failed. Missing=[$($missing -join ', ')] Unknown=[$($unknownAfter -join ', ')]"
    }

    New-Item -ItemType Directory -Path $releasePath -Force | Out-Null
    & robocopy.exe $PackagePath $releasePath /E /COPY:DAT /R:2 /W:1 /NFL /NDL /NP /XD (Join-Path $PackagePath 'database') (Join-Path $PackagePath 'deploy')
    if ($LASTEXITCODE -ge 8) { throw "Copying release package failed (robocopy exit $LASTEXITCODE)." }
    $releaseAnalyticsMain = Join-Path $releasePath 'wwwroot\analytics\main.js'
    $releaseAnalyticsStyles = Join-Path $releasePath 'wwwroot\analytics\styles.css'
    if (-not (Test-Path -LiteralPath $releaseAnalyticsMain -PathType Leaf) -or
        -not (Test-Path -LiteralPath $releaseAnalyticsStyles -PathType Leaf) -or
        (Get-Item -LiteralPath $releaseAnalyticsMain).Length -lt 10000 -or
        (Get-Item -LiteralPath $releaseAnalyticsStyles).Length -lt 1000) {
        throw 'Angular analytics assets were not copied completely; refusing to switch IIS to this release.'
    }

function Get-FlatReleaseEntries {
    param([object]$Value)
    $flat = [Collections.Generic.List[object]]::new()
    foreach ($item in $Value) {
        if ($null -eq $item) { continue }
        if ($item -is [System.Array]) {
            foreach ($nested in (Get-FlatReleaseEntries -Value $item)) { $flat.Add($nested) }
        }
        else { $flat.Add($item) }
    }
    return $flat.ToArray()
}
    # Merge the installed history with the package history; the installed copy is authoritative for deployment state.
    $packageNotesPath = Join-Path $releasePath 'wwwroot\release-notes.json'
    $previousNotesPath = Join-Path $oldPath 'wwwroot\release-notes.json'
    $packageParsed = Get-Content -LiteralPath $packageNotesPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $packageEntries = @(Get-FlatReleaseEntries -Value $packageParsed)
    $previousEntries = @()
    if (Test-Path -LiteralPath $previousNotesPath -PathType Leaf) {
        $previousParsed = Get-Content -LiteralPath $previousNotesPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $previousEntries = @(Get-FlatReleaseEntries -Value $previousParsed)
    }
    $mergedEntries = [Collections.Generic.List[object]]::new()
    $entryIndexes = @{}
    foreach ($entry in $packageEntries) {
        $shaProperty = $entry.PSObject.Properties['commitSha']
        $key = if ($null -ne $shaProperty -and -not [string]::IsNullOrWhiteSpace([string]$shaProperty.Value)) { 'sha:' + [string]$shaProperty.Value } else { 'version:' + [string]$entry.version }
        if (-not $entryIndexes.ContainsKey($key)) { $entryIndexes[$key] = $mergedEntries.Count; $mergedEntries.Add($entry) }
    }
    foreach ($entry in $previousEntries) {
        $shaProperty = $entry.PSObject.Properties['commitSha']
        $key = if ($null -ne $shaProperty -and -not [string]::IsNullOrWhiteSpace([string]$shaProperty.Value)) { 'sha:' + [string]$shaProperty.Value } else { 'version:' + [string]$entry.version }
        if ($entryIndexes.ContainsKey($key)) {
            $statusProperty = $entry.PSObject.Properties['status']
            if ($null -ne $statusProperty -and [string]$statusProperty.Value -eq 'deployed') { $mergedEntries[$entryIndexes[$key]] = $entry }
        }
        else { $entryIndexes[$key] = $mergedEntries.Count; $mergedEntries.Add($entry) }
    }
    $mergedJson = ConvertTo-Json -InputObject $mergedEntries.ToArray() -Depth 20
    [IO.File]::WriteAllText($packageNotesPath, $mergedJson + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
    # Preserve instance-specific configuration and existing log history.
    # Preserve custom local fonts when a package does not yet ship a bundled font set.
    # This prevents a code-only update from silently dropping previously installed Persian font files.
    $previousFonts = Join-Path $oldPath 'wwwroot\fonts'
    $releaseFonts = Join-Path $releasePath 'wwwroot\fonts'
    if ((Test-Path -LiteralPath $previousFonts -PathType Container) -and
        -not (Test-Path -LiteralPath $releaseFonts -PathType Container)) {
        New-Item -ItemType Directory -Path (Split-Path -Parent $releaseFonts) -Force | Out-Null
        Copy-Item -LiteralPath $previousFonts -Destination $releaseFonts -Recurse -Force
    }

    Get-ChildItem -LiteralPath $oldPath -File -Filter 'appsettings*.json' -ErrorAction SilentlyContinue |
        Copy-Item -Destination $releasePath -Force

    # Preserve production secrets and connection strings, but apply approved branding
    # values from the new source release so the portal's visible identity can be updated.
    $packageSettingsPath = Join-Path $PackagePath 'appsettings.json'
    $releaseSettingsPath = Join-Path $releasePath 'appsettings.json'
    if ((Test-Path -LiteralPath $packageSettingsPath -PathType Leaf) -and
        (Test-Path -LiteralPath $releaseSettingsPath -PathType Leaf)) {
        $packageSettings = Get-Content -LiteralPath $packageSettingsPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $releaseSettings = Get-Content -LiteralPath $releaseSettingsPath -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($null -ne $packageSettings.Portal) {
            if ($null -eq $releaseSettings.Portal) {
                $releaseSettings | Add-Member -NotePropertyName Portal -NotePropertyValue ([pscustomobject]@{})
            }
            foreach ($brandingKey in @('CompanyName', 'DisplayName', 'Tagline', 'DeveloperCredit', 'DeveloperWebsite')) {
                $newValue = $packageSettings.Portal.PSObject.Properties[$brandingKey]
                if ($null -ne $newValue -and -not [string]::IsNullOrWhiteSpace([string]$newValue.Value)) {
                    $releaseSettings.Portal | Add-Member -NotePropertyName $brandingKey -NotePropertyValue $newValue.Value -Force
                }
            }
            $mergedSettingsJson = ConvertTo-Json -InputObject $releaseSettings -Depth 50
            [IO.File]::WriteAllText($releaseSettingsPath, $mergedSettingsJson, [System.Text.UTF8Encoding]::new($false))
        }
    }
    foreach ($persistentName in @('web.config', 'logs', 'App_Data')) {
        $source = Join-Path $oldPath $persistentName
        if (Test-Path -LiteralPath $source) {
            Copy-Item -LiteralPath $source -Destination $releasePath -Recurse -Force
        }
    }

    # The audited-report page accepts a 50 MiB PDF plus multipart overhead.
    # IIS requestFiltering defaults lower and can reject the upload before ASP.NET Core.
    $releaseWebConfigPath = Join-Path $releasePath 'web.config'
    [xml]$releaseWebConfig = Get-Content -LiteralPath $releaseWebConfigPath -Raw
    $systemWebServer = $releaseWebConfig.SelectSingleNode('/configuration/location/system.webServer')
    if ($null -eq $systemWebServer) {
        throw 'The preserved production web.config has no system.webServer node.'
    }
    $securityNode = $systemWebServer.SelectSingleNode('security')
    if ($null -eq $securityNode) {
        $securityNode = $releaseWebConfig.CreateElement('security')
        [void]$systemWebServer.AppendChild($securityNode)
    }
    $filteringNode = $securityNode.SelectSingleNode('requestFiltering')
    if ($null -eq $filteringNode) {
        $filteringNode = $releaseWebConfig.CreateElement('requestFiltering')
        [void]$securityNode.AppendChild($filteringNode)
    }
    $limitsNode = $filteringNode.SelectSingleNode('requestLimits')
    if ($null -eq $limitsNode) {
        $limitsNode = $releaseWebConfig.CreateElement('requestLimits')
        [void]$filteringNode.AppendChild($limitsNode)
    }
    $limitsNode.SetAttribute('maxAllowedContentLength', '62914560')
    $releaseWebConfig.Save($releaseWebConfigPath)

    $poolIdentity = "IIS AppPool\$appPoolName"
    $persistentRoot = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::CommonApplicationData)) 'SabaWorkPortal'
    foreach ($folderName in @('Branding', 'CrmQuotationTemplates', 'DataProtectionKeys', 'MessageFiles', 'ProfilePhotos')) {
        New-Item -ItemType Directory -Path (Join-Path $persistentRoot $folderName) -Force | Out-Null
    }
    $persistentGrant = '{0}:(OI)(CI)M' -f $poolIdentity
    & icacls.exe $persistentRoot /grant $persistentGrant /T /C | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not grant the application pool access to persistent company files.' }
& icacls.exe $privateStorageRoot /grant $persistentGrant /T /C | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not grant the application pool access to private personnel storage.' }
    $readGrant = '{0}:(OI)(CI)RX' -f $poolIdentity
    & icacls.exe $releasePath /grant $readGrant /T /C | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not grant the IIS application pool read access to the new release.' }
    $modifyGrant = '{0}:(OI)(CI)M' -f $poolIdentity
    foreach ($persistentWritableName in @('logs', 'App_Data')) {
        $persistentWritablePath = Join-Path $releasePath $persistentWritableName
        New-Item -ItemType Directory -Path $persistentWritablePath -Force | Out-Null
        if ($persistentWritableName -eq 'App_Data') {
            $systemGrant = 'SYSTEM:(OI)(CI)F'
            $administratorsGrant = 'BUILTIN\Administrators:(OI)(CI)F'
            & icacls.exe $persistentWritablePath /inheritance:r /grant:r $modifyGrant $systemGrant $administratorsGrant /T /C | Out-Null
        }
        else {
            & icacls.exe $persistentWritablePath /grant $modifyGrant /T /C | Out-Null
        }
        if ($LASTEXITCODE -ne 0) { throw "Could not set persistent write permissions for '$persistentWritableName'." }
    }

    if (-not $PSCmdlet.ShouldProcess($SiteName, "Switch IIS physical path to release $commit")) {
        throw 'IIS release switch was not approved; deployment cancelled.'
    }
    if ($siteWasStarted -and (Get-WebsiteState -Name $SiteName).Value -ne 'Stopped') {
        Stop-Website -Name $SiteName
        $siteStopDeadline = (Get-Date).AddSeconds(90)
        while ((Get-WebsiteState -Name $SiteName).Value -ne 'Stopped' -and (Get-Date) -lt $siteStopDeadline) {
            Start-Sleep -Seconds 1
        }
        if ((Get-WebsiteState -Name $SiteName).Value -ne 'Stopped') {
            throw "IIS website '$SiteName' did not stop before the release switch."
        }
    }
    if ($appPoolWasStarted) { Set-IisAppPoolState -AppPoolName $appPoolName -DesiredState 'Stopped' -TimeoutSeconds 90 }
    Wait-ForIisWorkerExit -AppPoolName $appPoolName -TimeoutSeconds 90
    $appCmdPath = Join-Path $env:windir 'System32\inetsrv\appcmd.exe'
    if (-not (Test-Path -LiteralPath $appCmdPath)) { throw "IIS appcmd.exe was not found at '$appCmdPath'." }
    & $appCmdPath set vdir "$SiteName/" "/physicalPath:$releasePath" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "IIS appcmd failed to switch '$SiteName' to '$releasePath' (exit $LASTEXITCODE)." }
    $siteSwitched = $true
    $actualPhysicalPath = [IO.Path]::GetFullPath((Get-Website -Name $SiteName).PhysicalPath).TrimEnd([char]92)
    $expectedPhysicalPath = [IO.Path]::GetFullPath($releasePath).TrimEnd([char]92)
    if (-not [string]::Equals($actualPhysicalPath, $expectedPhysicalPath, [StringComparison]::OrdinalIgnoreCase)) {
        throw "IIS physical-path verification failed. Expected '$expectedPhysicalPath'; found '$actualPhysicalPath'."
    }
    Set-IisAppPoolState -AppPoolName $appPoolName -DesiredState 'Started' -TimeoutSeconds 90
    if ($siteWasStarted -and (Get-WebsiteState -Name $SiteName).Value -ne 'Started') { Start-Website -Name $SiteName }

    if ($siteSwitched) {
        $deadline = (Get-Date).AddSeconds(60)
        $ready = $false
        while ((Get-Date) -lt $deadline) {
            try {
                $body = Test-HttpEndpoint -Url $HealthUrl -ExpectedCode '200'
                if ($body -match '"status"\s*:\s*"ready"') { $ready = $true; break }
            }
            catch { Start-Sleep -Seconds 3 }
        }
        if (-not $ready) { throw "New release did not become ready within 60 seconds: $HealthUrl" }
        Test-HttpEndpoint -Url $LoginUrl -ExpectedCode '200' | Out-Null
        $portalOrigin = ([Uri]$LoginUrl).GetLeftPart([UriPartial]::Authority)
        Test-HttpEndpoint -Url "$portalOrigin/js/home-fx.js" -ExpectedCode '200' | Out-Null
        Test-HttpEndpoint -Url "$portalOrigin/js/home-motivation.js" -ExpectedCode '200' | Out-Null

        $dailyQuoteUrl = "$portalOrigin/api/widgets/daily-quote"
        $dailyQuoteReady = $false
        for ($attempt = 1; $attempt -le 60; $attempt++) {
            try {
                Test-HttpEndpoint -Url $dailyQuoteUrl -ExpectedCode '200' | Out-Null
                $quoteJson = & curl.exe -k -sS --max-time 20 $dailyQuoteUrl
                if ($LASTEXITCODE -eq 0) {
                    $quotePayload = $quoteJson | ConvertFrom-Json
                    if (-not [string]::IsNullOrWhiteSpace([string]$quotePayload.text) -and
                        -not [string]::IsNullOrWhiteSpace([string]$quotePayload.author) -and
                        [int]$quotePayload.total -ge 9000) {
                        $dailyQuoteReady = $true
                        break
                    }
                }
            }
            catch { }
            Start-Sleep -Seconds 5
        }
        if (-not $dailyQuoteReady) { throw 'Daily quote API did not finish loading the curated Persian quote library.' }
    }

    if ($siteSwitched) {
        $installedNotesPath = Join-Path $releasePath 'wwwroot\release-notes.json'
        $installedParsed = Get-Content -LiteralPath $installedNotesPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $installedNotes = @(Get-FlatReleaseEntries -Value $installedParsed)
        $currentEntry = @($installedNotes | Where-Object {
            $property = $_.PSObject.Properties['commitSha']
            $null -ne $property -and [string]$property.Value -eq $commit
        } | Select-Object -First 1)[0]
        if ($null -eq $currentEntry) { throw "Release history does not contain the deployed commit $commit." }
        $deployedAt = [DateTime]::UtcNow.ToString('o')
        foreach ($entry in $installedNotes) {
            $commitProperty = $entry.PSObject.Properties['commitSha']
            if ($null -ne $commitProperty -and [string]$commitProperty.Value -eq $commit) {
                if ($null -eq $entry.PSObject.Properties['status']) { $entry | Add-Member -NotePropertyName status -NotePropertyValue 'deployed' }
                else { $entry.status = 'deployed' }
                $entry | Add-Member -NotePropertyName deployedCommitSha -NotePropertyValue $commit -Force
                $entry | Add-Member -NotePropertyName deployedAtUtc -NotePropertyValue $deployedAt -Force
            }
        }
        $installedNotesJson = ConvertTo-Json -InputObject ([object[]]$installedNotes) -Depth 20
        [IO.File]::WriteAllText($installedNotesPath, $installedNotesJson + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
        $verifiedParsed = Get-Content -LiteralPath $installedNotesPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $verifiedNotes = @(Get-FlatReleaseEntries -Value $verifiedParsed)
        if ($verifiedNotes.Count -ne $installedNotes.Count) { throw 'Release history verification failed: entry count changed during serialization.' }
        $verifiedCurrent = @($verifiedNotes | Where-Object {
            $sha = $_.PSObject.Properties['commitSha']
            $status = $_.PSObject.Properties['status']
            $deployedSha = $_.PSObject.Properties['deployedCommitSha']
            $null -ne $sha -and [string]$sha.Value -eq $commit -and
                $null -ne $status -and [string]$status.Value -eq 'deployed' -and
                $null -ne $deployedSha -and [string]$deployedSha.Value -eq $commit
        })
        if ($verifiedCurrent.Count -ne 1) { throw 'Release history verification failed: active commit is not uniquely marked deployed.' }
    }
    $result = [ordered]@{
        Status = 'SUCCESS'
        Commit = $commit
        SiteName = $SiteName
        PreviousPhysicalPath = $oldPath
        ActivePhysicalPath = $releasePath
        Database = $Database
        MigrationCount = $afterMigrations.Count
        LatestMigration = ($afterMigrations | Sort-Object | Select-Object -Last 1)
        BackupFile = $backupFile
        BackupSha256 = $backupHash
        SiteBackupFile = $siteBackupFile
        SiteBackupSha256 = $siteBackupHash
        PersistentBackupFile = $dpBackupFile
        PersistentBackupSha256 = $dpBackupHash
        PrivateStorageRoot = $privateStorageRoot
        PrivateDataBackupFile = $privateDataBackupFile
        PrivateDataBackupSha256 = $privateDataBackupHash
        LegacyMigrationCount = $legacyMigrations.Count
        DeployedAtUtc = [DateTime]::UtcNow.ToString('o')
        ReadinessChecked = $true
    }
    $resultPath = Join-Path $BackupDirectory "release-$($commit.Substring(0,8))-$stamp.json"
    $result | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $resultPath -Encoding UTF8
    Write-Host "DEPLOYMENT_SUCCESS_COMMIT=$commit"
    Write-Host "DATABASE=$Database"
    Write-Host "MIGRATIONS_APPLIED_OR_VERIFIED=$($afterMigrations.Count)"
    Write-Host "ACTIVE_RELEASE=$releasePath"
    Write-Host "DATABASE_BACKUP=$backupFile"
    Write-Host "RESULT_MANIFEST=$resultPath"
}
catch {
    $failure = $_
    if (-not $siteSwitched -and $appPoolWasStarted) {
        Set-IisAppPoolState -AppPoolName $appPoolName -DesiredState 'Started' -TimeoutSeconds 90
    }
    if (-not $siteSwitched -and $siteWasStarted -and (Get-WebsiteState -Name $SiteName).Value -ne 'Started') {
        Start-Website -Name $SiteName
    }
    if (-not $siteSwitched -and (Test-Path -LiteralPath $releasePath)) {
        Remove-Item -LiteralPath $releasePath -Recurse -Force -ErrorAction SilentlyContinue
    }
    if ($siteSwitched) {
        Write-Warning 'Release health failed. Restoring the previous IIS physical path; database migrations remain applied and are not automatically rolled back.'
        try {
            if ((Get-WebsiteState -Name $SiteName).Value -ne 'Stopped') {
                Stop-Website -Name $SiteName
                $rollbackSiteStopDeadline = (Get-Date).AddSeconds(90)
                while ((Get-WebsiteState -Name $SiteName).Value -ne 'Stopped' -and (Get-Date) -lt $rollbackSiteStopDeadline) {
                    Start-Sleep -Seconds 1
                }
            }
            if ((Get-WebAppPoolState -Name $appPoolName).Value -ne 'Stopped') { Set-IisAppPoolState -AppPoolName $appPoolName -DesiredState 'Stopped' -TimeoutSeconds 90 }
            Wait-ForIisWorkerExit -AppPoolName $appPoolName -TimeoutSeconds 90
            # Keep the previous application compatible with files created during the new release.
            try {
                $legacyMessageTarget = Join-Path $oldPath 'App_Data\MessageFiles'
                $legacyProfileTarget = Join-Path $oldPath 'wwwroot\uploads\profiles'
                New-Item -ItemType Directory -Path $legacyMessageTarget,$legacyProfileTarget -Force | Out-Null
                $persistentMessages = Join-Path $dpRoot 'MessageFiles'
                $persistentProfiles = Join-Path $dpRoot 'ProfilePhotos'
                if (Test-Path -LiteralPath $persistentMessages -PathType Container) {
                    & robocopy.exe $persistentMessages $legacyMessageTarget /E /COPY:DAT /DCOPY:DAT /R:2 /W:1 /XJ /NFL /NDL /NP
                    if ($LASTEXITCODE -ge 8) { Write-Warning 'Could not fully mirror message files into the previous release before rollback.' }
                }
                if (Test-Path -LiteralPath $persistentProfiles -PathType Container) {
                    & robocopy.exe $persistentProfiles $legacyProfileTarget /E /COPY:DAT /DCOPY:DAT /R:2 /W:1 /XJ /NFL /NDL /NP
                    if ($LASTEXITCODE -ge 8) { Write-Warning 'Could not fully mirror profile photos into the previous release before rollback.' }
                }
            }
            catch {
                Write-Warning "Legacy file mirroring before rollback failed: $_"
            }
            $appCmdPath = Join-Path $env:windir 'System32\inetsrv\appcmd.exe'
            & $appCmdPath set vdir "$SiteName/" "/physicalPath:$oldPath" | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "IIS appcmd could not restore the previous path '$oldPath' (exit $LASTEXITCODE)." }
            $restoredPhysicalPath = [IO.Path]::GetFullPath((Get-Website -Name $SiteName).PhysicalPath).TrimEnd([char]92)
            $expectedOldPath = [IO.Path]::GetFullPath($oldPath).TrimEnd([char]92)
            if (-not [string]::Equals($restoredPhysicalPath, $expectedOldPath, [StringComparison]::OrdinalIgnoreCase)) {
                throw "IIS rollback verification failed. Expected '$expectedOldPath'; found '$restoredPhysicalPath'."
            }
            Set-IisAppPoolState -AppPoolName $appPoolName -DesiredState 'Started' -TimeoutSeconds 90
            if ($siteWasStarted -and (Get-WebsiteState -Name $SiteName).Value -ne 'Started') { Start-Website -Name $SiteName }
            try { Test-HttpEndpoint -Url $HealthUrl -ExpectedCode '200' | Out-Null; Test-HttpEndpoint -Url $LoginUrl -ExpectedCode '200' | Out-Null } catch { Write-Warning "Previous release was restored but its health check needs attention: $_" }
        }
        catch { Write-Warning "Automatic IIS path rollback failed. Previous path: $oldPath. Error: $_" }
    }
    throw $failure
}
finally {
    Remove-Item -LiteralPath $runnerSql -Force -ErrorAction SilentlyContinue
}
