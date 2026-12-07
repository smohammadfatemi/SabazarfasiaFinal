[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$PublishPath,
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$HostName,
    [Parameter(Mandatory = $true)][ValidatePattern('^[A-Fa-f0-9 ]{40,64}$')][string]$CertificateThumbprint
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
    throw 'Staging IIS setup must run on the Windows staging server.'
}
$PublishPath = (Resolve-Path -LiteralPath $PublishPath -ErrorAction Stop).Path
if (-not (Test-Path -LiteralPath (Join-Path $PublishPath 'SabaWorkPortal.dll') -PathType Leaf)) {
    throw 'PublishPath must contain SabaWorkPortal.dll.'
}

$connectionString = [Environment]::GetEnvironmentVariable('ConnectionStrings__Portal_Staging', 'Process')
if ([string]::IsNullOrWhiteSpace($connectionString)) {
    $connectionString = [Environment]::GetEnvironmentVariable('ConnectionStrings__Portal_Staging', 'Machine')
}
if ([string]::IsNullOrWhiteSpace($connectionString)) {
    throw 'The protected staging runtime connection string is missing.'
}
try {
    $connectionBuilder = [System.Data.Common.DbConnectionStringBuilder]::new()
    $connectionBuilder.ConnectionString = $connectionString
}
catch {
    throw 'The staging runtime connection string is malformed.'
}
$catalog = $null
foreach ($key in @('Initial Catalog', 'Database')) {
    if ($connectionBuilder.ContainsKey($key)) { $catalog = [string]$connectionBuilder[$key]; break }
}
if ($catalog -ne 'SabaWorkPortal_Staging') {
    throw 'The staging runtime connection string must target SabaWorkPortal_Staging.'
}

Import-Module WebAdministration -ErrorAction Stop
$w3svc = Get-Service -Name W3SVC -ErrorAction Stop
if ($w3svc.Status -ne 'Running') {
    throw 'The IIS World Wide Web Publishing Service is not running.'
}
$stagingHost = [Environment]::GetEnvironmentVariable('STAGING_IIS_HOST', 'Process')
$productionHost = [Environment]::GetEnvironmentVariable('PRODUCTION_IIS_HOST', 'Process')
if ([string]::IsNullOrWhiteSpace($stagingHost) -or [string]::IsNullOrWhiteSpace($productionHost)) {
    throw 'STAGING_IIS_HOST and PRODUCTION_IIS_HOST must be configured.'
}
if (-not $env:COMPUTERNAME.Equals($stagingHost, [StringComparison]::OrdinalIgnoreCase) -or
    $env:COMPUTERNAME.Equals($productionHost, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'This is not the separately identified staging IIS server; no resources were changed.'
}
if ((Test-Path -LiteralPath 'IIS:\Sites\SabaWorkPortal-Staging') -or
    (Test-Path -LiteralPath 'IIS:\AppPools\SabaWorkPortal-Staging') -or
    (Test-Path -LiteralPath 'C:\SabaWorkPortal-Staging') -or
    (Test-Path -LiteralPath 'C:\ProgramData\SabaWorkPortal-Staging\DataProtectionKeys')) {
    throw 'Staging resources already exist. This first-install script refuses to overwrite an existing site, pool, or directory.'
}
$portBindings = @(Get-WebBinding -Protocol https -Port 8081 -ErrorAction SilentlyContinue)
if ($portBindings.Count -gt 0) {
    throw 'HTTPS port 8081 is already bound in IIS; no existing binding will be changed.'
}
$drive = Get-PSDrive -Name C -PSProvider FileSystem -ErrorAction Stop
$publishBytes = [long](Get-ChildItem -LiteralPath $PublishPath -File -Recurse | Measure-Object -Property Length -Sum).Sum
$requiredBytes = [Math]::Max(100MB, [long]($publishBytes * 2))
if ($drive.Free -lt $requiredBytes) {
    throw 'The C: volume does not have enough free space for a safe staging installation.'
}
if ([string]::IsNullOrWhiteSpace($HostName) -or $HostName.Contains('/') -or $HostName.Contains(':')) {
    throw 'HostName must be a DNS name or IP address without a scheme, path, or port.'
}
$thumbprint = ($CertificateThumbprint -replace '\s', '').ToUpperInvariant()
$certificate = Get-Item -LiteralPath "Cert:\LocalMachine\My\$thumbprint" -ErrorAction Stop
if (-not $certificate.HasPrivateKey -or $certificate.NotAfter -le (Get-Date)) {
    throw 'The staging TLS certificate must be current and include its private key.'
}
$publicBaseUrl = 'https://{0}:8081' -f $HostName
$installer = Join-Path $PSScriptRoot 'Install-PortalIIS.ps1'
if (-not (Test-Path -LiteralPath $installer -PathType Leaf)) {
    throw 'Install-PortalIIS.ps1 is missing from this deployment package.'
}

$installParameters = @{
    PublishPath = $PublishPath
    PhysicalPath = 'C:\SabaWorkPortal-Staging'
    DataProtectionKeysPath = 'C:\ProgramData\SabaWorkPortal-Staging\DataProtectionKeys'
    SiteName = 'SabaWorkPortal-Staging'
    AppPoolName = 'SabaWorkPortal-Staging'
    HostName = $HostName
    PublicBaseUrl = $publicBaseUrl
    CertificateThumbprint = $CertificateThumbprint
    HttpsPort = 8081
    SqlHost = if ($connectionBuilder.ContainsKey('Data Source')) { [string]$connectionBuilder['Data Source'] } elseif ($connectionBuilder.ContainsKey('Server')) { [string]$connectionBuilder['Server'] } else { throw 'The staging SQL server is missing from its connection string.' }
    ApplicationName = 'SabaWorkPortal-Staging'
    EnvironmentName = 'Staging'
    ConnectionStringEnvironmentVariableName = 'ConnectionStrings__Portal_Staging'
    Confirm = $false
}
if ($WhatIfPreference) { $installParameters.WhatIf = $true }
if ($PSCmdlet.ShouldProcess($publicBaseUrl, 'Install the isolated first-time Staging IIS site')) {
    & $installer @installParameters
}