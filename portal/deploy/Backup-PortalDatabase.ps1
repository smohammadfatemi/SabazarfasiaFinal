[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$ServerInstance,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_$#@]*$')][string]$Database,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$BackupDirectory,
    [string]$SqlCmdPath = 'sqlcmd.exe'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-SqlCmdChecked {
    param([Parameter(Mandatory)][string]$Query)
    $output = & $SqlCmdPath -S $ServerInstance -E -C -b -r 1 -W -h -1 -Q $Query 2>&1
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed (exit $LASTEXITCODE): $($output -join [Environment]::NewLine)" }
    return $output
}
function ConvertTo-SqlLiteral([string]$Value) { return "'" + $Value.Replace("'", "''") + "'" }
function ConvertTo-SqlIdentifier([string]$Value) { return "[" + $Value.Replace("]", "]]") + "]" }

if (-not (Get-Command $SqlCmdPath -ErrorAction SilentlyContinue)) {
    throw "sqlcmd was not found. Install the Microsoft SQL command-line tools or pass -SqlCmdPath."
}
$BackupDirectory = [IO.Path]::GetFullPath($BackupDirectory)
if (-not (Test-Path -LiteralPath $BackupDirectory -PathType Container)) {
    New-Item -ItemType Directory -Path $BackupDirectory -Force | Out-Null
}
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$backupFile = Join-Path $BackupDirectory "$Database-$stamp.bak"
$backupSqlPath = $backupFile.Replace('\','/')
$dbIdentifier = ConvertTo-SqlIdentifier $Database
$backupLiteral = ConvertTo-SqlLiteral $backupSqlPath

# Confirm the database exists and is online before creating a backup.
$state = (Invoke-SqlCmdChecked -Query "SET NOCOUNT ON; SELECT state_desc FROM sys.databases WHERE name = $(ConvertTo-SqlLiteral $Database);") -join ''
if ($state.Trim() -ne 'ONLINE') { throw "Database '$Database' was not found or is not ONLINE (state: '$state')." }

$engineEditionOutput = Invoke-SqlCmdChecked -Query "SET NOCOUNT ON; SELECT CAST(SERVERPROPERTY('EngineEdition') AS int);"
$engineEdition = [int](($engineEditionOutput -join '').Trim())
$backupOptions = if ($engineEdition -eq 4) { 'COPY_ONLY, CHECKSUM, INIT' } else { 'COPY_ONLY, COMPRESSION, CHECKSUM, INIT' }
Write-Host "SQL Server EngineEdition=$engineEdition; backup options: $backupOptions"
$query = "BACKUP DATABASE $dbIdentifier TO DISK = $backupLiteral WITH $backupOptions, STATS = 10;"
if ($PSCmdlet.ShouldProcess("$ServerInstance / $Database", "Create verified SQL Server backup at $backupFile")) {
    Write-Host "SQL Server must be able to write to: $backupFile"
    Invoke-SqlCmdChecked -Query $query | ForEach-Object { if ($_){ Write-Host $_ } }
    Invoke-SqlCmdChecked -Query "RESTORE VERIFYONLY FROM DISK = $backupLiteral WITH CHECKSUM;" | ForEach-Object { if ($_){ Write-Host $_ } }
    if (-not (Test-Path -LiteralPath $backupFile -PathType Leaf)) {
        throw "SQL Server reported success, but the backup file is not visible to this host. Run this script on the SQL Server or use a shared path accessible to both."
    }
    $hash = (Get-FileHash -LiteralPath $backupFile -Algorithm SHA256).Hash
    $manifest = [ordered]@{
        Database = $Database
        ServerInstance = $ServerInstance
        BackupFile = [IO.Path]::GetFileName($backupFile)
        CreatedUtc = [DateTime]::UtcNow.ToString('o')
        SizeBytes = (Get-Item -LiteralPath $backupFile).Length
        Sha256 = $hash
        VerifyOnly = 'Passed'
    }
    $manifestPath = "$backupFile.json"
    $manifest | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath $manifestPath -Encoding UTF8
    Write-Host "Backup verified. SHA256: $hash"
    Write-Host "Manifest: $manifestPath"
}
