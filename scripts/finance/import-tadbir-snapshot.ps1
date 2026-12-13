param([int]$CompanyId = 1)
$ErrorActionPreference = 'Stop'
$secretPath = 'C:\ProgramData\SabaWorkPortal\tadbir-snapshot.secret'
$pwd = (Get-Content $secretPath -Raw).Trim()
$srcCs = "Server=192.168.10.18;Database=ASABACOLL;User ID=PortalTadbirSnapshot;Password=$pwd;Encrypt=True;TrustServerCertificate=True;Connect Timeout=20;Application Name=Portal-OneTime-Finance-Snapshot"
$dstCs = "Server=localhost;Database=SabaWorkPortal;Integrated Security=SSPI;Encrypt=True;TrustServerCertificate=True;Connect Timeout=20;Application Name=Portal-Finance-Snapshot-Import"
$tables = @('__FiscalPeriod__','__Account__','__DetailAcc__','__AccVsDetail__','__AccVsCC__','__AccSpAcc__','__CostCenter__','__Project__','__Currency__','__SpecialAccount__','__Transaction__','__Article__','__PayRcv__','__PayRcvArticle__','__PayRcvMAccounts__','__Check__','__CheckExtraInfo__','__CheckLog__','__CheckBook__','__CashTrans__','__BankReport__','__PayImprest__','__PayImprestArticle__','__PayImprestLog__','__PayImprestRemaining__','__PayImprestSanadArticle__','__PayImprestRelPay__','__AssetDprSanad__','__AssetDTable__','__AssetFinancialArtcl__','__AssetGroup__','__AssetItem__','__AssetItemPart__','__AssetLocation__','__AssetOps__','__AssetPersonnel__','__AssetSubGroup__','__AssetTax__','__AssetPurchaseTax__','__Tadil__','__TadilArticle__','__TaxUnit__','__TaxEmployerMainType__','__TaxEmployerSecondaryType__','__SPFactor__','__SPArticle__','__SPCost__','__SPCostAccs__','__SPTasvie__','__SPCHK__','__SPBalance__','__SPIReport__','__SPTax__','__SPTaxExtraInfo__','__SPFactorOp__','__SPFactorShipment__','__Contract__','__ContractArticle__','__Installment__','__InstallmentArticle__')
$src = New-Object System.Data.SqlClient.SqlConnection($srcCs)
$dst = New-Object System.Data.SqlClient.SqlConnection($dstCs)
$batch = 0; $total = 0; $tableTotal = 0; $counts = [ordered]@{}; $hashes = New-Object System.Text.StringBuilder
function HashText([string]$text) {
  $sha = [System.Security.Cryptography.SHA256]::Create()
  try { return ([BitConverter]::ToString($sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($text)))).Replace('-','').ToLowerInvariant() } finally { $sha.Dispose() }
}
function NewRowsTable {
  $t = New-Object System.Data.DataTable
  [void]$t.Columns.Add('CompanyId',[int]); [void]$t.Columns.Add('BatchId',[int])
  [void]$t.Columns.Add('SourceTable',[string]); [void]$t.Columns.Add('SourceKey',[string])
  [void]$t.Columns.Add('ParentSourceKey',[string]); [void]$t.Columns.Add('SourceFiscalPeriodId',[int])
  [void]$t.Columns.Add('PayloadJson',[string]); [void]$t.Columns.Add('RowSha256',[string])
  return ,$t
}
try {
  $src.Open(); $dst.Open()
  $exists = $dst.CreateCommand(); $exists.CommandText = "SELECT COUNT(*) FROM dbo.FinanceTadbirImportBatches WHERE CompanyId=@c AND Status='Completed'"
  [void]$exists.Parameters.Add('@c',[System.Data.SqlDbType]::Int); $exists.Parameters['@c'].Value=$CompanyId
  if ([int]$exists.ExecuteScalar() -gt 0) { throw 'Completed snapshot already exists for this company; refusing duplicate import.' }
  $bc = $dst.CreateCommand()
  $bc.CommandText = "INSERT dbo.FinanceTadbirImportBatches(CompanyId,SourceSystem,SourceDatabase,SourceServer,SourceSnapshotAtUtc,ImportedAtUtc,ImportedByUserId,ImportedRowCount,ImportedTableCount,Sha256,ControlSummaryJson,Status,IsReadOnlyArchive) OUTPUT INSERTED.Id VALUES(@c,N'Tadbir',N'ASABACOLL',N'192.168.10.18',SYSUTCDATETIME(),SYSUTCDATETIME(),N'system:tadbir-snapshot',0,0,NULL,NULL,N'InProgress',1)"
  [void]$bc.Parameters.Add('@c',[System.Data.SqlDbType]::Int); $bc.Parameters['@c'].Value=$CompanyId; $batch=[int]$bc.ExecuteScalar()
  Write-Output "IMPORT_BATCH_ID=$batch"
  $tc=$src.CreateCommand(); $tc.CommandText="SELECT name FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo')"
  $tr=$tc.ExecuteReader(); $available=@{}; while($tr.Read()){$available[[string]$tr['name']]=$true}; $tr.Close()
  foreach($table in $tables) {
    if(-not $available.ContainsKey($table)){continue}
    $cmd=$src.CreateCommand(); $cmd.CommandText="SELECT * FROM dbo.[$table]"; $cmd.CommandTimeout=300
    $reader=$cmd.ExecuteReader(); $cols=@{}; for($i=0;$i -lt $reader.FieldCount;$i++){$cols[$reader.GetName($i)]=$true}
    $dt=NewRowsTable; $n=0; $seq=0
    $bulk=[System.Data.SqlClient.SqlBulkCopy]::new($dst); $bulk.DestinationTableName='dbo.FinanceTadbirImportRows'; $bulk.BatchSize=2000; $bulk.BulkCopyTimeout=300
    foreach($c in $dt.Columns){[void]$bulk.ColumnMappings.Add($c.ColumnName,$c.ColumnName)}
    while($reader.Read()) {
      $seq++; $obj=[ordered]@{}
      for($i=0;$i -lt $reader.FieldCount;$i++){$v=$reader.GetValue($i);if($v -is [DBNull]){$v=$null};$obj[$reader.GetName($i)]=$v}
      $json=ConvertTo-Json -InputObject $obj -Compress -Depth 8
      $idVal=if($cols.ContainsKey('Id') -and $null -ne $obj['Id']){[string]$obj['Id']}else{"ROW-$seq"}
      $period=$null;if($cols.ContainsKey('FPId') -and $null -ne $obj['FPId']){$period=[int]$obj['FPId']}
      if($table -eq '__Transaction__'){$key=$idVal}else{$key='ROW-'+$seq}
      $parent=$null;foreach($p in @('TransId','PayRcvId','SPId','SPFactorId','CheckId','AssetId')){if($cols.ContainsKey($p) -and $null -ne $obj[$p] -and [string]$obj[$p] -ne '0'){$parent=[string]$obj[$p];break}}
      $rh=HashText $json;[void]$hashes.Append($rh)
      $row=$dt.NewRow();$row['CompanyId']=$CompanyId;$row['BatchId']=$batch;$row['SourceTable']=$table;$row['SourceKey']=$key
      $row['ParentSourceKey']=if($null -eq $parent){[DBNull]::Value}else{$parent}
      $row['SourceFiscalPeriodId']=if($null -eq $period){[DBNull]::Value}else{$period}
      $row['PayloadJson']=$json;$row['RowSha256']=$rh;[void]$dt.Rows.Add($row);$n++
      if($dt.Rows.Count -ge 2000){$bulk.WriteToServer($dt);$dt.Clear()}
    }
    if($dt.Rows.Count -gt 0){$bulk.WriteToServer($dt)}
    $reader.Close();$bulk.Close();$counts[$table]=$n;$total+=$n;$tableTotal++
    Write-Output ("TABLE={0};ROWS={1}" -f $table,$n)
  }
  $summary=ConvertTo-Json -InputObject $counts -Compress -Depth 5
  $fingerprint=HashText ($hashes.ToString())
  $finish=$dst.CreateCommand()
  $finish.CommandText="UPDATE dbo.FinanceTadbirImportBatches SET ImportedRowCount=@r,ImportedTableCount=@t,Sha256=@h,ControlSummaryJson=@s,ImportedAtUtc=SYSUTCDATETIME(),Status=N'Completed' WHERE Id=@b AND CompanyId=@c"
  foreach($p in @('@r','@t','@h','@s','@b','@c')){switch($p){'@r'{[void]$finish.Parameters.Add($p,[System.Data.SqlDbType]::Int)}'@t'{[void]$finish.Parameters.Add($p,[System.Data.SqlDbType]::Int)}'@h'{[void]$finish.Parameters.Add($p,[System.Data.SqlDbType]::NVarChar,64)}'@s'{[void]$finish.Parameters.Add($p,[System.Data.SqlDbType]::NVarChar,-1)}default{[void]$finish.Parameters.Add($p,[System.Data.SqlDbType]::Int)}}}
  $finish.Parameters['@r'].Value=$total;$finish.Parameters['@t'].Value=$tableTotal;$finish.Parameters['@h'].Value=$fingerprint;$finish.Parameters['@s'].Value=$summary;$finish.Parameters['@b'].Value=$batch;$finish.Parameters['@c'].Value=$CompanyId
  [void]$finish.ExecuteNonQuery()
  Write-Output "IMPORT_STATUS=Completed";Write-Output "IMPORTED_ROWS=$total";Write-Output "IMPORTED_TABLES=$tableTotal";Write-Output "BATCH_SHA256=$fingerprint";Write-Output "CONTROL_SUMMARY=$summary"
} catch {
  if($batch -gt 0 -and $dst.State -eq 'Open'){try{$f=$dst.CreateCommand();$f.CommandText="UPDATE dbo.FinanceTadbirImportBatches SET Status=N'Failed' WHERE Id=@b";[void]$f.Parameters.Add('@b',[System.Data.SqlDbType]::Int);$f.Parameters['@b'].Value=$batch;[void]$f.ExecuteNonQuery()}catch{}}
  throw
} finally {
  if($src.State -ne 'Closed'){$src.Close()};if($dst.State -ne 'Closed'){$dst.Close()}
  $src.Dispose();$dst.Dispose();$pwd=$null;$srcCs=$null
}
