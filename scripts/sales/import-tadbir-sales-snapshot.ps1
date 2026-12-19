param(
    [int]$CompanyId = 1,
    [int]$FiscalPeriodId = 21,
    [string]$SourceServer = '192.168.10.18,1433',
    [string]$SourceDatabase = 'ASABACOLL',
    [string]$TargetServer = 'localhost\SQLEXPRESS',
    [string]$TargetDatabase = 'SabaWorkPortal'
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# One-time, read-only extraction from Tadbir. This script contains no source-side
# INSERT/UPDATE/DELETE/DDL statements. All writes are restricted to the portal archive.
$sourceConnectionString = "Data Source=$SourceServer;Initial Catalog=$SourceDatabase;Integrated Security=SSPI;Encrypt=True;TrustServerCertificate=True;ApplicationIntent=ReadOnly;Application Name=SabaWorkPortal Tadbir Sales ReadOnly Snapshot;Connect Timeout=15"
$targetConnectionString = "Data Source=$TargetServer;Initial Catalog=$TargetDatabase;Integrated Security=SSPI;Encrypt=True;TrustServerCertificate=True;Application Name=SabaWorkPortal Tadbir Sales Archive Import;Connect Timeout=15"

$tables = @(
    '__FiscalPeriod__','__Currency__','__Customer__','__CustomerTaxInfo__','__CustomerTaxLocation__',
    '__CustomerTemporaryCredit__','__BrokerCustomer__','__Merchandise__','__MerchandiseEx__',
    '__MerchandiseProperty__','__MerchInfoLabel__','__MerchDescInfo__','__MerchSerial12__',
    '__MerchCustDiscount__','__StockRoom__','__StockIO__','__StockMerchandise__',
    '__StockTrans__','__SalesOrder__','__SalesOrderSP__','__SalesOrderTax__',
    '__SalesOrderOtherBrokers__','__SalesOrderExtraInfo__','__SalesDiscount__','__SalesPrice__',
    '__SalesPriceLable__','__SPFactor__','__SPArticle__','__SPBalance__','__SPTasvie__','__SPCHK__',
    '__SPCost__','__SPCostAccs__','__SPTax__','__SPTaxExtraInfo__','__SPArticleTaxExInfo__',
    '__SPArticleCurrency__','__SPFactorOp__','__SPFactorShipment__','__SPRetArticleLink__',
    '__SPFactorSReturnCost__','__PayRcv__','__PayRcvArticle__','__PayRcvMAccounts__','__Shipment__','__ShipmentArticle__','__SPAStRcptOrder__',
    '__StRcptOrder__','__StRcptOrderOps__','__Contract__','__ContractArticle__',
    '__Installment__','__InstallmentArticle__','__SPQRelatedCurrency__','__SPPR__',
    '__SPSerials__','__SPOtherInfoLables__'
)

function Get-RowHash([string]$Value) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        return ([BitConverter]::ToString(
            $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($Value))
        )).Replace('-', '').ToLowerInvariant()
    } finally { $sha.Dispose() }
}
function New-ArchiveTable {
    $table = New-Object System.Data.DataTable
    [void]$table.Columns.Add('CompanyId', [int])
    [void]$table.Columns.Add('BatchId', [int])
    [void]$table.Columns.Add('SourceTable', [string])
    [void]$table.Columns.Add('SourceKey', [string])
    [void]$table.Columns.Add('ParentSourceKey', [string])
    [void]$table.Columns.Add('SourceFiscalPeriodId', [int])
    [void]$table.Columns.Add('PayloadJson', [string])
    [void]$table.Columns.Add('RowSha256', [string])
    return ,$table
}

$source = New-Object System.Data.SqlClient.SqlConnection($sourceConnectionString)
$target = New-Object System.Data.SqlClient.SqlConnection($targetConnectionString)
$batchId = 0
$totalRows = 0
$tableCount = 0
$counts = [ordered]@{}
$hashes = New-Object System.Text.StringBuilder

