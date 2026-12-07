[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$MigrationBundlePath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$targetDatabase = 'SabaWorkPortal_Staging'

function Get-ConnectionStringValue {
    param([Parameter(Mandatory = $true)][System.Data.Common.DbConnectionStringBuilder]$Builder,
          [Parameter(Mandatory = $true)][string[]]$Names)
    foreach ($name in $Names) {
        if ($Builder.ContainsKey($name)) { return [string]$Builder[$name] }
    }
    return $null
}

$MigrationBundlePath = (Resolve-Path -LiteralPath $MigrationBundlePath -ErrorAction Stop).Path
$runtimeString = [Environment]::GetEnvironmentVariable('ConnectionStrings__Portal_Staging', 'Process')
if ([string]::IsNullOrWhiteSpace($runtimeString)) {
    $runtimeString = [Environment]::GetEnvironmentVariable('ConnectionStrings__Portal_Staging', 'Machine')
}
$migrationString = [Environment]::GetEnvironmentVariable('ConnectionStrings__Portal_StagingMigration', 'Process')
if ([string]::IsNullOrWhiteSpace($migrationString)) {
    $migrationString = [Environment]::GetEnvironmentVariable('ConnectionStrings__Portal_StagingMigration', 'Machine')
}
if ([string]::IsNullOrWhiteSpace($runtimeString) -or [string]::IsNullOrWhiteSpace($migrationString)) {
    throw 'Both protected staging runtime and migration connection strings are required.'
}
try {
    $runtimeBuilder = [System.Data.Common.DbConnectionStringBuilder]::new()
    $runtimeBuilder.ConnectionString = $runtimeString
    $migrationBuilder = [System.Data.Common.DbConnectionStringBuilder]::new()
    $migrationBuilder.ConnectionString = $migrationString
}
catch {
    throw 'A staging database connection string is malformed; no database changes were made.'
}
foreach ($builder in @($runtimeBuilder, $migrationBuilder)) {
    $catalog = Get-ConnectionStringValue -Builder $builder -Names @('Initial Catalog', 'Database')
    if ($catalog -ne $targetDatabase) {
        throw 'Both staging connection strings must target SabaWorkPortal_Staging; no database changes were made.'
    }
}
$runtimeServer = Get-ConnectionStringValue -Builder $runtimeBuilder -Names @('Data Source', 'Server', 'Address', 'Addr', 'Network Address')
$migrationServer = Get-ConnectionStringValue -Builder $migrationBuilder -Names @('Data Source', 'Server', 'Address', 'Addr', 'Network Address')
if ([string]::IsNullOrWhiteSpace($runtimeServer) -or -not $runtimeServer.Equals($migrationServer, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The runtime and migration connection strings must target the same SQL Server; no database changes were made.'
}
$stagingServer = [Environment]::GetEnvironmentVariable('STAGING_SQL_SERVER', 'Process')
$productionServer = [Environment]::GetEnvironmentVariable('PRODUCTION_SQL_SERVER', 'Process')
if ([string]::IsNullOrWhiteSpace($stagingServer) -or [string]::IsNullOrWhiteSpace($productionServer)) {
    throw 'STAGING_SQL_SERVER and PRODUCTION_SQL_SERVER must be configured before database creation.'
}
if (-not $migrationServer.Equals($stagingServer, [StringComparison]::OrdinalIgnoreCase) -or
    $stagingServer.Equals($productionServer, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The migration connection must match the distinct staging SQL Server; no database changes were made.'
}

$masterBuilder = [System.Data.Common.DbConnectionStringBuilder]::new()
$masterBuilder.ConnectionString = $migrationString
[void]$masterBuilder.Remove('Initial Catalog')
[void]$masterBuilder.Remove('Database')
$masterBuilder['Initial Catalog'] = 'master'
$masterConnection = [System.Data.SqlClient.SqlConnection]::new($masterBuilder.ConnectionString)
if (-not $PSCmdlet.ShouldProcess("$migrationServer / $targetDatabase", 'Create a new empty staging database and apply the checked-in migrations')) {
    return
}
try {
    $masterConnection.Open()
    $check = $masterConnection.CreateCommand()
    $check.CommandText = 'SELECT DB_ID(@databaseName);'
    $parameter = $check.Parameters.Add('@databaseName', [System.Data.SqlDbType]::NVarChar, 128)
    $parameter.Value = $targetDatabase
    $existingId = $check.ExecuteScalar()
    if ($null -ne $existingId -and $existingId -ne [DBNull]::Value) {
        throw 'SabaWorkPortal_Staging already exists. This initializer never replaces or modifies an existing database.'
    }
    $create = $masterConnection.CreateCommand()
    $create.CommandText = 'CREATE DATABASE [SabaWorkPortal_Staging];'
    [void]$create.ExecuteNonQuery()
}
finally {
    if ($masterConnection.State -ne [System.Data.ConnectionState]::Closed) { $masterConnection.Close() }
    $masterConnection.Dispose()
}

$previousProcessString = [Environment]::GetEnvironmentVariable('ConnectionStrings__Portal', 'Process')
try {
    [Environment]::SetEnvironmentVariable('ConnectionStrings__Portal', $migrationString, 'Process')
    & $MigrationBundlePath
    $migrationExitCode = $LASTEXITCODE
    if ($migrationExitCode -ne 0) {
        throw "Migration bundle failed with exit code $migrationExitCode. The new staging database was not deleted; inspect it before any retry."
    }
}
finally {
    [Environment]::SetEnvironmentVariable('ConnectionStrings__Portal', $previousProcessString, 'Process')
}
Write-Host 'Staging database created from an empty schema and repository migrations; no operational database was copied.'