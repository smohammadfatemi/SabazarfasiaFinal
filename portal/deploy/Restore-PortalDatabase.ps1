[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$ServerInstance,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$BackupFile,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_$#@]*$')][string]$TargetDatabase,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$DataDirectory,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$LogDirectory,
    [switch]$Force,
    [string]$SqlCmdPath = 'sqlcmd.exe'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-SqlCmdChecked {
    param([Parameter(Mandatory)][string]$Query, [string]$OutputFile)
    $sqlCmdArgs = @('-S', $ServerInstance, '-E', '-b', '-r', '1', '-W', '-h', '-1', '-w', '65535', '-s', '|', '-Q', $Query)
    if ($OutputFile) { $sqlCmdArgs += @('-o', $OutputFile) }
    $output = & $SqlCmdPath @sqlCmdArgs 2>&1
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed (exit $LASTEXITCODE): $($output -join [Environment]::NewLine)" }
    return $output
}
function ConvertTo-SqlLiteral([string]$Value) { return "'" + $Value.Replace("'", "''") + "'" }
function ConvertTo-SqlIdentifier([string]$Value) { return "[" + $Value.Replace("]", "]]") + "]" }

if (-not (Get-Command $SqlCmdPath -ErrorAction SilentlyContinue)) { throw "sqlcmd was not found." }
$BackupFile = (Resolve-Path -LiteralPath $BackupFile -ErrorAction Stop).Path
if (-not (Test-Path -LiteralPath $BackupFile -PathType Leaf)) { throw "Backup file not found." }
$DataDirectory = [IO.Path]::GetFullPath($DataDirectory)
$LogDirectory = [IO.Path]::GetFullPath($LogDirectory)
if (-not (Test-Path -LiteralPath $DataDirectory -PathType Container)) { throw "DataDirectory must already exist." }
if (-not (Test-Path -LiteralPath $LogDirectory -PathType Container)) { throw "LogDirectory must already exist." }

$hash = (Get-FileHash -LiteralPath $BackupFile -Algorithm SHA256).Hash
$backupLiteral = ConvertTo-SqlLiteral ($BackupFile.Replace('\','/'))
$targetId = ConvertTo-SqlIdentifier $TargetDatabase
$tempList = Join-Path ([IO.Path]::GetTempPath()) ("restore-filelist-" + [guid]::NewGuid().ToString('N') + ".txt")
# Track only state changes made by this script; never alter a database mode on an unrelated failure.
$singleUserSet = $false
try {
    Invoke-SqlCmdChecked -Query "RESTORE VERIFYONLY FROM DISK = $backupLiteral WITH CHECKSUM;" | Out-Null
    $existing = (Invoke-SqlCmdChecked -Query "SET NOCOUNT ON; SELECT name FROM sys.databases WHERE name = $(ConvertTo-SqlLiteral $TargetDatabase);") -join ''
    if ($existing.Trim() -and -not $Force) {
        throw "Target database '$TargetDatabase' already exists. No changes made. Use -Force only after confirming you intend to replace it."
    }
    if ($existing.Trim() -and $Force) {
        Write-Warning "FORCE MODE will replace the existing target database '$TargetDatabase'."
    }

    Invoke-SqlCmdChecked -Query "RESTORE FILELISTONLY FROM DISK = $backupLiteral;" -OutputFile $tempList | Out-Null
    $rows = Get-Content -LiteralPath $tempList | Where-Object { $_ -match '\|' }
    $files = foreach ($row in $rows) {
        $parts = $row.Split('|')
        if ($parts.Count -ge 3) {
            $logical = $parts[0].Trim()
            $type = $parts[2].Trim()
            if ($logical -and $type) { [pscustomobject]@{ LogicalName=$logical; Type=$type } }
        }
    }
    if (-not $files -or -not ($files | Where-Object Type -eq 'D')) {
        throw "Could not safely parse RESTORE FILELISTONLY output; restore aborted."
    }
    $unsupportedTypes = @($files | Where-Object { $_.Type -notin @('D','L') } | Select-Object -ExpandProperty Type -Unique)
    if ($unsupportedTypes.Count -gt 0) {
        throw "Backup contains file types not yet supported by this restore script ($($unsupportedTypes -join ', ')); restore aborted without changing the target database."
    }
    # Assign unique paths for every restored file; backups may contain
    # multiple data files (MDF/NDF) and multiple log files (LDF).
    $dataIndex = 0
    $logIndex = 0
    $safeDatabaseName = $TargetDatabase -replace '[^A-Za-z0-9_.-]', '_'
    $moves = foreach ($file in $files) {
        $safeName = ($file.LogicalName -replace '[^A-Za-z0-9_.-]', '_')
        if ($file.Type -eq 'L') {
            $logIndex++
            $destination = Join-Path $LogDirectory ("{0}-{1}-{2}.ldf" -f $safeDatabaseName, $safeName, $logIndex)
        } else {
            $dataIndex++
            $extension = if ($dataIndex -eq 1) { '.mdf' } else { '.ndf' }
            $destination = Join-Path $DataDirectory ("{0}-{1}-{2}{3}" -f $safeDatabaseName, $safeName, $dataIndex, $extension)
        }
        "MOVE $(ConvertTo-SqlLiteral $file.LogicalName) TO $(ConvertTo-SqlLiteral ($destination.Replace('\','/')))"
    }
    $moveClause = $moves -join ', '
    $options = if ($Force) { 'REPLACE, ' } else { '' }
    # SINGLE_USER is needed only when replacing an existing database.
    # Apply it as a separate command so recovery knows whether this script changed the mode.
    $restoreSql = "RESTORE DATABASE $targetId FROM DISK = $backupLiteral WITH $options$moveClause, CHECKSUM, STATS = 10;"
    if ($PSCmdlet.ShouldProcess("$ServerInstance / $TargetDatabase", "Restore verified backup (SHA256 $hash)")) {
        if ($Force -and $existing.Trim()) {
            Invoke-SqlCmdChecked -Query "ALTER DATABASE $targetId SET SINGLE_USER WITH ROLLBACK IMMEDIATE;" | Out-Null
            $singleUserSet = $true
        }
        Invoke-SqlCmdChecked -Query $restoreSql | ForEach-Object { if ($_){ Write-Host $_ } }
        if ($singleUserSet) {
            Invoke-SqlCmdChecked -Query "ALTER DATABASE $targetId SET MULTI_USER;" | Out-Null
            $singleUserSet = $false
        }
        Write-Host "Restore command completed. Backup SHA256: $hash"
        Write-Warning "Perform application-level integrity and sign-in checks before directing users to this database."
    }
} catch {
    if ($singleUserSet) {
        try {
            Invoke-SqlCmdChecked -Query "IF DB_ID($(ConvertTo-SqlLiteral $TargetDatabase)) IS NOT NULL ALTER DATABASE $targetId SET MULTI_USER;" | Out-Null
            $singleUserSet = $false
        } catch {
            Write-Warning "Could not automatically return the target database to MULTI_USER. A DBA must inspect it before use."
        }
    }
    throw
} finally {
    Remove-Item -LiteralPath $tempList -Force -ErrorAction SilentlyContinue
}