try {
    $source.Open()
    $target.Open()

    $verify = $source.CreateCommand()
    $verify.CommandText = @"
SELECT DB_NAME(), @@SERVERNAME,
       HAS_PERMS_BY_NAME('dbo.__SPFactor__','OBJECT','SELECT'),
       HAS_PERMS_BY_NAME('dbo.__SPFactor__','OBJECT','INSERT'),
       HAS_PERMS_BY_NAME('dbo.__SPFactor__','OBJECT','UPDATE'),
       HAS_PERMS_BY_NAME('dbo.__SPFactor__','OBJECT','DELETE');
"@
    $verifyReader = $verify.ExecuteReader()
    if (-not $verifyReader.Read() -or
        $verifyReader.GetString(0) -ne 'ASABACOLL' -or
        $verifyReader.GetInt32(2) -ne 1) {
        throw 'Tadbir source database/server/read permission could not be verified.'
    }
    $sourceServerName = $verifyReader.GetString(1)
    $verifyReader.Close()

    $existing = $target.CreateCommand()
    $existing.CommandText = "SELECT COUNT(*) FROM dbo.FinanceTadbirImportBatches WHERE CompanyId=@c AND SourceSystem=N'Tadbir-Sales-Snapshot' AND Status=N'Completed'"
    [void]$existing.Parameters.Add('@c', [System.Data.SqlDbType]::Int)
    $existing.Parameters['@c'].Value = $CompanyId
    if ([int]$existing.ExecuteScalar() -gt 0) {
        throw 'A completed Tadbir sales snapshot already exists for this company; refusing duplicate import.'
    }

    $batch = $target.CreateCommand()
    $batch.CommandText = @"
INSERT dbo.FinanceTadbirImportBatches
(CompanyId,SourceSystem,SourceDatabase,SourceServer,SourceSnapshotAtUtc,ImportedAtUtc,
 ImportedByUserId,ImportedRowCount,ImportedTableCount,Sha256,ControlSummaryJson,Status,IsReadOnlyArchive)
OUTPUT INSERTED.Id
VALUES(@company,N'Tadbir-Sales-Snapshot',@database,@server,SYSUTCDATETIME(),SYSUTCDATETIME(),
 N'system:tadbir-sales-snapshot',0,0,NULL,NULL,N'InProgress',1);
"@
    [void]$batch.Parameters.Add('@company', [System.Data.SqlDbType]::Int)
    [void]$batch.Parameters.Add('@database', [System.Data.SqlDbType]::NVarChar, 128)
    [void]$batch.Parameters.Add('@server', [System.Data.SqlDbType]::NVarChar, 128)
    $batch.Parameters['@company'].Value = $CompanyId
    $batch.Parameters['@database'].Value = $SourceDatabase
    $batch.Parameters['@server'].Value = $SourceServerName
    $batchId = [int]$batch.ExecuteScalar()
    Write-Output "SALES_IMPORT_BATCH_ID=$batchId"
    Write-Output "SOURCE=$sourceServerName/$SourceDatabase"

    $availableCommand = $source.CreateCommand()
    $availableCommand.CommandText = "SELECT name FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo')"
    $availableReader = $availableCommand.ExecuteReader()
    $available = @{}
    while ($availableReader.Read()) { $available[[string]$availableReader['name']] = $true }
    $availableReader.Close()

    foreach ($tableName in $tables) {
        if (-not $available.ContainsKey($tableName)) { continue }

        $select = $source.CreateCommand()
        if ($tableName -in @('__Customer__','__Merchandise__','__MerchandiseEx__','__StockMerchandise__')) {
            $select.CommandText = "SELECT * FROM dbo.[$tableName] WHERE FPId=@fp"
            [void]$select.Parameters.Add('@fp', [System.Data.SqlDbType]::Int)
            $select.Parameters['@fp'].Value = $FiscalPeriodId
        } else {
            $select.CommandText = "SELECT * FROM dbo.[$tableName]"
        }
        $select.CommandTimeout = 300
        $reader = $select.ExecuteReader()
        $columns = @{}
        for ($i = 0; $i -lt $reader.FieldCount; $i++) { $columns[$reader.GetName($i)] = $true }

        $rows = New-ArchiveTable
        $bulk = [System.Data.SqlClient.SqlBulkCopy]::new($target)
        $bulk.DestinationTableName = 'dbo.FinanceTadbirImportRows'
        $bulk.BatchSize = 2000
        $bulk.BulkCopyTimeout = 300
        foreach ($column in $rows.Columns) {
            [void]$bulk.ColumnMappings.Add($column.ColumnName, $column.ColumnName)
        }

        $sequence = 0
        while ($reader.Read()) {
            $sequence++
            $record = [ordered]@{}
            for ($i = 0; $i -lt $reader.FieldCount; $i++) {
                $value = $reader.GetValue($i)
                if ($value -is [DBNull]) { $value = $null }
                $record[$reader.GetName($i)] = $value
            }
            $json = ConvertTo-Json -InputObject $record -Compress -Depth 8
            $period = $null
            if ($columns.ContainsKey('FPId') -and $null -ne $record['FPId']) {
                $period = [int]$record['FPId']
            }
            $parent = $null
            foreach ($parentColumn in @('SPId','ShipmentId','CustomerId','MerchandiseId','MerchId','SalesOrderId','PayRcvId','PayId','ContractId','ContId','InstallmentId','InstId','ROId')) {
                if ($columns.ContainsKey($parentColumn) -and $null -ne $record[$parentColumn] -and [string]$record[$parentColumn] -ne '0') {
                    $parent = [string]$record[$parentColumn]
                    break
                }
            }
            $sourceKey = "ROW-$sequence"
            if ($columns.ContainsKey('Id') -and $null -ne $record['Id']) {
                $sourceKey = [string]$record['Id']
                if ($null -ne $parent) { $sourceKey = "$parent-ID-$sourceKey" }
                if ($null -ne $period) { $sourceKey = "$sourceKey-FP-$period" }
            }

            $rowHash = Get-RowHash $json
            [void]$hashes.Append($rowHash)
            $row = $rows.NewRow()
            $row['CompanyId'] = $CompanyId
            $row['BatchId'] = $batchId
            $row['SourceTable'] = $tableName
            $row['SourceKey'] = $sourceKey
            $row['ParentSourceKey'] = if ($null -eq $parent) { [DBNull]::Value } else { $parent }
            $row['SourceFiscalPeriodId'] = if ($null -eq $period) { [DBNull]::Value } else { $period }
            $row['PayloadJson'] = $json
            $row['RowSha256'] = $rowHash
            [void]$rows.Rows.Add($row)

            if ($rows.Rows.Count -ge 2000) {
                $bulk.WriteToServer($rows)
                $rows.Clear()
            }
        }
        if ($rows.Rows.Count -gt 0) { $bulk.WriteToServer($rows) }

        $reader.Close()
        $bulk.Close()
        $counts[$tableName] = $sequence
        $totalRows += $sequence
        $tableCount++
        Write-Output ("TABLE={0};ROWS={1}" -f $tableName, $sequence)
    }

    $summary = ConvertTo-Json -InputObject $counts -Compress -Depth 5
    $fingerprint = Get-RowHash $hashes.ToString()
    $finish = $target.CreateCommand()
    $finish.CommandText = @"
UPDATE dbo.FinanceTadbirImportBatches
SET ImportedRowCount=@rows,ImportedTableCount=@tables,Sha256=@hash,
    ControlSummaryJson=@summary,ImportedAtUtc=SYSUTCDATETIME(),Status=N'Completed'
WHERE Id=@batch AND CompanyId=@company AND Status=N'InProgress';
"@
    foreach ($parameter in @(
        @{Name='@rows'; Type=[System.Data.SqlDbType]::Int},
        @{Name='@tables'; Type=[System.Data.SqlDbType]::Int},
        @{Name='@hash'; Type=[System.Data.SqlDbType]::NVarChar; Size=64},
        @{Name='@summary'; Type=[System.Data.SqlDbType]::NVarChar; Size=-1},
        @{Name='@batch'; Type=[System.Data.SqlDbType]::Int},
        @{Name='@company'; Type=[System.Data.SqlDbType]::Int}
    )) {
        if ($parameter.ContainsKey('Size')) {
            [void]$finish.Parameters.Add($parameter.Name, $parameter.Type, $parameter.Size)
        } else {
            [void]$finish.Parameters.Add($parameter.Name, $parameter.Type)
        }
    }
    $finish.Parameters['@rows'].Value = $totalRows
    $finish.Parameters['@tables'].Value = $tableCount
    $finish.Parameters['@hash'].Value = $fingerprint
    $finish.Parameters['@summary'].Value = $summary
    $finish.Parameters['@batch'].Value = $batchId
    $finish.Parameters['@company'].Value = $CompanyId
    if ($finish.ExecuteNonQuery() -ne 1) { throw 'Could not finalize sales snapshot batch.' }

    Write-Output 'SALES_IMPORT_STATUS=Completed'
    Write-Output "IMPORTED_ROWS=$totalRows"
    Write-Output "IMPORTED_TABLES=$tableCount"
    Write-Output "BATCH_SHA256=$fingerprint"
    Write-Output "CONTROL_SUMMARY=$summary"
}
catch {
    if ($batchId -gt 0 -and $target.State -eq 'Open') {
        try {
            $fail = $target.CreateCommand()
            $fail.CommandText = "UPDATE dbo.FinanceTadbirImportBatches SET Status=N'Failed',ControlSummaryJson=@error WHERE Id=@batch AND CompanyId=@company AND Status=N'InProgress'"
            [void]$fail.Parameters.Add('@batch', [System.Data.SqlDbType]::Int)
            [void]$fail.Parameters.Add('@company', [System.Data.SqlDbType]::Int)
            [void]$fail.Parameters.Add('@error', [System.Data.SqlDbType]::NVarChar, -1)
            $fail.Parameters['@batch'].Value = $batchId
            $fail.Parameters['@company'].Value = $CompanyId
            $fail.Parameters['@error'].Value = $_.Exception.Message
            [void]$fail.ExecuteNonQuery()
        } catch {}
    }
    throw
}
finally {
    if ($source.State -ne 'Closed') { $source.Close() }
    if ($target.State -ne 'Closed') { $target.Close() }
    $source.Dispose()
    $target.Dispose()
}
