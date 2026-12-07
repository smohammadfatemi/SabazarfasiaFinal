[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$PublishPath,
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$PhysicalPath,
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$DataProtectionKeysPath,
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$SiteName,
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$AppPoolName,
    [string]$HostName,
    [string]$PublicBaseUrl,
    [string]$CertificateThumbprint,
    [ValidateRange(1, 65535)][int]$HttpsPort = 443,
    [ValidateRange(1, 65535)][int]$HttpPort = 8080,
    [string]$ApplicationName,
    [string]$SqlHost,
    [ValidateSet('Production', 'Staging')][string]$EnvironmentName = 'Production',
    [ValidateSet('ConnectionStrings__Portal', 'ConnectionStrings__Portal_Staging')][string]$ConnectionStringEnvironmentVariableName = 'ConnectionStrings__Portal',
    [switch]$AllowHttpForTesting
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Assert-Administrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Run this installer from an elevated PowerShell session.'
    }
}

function Set-WebConfigEnvironmentVariable {
    param(
        [Parameter(Mandatory = $true)][xml]$Document,
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$Value
    )

    # The ASP.NET Core SDK normally nests system.webServer under <location path=".">.
    # Match the actual IIS node regardless of whether that location wrapper is present.
    $aspNetCore = $Document.SelectSingleNode("//*[local-name()='system.webServer']/*[local-name()='aspNetCore']")
    if ($null -eq $aspNetCore) {
        throw 'The published web.config does not contain a system.webServer/aspNetCore element.'
    }

    $environmentVariables = $aspNetCore.SelectSingleNode("*[local-name()='environmentVariables']")
    if ($null -eq $environmentVariables) {
        $environmentVariables = $Document.CreateElement('environmentVariables', $aspNetCore.NamespaceURI)
        [void]$aspNetCore.AppendChild($environmentVariables)
    }

    $target = $null
    foreach ($item in $environmentVariables.ChildNodes) {
        if ($item.NodeType -eq [System.Xml.XmlNodeType]::Element -and $item.GetAttribute('name') -eq $Name) {
            $target = $item
            break
        }
    }

    if ($null -eq $target) {
        $target = $Document.CreateElement('environmentVariable', $aspNetCore.NamespaceURI)
        [void]$environmentVariables.AppendChild($target)
    }

    $target.SetAttribute('name', $Name)
    $target.SetAttribute('value', $Value)
}

Assert-Administrator

if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
    throw 'This installer must run on Windows Server.'
}

$PublishPath = (Resolve-Path -LiteralPath $PublishPath -ErrorAction Stop).Path
if (-not (Test-Path -LiteralPath (Join-Path $PublishPath 'SabaWorkPortal.dll') -PathType Leaf)) {
    throw 'PublishPath must contain SabaWorkPortal.dll.'
}
if (-not (Test-Path -LiteralPath (Join-Path $PublishPath 'web.config') -PathType Leaf)) {
    throw 'PublishPath must contain web.config.'
}

$PhysicalPath = [IO.Path]::GetFullPath($PhysicalPath)
$DataProtectionKeysPath = [IO.Path]::GetFullPath($DataProtectionKeysPath)
if ($EnvironmentName -eq 'Staging') {
    if (-not $PhysicalPath.Equals('C:\SabaWorkPortal-Staging', [StringComparison]::OrdinalIgnoreCase) -or
        $SiteName -ne 'SabaWorkPortal-Staging' -or $AppPoolName -ne 'SabaWorkPortal-Staging' -or
        $ConnectionStringEnvironmentVariableName -ne 'ConnectionStrings__Portal_Staging' -or
        $AllowHttpForTesting -or $HttpsPort -ne 8081) {
        throw 'Staging installs are restricted to the dedicated path, site, pool, staging connection string, and HTTPS port 8081.'
    }
}
elseif ($ConnectionStringEnvironmentVariableName -ne 'ConnectionStrings__Portal') {
    throw 'Production installs must use ConnectionStrings__Portal.'
}
$siteRootPrefix = $PhysicalPath.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
if ($DataProtectionKeysPath.Equals($PhysicalPath, [StringComparison]::OrdinalIgnoreCase) -or
    $DataProtectionKeysPath.StartsWith($siteRootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'DataProtectionKeysPath must be outside the application directory.'
}

if ([string]::IsNullOrWhiteSpace($ApplicationName)) {
    $ApplicationName = "SabaWorkPortal-$SiteName"
}

if ($AllowHttpForTesting) {
    if (-not [string]::IsNullOrWhiteSpace($CertificateThumbprint)) {
        throw 'Do not combine AllowHttpForTesting with CertificateThumbprint.'
    }
    if ([string]::IsNullOrWhiteSpace($HostName)) {
        $HostName = 'localhost'
    }
}
else {
    if ([string]::IsNullOrWhiteSpace($HostName)) {
        throw 'HostName is required for an HTTPS installation.'
    }
    if ([string]::IsNullOrWhiteSpace($CertificateThumbprint)) {
        throw 'CertificateThumbprint is required. Use AllowHttpForTesting only for isolated tests.'
    }
    $parsedPublicUrl = $null
    if (-not [Uri]::TryCreate($PublicBaseUrl, [UriKind]::Absolute, [ref]$parsedPublicUrl) -or
        $parsedPublicUrl.Scheme -ne 'https' -or
        -not $parsedPublicUrl.Host.Equals($HostName, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'PublicBaseUrl must be an absolute HTTPS URL whose host matches HostName.'
    }

    $thumbprint = ($CertificateThumbprint -replace '\s', '').ToUpperInvariant()
    $certificate = Get-Item -LiteralPath "Cert:\LocalMachine\My\$thumbprint" -ErrorAction Stop
    if (-not $certificate.HasPrivateKey -or $certificate.NotAfter -le (Get-Date)) {
        throw 'The selected LocalMachine\My certificate must be current and include its private key.'
    }
}

# The application connection string must be provisioned outside this script and
# must be available to IIS at machine scope. Never print or persist it here.
$machineConnectionString = [Environment]::GetEnvironmentVariable($ConnectionStringEnvironmentVariableName, 'Process')
if ([string]::IsNullOrWhiteSpace($machineConnectionString)) {
    $machineConnectionString = [Environment]::GetEnvironmentVariable($ConnectionStringEnvironmentVariableName, 'Machine')
}
if ([string]::IsNullOrWhiteSpace($machineConnectionString)) {
    throw "Set $ConnectionStringEnvironmentVariableName in a protected process or Machine secret store before installation. The value is never displayed by this script."
}
if ($EnvironmentName -eq 'Staging') {
    try {
        $stagingConnectionBuilder = [System.Data.Common.DbConnectionStringBuilder]::new()
        $stagingConnectionBuilder.ConnectionString = $machineConnectionString
    }
    catch {
        throw 'The staging database connection string is malformed; no IIS or database changes were made.'
    }
    $stagingCatalog = $null
    foreach ($catalogKey in @('Initial Catalog', 'Database')) {
        if ($stagingConnectionBuilder.ContainsKey($catalogKey)) { $stagingCatalog = [string]$stagingConnectionBuilder[$catalogKey]; break }
    }
    if ($stagingCatalog -ne 'SabaWorkPortal_Staging') {
        throw 'The staging connection string must target SabaWorkPortal_Staging; no IIS or database changes were made.'
    }
}
elseif ($EnvironmentName -eq 'Production') {
    $machineConnectionString = $null
}

Import-Module WebAdministration -ErrorAction Stop

if ($WhatIfPreference) {
    Write-Host '[WHATIF] Would copy the published application without deleting existing files.'
    Write-Host "[WHATIF] Would create/secure IIS App Pool '$AppPoolName' and site '$SiteName'."
    Write-Host "[WHATIF] Would grant '$PhysicalPath' read access and '$DataProtectionKeysPath' modify access to IIS AppPool\$AppPoolName."
    Write-Host "[WHATIF] Would configure persistent Data Protection settings in the site's web.config."
    if ($AllowHttpForTesting) {
        Write-Host "[WHATIF] Would configure an HTTP-only test binding on port $HttpPort."
    }
    else {
        Write-Host "[WHATIF] Would configure HTTPS binding for $HostName on port $HttpsPort using the selected certificate."
    }
    Write-Host '[WHATIF] No files, IIS settings, certificates, or permissions were changed.'
    return
}

if ($PSCmdlet.ShouldProcess($PhysicalPath, 'Create deployment directory and copy published application files')) {
    New-Item -ItemType Directory -Path $PhysicalPath -Force | Out-Null
    Copy-Item -Path (Join-Path $PublishPath '*') -Destination $PhysicalPath -Recurse -Force
}

if ($PSCmdlet.ShouldProcess($DataProtectionKeysPath, 'Create persistent Data Protection key directory')) {
    New-Item -ItemType Directory -Path $DataProtectionKeysPath -Force | Out-Null
}

if (-not (Test-Path -LiteralPath "IIS:\AppPools\$AppPoolName")) {
    if ($PSCmdlet.ShouldProcess($AppPoolName, 'Create dedicated IIS Application Pool')) {
        New-WebAppPool -Name $AppPoolName | Out-Null
    }
}

if (Test-Path -LiteralPath "IIS:\AppPools\$AppPoolName") {
    if ($PSCmdlet.ShouldProcess($AppPoolName, 'Set ApplicationPoolIdentity and No Managed Code')) {
        Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name managedRuntimeVersion -Value ''
        Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name enable32BitAppOnWin64 -Value $false
        Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name processModel.identityType -Value 4
        Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name processModel.loadUserProfile -Value $true
    }
}

$webConfigPath = Join-Path $PhysicalPath 'web.config'
if (-not (Test-Path -LiteralPath $webConfigPath -PathType Leaf)) {
    throw 'The application web.config was not copied successfully.'
}
if ($PSCmdlet.ShouldProcess($webConfigPath, 'Configure Production and persistent Data Protection environment variables')) {
    $webConfig = New-Object System.Xml.XmlDocument
    $webConfig.PreserveWhitespace = $true
    $webConfig.Load($webConfigPath)
    Set-WebConfigEnvironmentVariable -Document $webConfig -Name 'ASPNETCORE_ENVIRONMENT' -Value $EnvironmentName
    Set-WebConfigEnvironmentVariable -Document $webConfig -Name 'DataProtection__KeysPath' -Value $DataProtectionKeysPath
    Set-WebConfigEnvironmentVariable -Document $webConfig -Name 'DataProtection__ApplicationName' -Value $ApplicationName
    if ($EnvironmentName -eq 'Staging') {
        Set-WebConfigEnvironmentVariable -Document $webConfig -Name 'ConnectionStrings__Portal' -Value $machineConnectionString
    }
    if (-not $AllowHttpForTesting) {
        Set-WebConfigEnvironmentVariable -Document $webConfig -Name 'PublicBaseUrl' -Value $PublicBaseUrl.TrimEnd('/')
    }
    $webConfig.Save($webConfigPath)
    $machineConnectionString = $null
}

$poolIdentity = "IIS AppPool\$AppPoolName"
$readGrant = '{0}:(OI)(CI)RX' -f $poolIdentity
$modifyGrant = '{0}:(OI)(CI)M' -f $poolIdentity

if ($PSCmdlet.ShouldProcess($PhysicalPath, 'Grant Application Pool read/execute access to application files')) {
    & icacls.exe $PhysicalPath /grant $readGrant /T /C | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'icacls failed while granting application read permissions.' }
}
if ($PSCmdlet.ShouldProcess($DataProtectionKeysPath, 'Restrict Data Protection key directory ACLs to SYSTEM, Administrators, and this Application Pool')) {
    & icacls.exe $DataProtectionKeysPath /inheritance:r /C | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'icacls failed while removing inherited Data Protection directory permissions.' }

    $systemGrant = 'NT AUTHORITY\SYSTEM:(OI)(CI)F'
    $administratorsGrant = 'BUILTIN\Administrators:(OI)(CI)F'
    & icacls.exe $DataProtectionKeysPath /grant:r $systemGrant $administratorsGrant $modifyGrant /T /C | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'icacls failed while applying restricted Data Protection key permissions.' }
}
if ($EnvironmentName -eq 'Staging' -and $PSCmdlet.ShouldProcess($webConfigPath, 'Restrict the staging connection string to SYSTEM, Administrators, and the staging Application Pool')) {
    $poolReadGrant = '{0}:R' -f $poolIdentity
    & icacls.exe $webConfigPath /inheritance:r /grant:r '*S-1-5-18:F' '*S-1-5-32-544:F' $poolReadGrant /C | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'icacls failed while protecting the staging web.config connection string.' }
}

$existingSite = Test-Path -LiteralPath "IIS:\Sites\$SiteName"
if ($existingSite) {
    $site = Get-Website -Name $SiteName
    $currentPhysicalPath = [IO.Path]::GetFullPath([Environment]::ExpandEnvironmentVariables($site.PhysicalPath))
    if (-not $currentPhysicalPath.Equals($PhysicalPath, [StringComparison]::OrdinalIgnoreCase)) {
        throw "IIS site '$SiteName' already exists with a different physical path. No site binding was changed."
    }
    if ($site.ApplicationPool -ne $AppPoolName) {
        throw "IIS site '$SiteName' already uses a different Application Pool. No site binding was changed."
    }
}
else {
    if ($PSCmdlet.ShouldProcess($SiteName, 'Create IIS website')) {
        if ($AllowHttpForTesting) {
            New-Website -Name $SiteName -PhysicalPath $PhysicalPath -ApplicationPool $AppPoolName -Port $HttpPort -HostHeader $HostName | Out-Null
        }
        else {
            New-Website -Name $SiteName -PhysicalPath $PhysicalPath -ApplicationPool $AppPoolName -Port $HttpsPort -HostHeader $HostName -Ssl | Out-Null
        }
    }
}

if (-not $AllowHttpForTesting) {
    $binding = Get-WebBinding -Name $SiteName -Protocol https -Port $HttpsPort -HostHeader $HostName
    if ($null -eq $binding) {
        if ($PSCmdlet.ShouldProcess("$SiteName / $HostName", "Create HTTPS SNI binding on port $HttpsPort")) {
            New-WebBinding -Name $SiteName -Protocol https -Port $HttpsPort -HostHeader $HostName -SslFlags 1
            $binding = Get-WebBinding -Name $SiteName -Protocol https -Port $HttpsPort -HostHeader $HostName
        }
    }
    if ($null -ne $binding) {
        $bindingInformation = '*:{0}:{1}' -f $HttpsPort, $HostName
        if ($PSCmdlet.ShouldProcess("$SiteName / $HostName", 'Enable IIS Server Name Indication (SNI)')) {
            Set-WebBinding -Name $SiteName -BindingInformation $bindingInformation -PropertyName sslFlags -Value 1
        }
        $binding = Get-WebBinding -Name $SiteName -Protocol https -Port $HttpsPort -HostHeader $HostName
        if ($PSCmdlet.ShouldProcess("$SiteName / $HostName", 'Attach the selected TLS certificate')) {
            $binding.AddSslCertificate($thumbprint, 'My')
        }
    }
}

if ($PSCmdlet.ShouldProcess($AppPoolName, 'Start/recycle IIS Application Pool')) {
    if ((Get-WebAppPoolState -Name $AppPoolName).Value -eq 'Started') {
        Restart-WebAppPool -Name $AppPoolName
    }
    else {
        Start-WebAppPool -Name $AppPoolName
    }
}
if ($PSCmdlet.ShouldProcess($SiteName, 'Start IIS website')) {
    if ((Get-WebsiteState -Name $SiteName).Value -ne 'Started') {
        Start-Website -Name $SiteName
    }
}

$preflightPath = Join-Path $PSScriptRoot 'Test-PortalIisPrerequisites.ps1'
if (Test-Path -LiteralPath $preflightPath -PathType Leaf) {
    $preflightArguments = @{
        AppPath = $PhysicalPath
        AppPoolName = $AppPoolName
        DataProtectionKeysPath = $DataProtectionKeysPath
    }
    if (-not $AllowHttpForTesting) { $preflightArguments.PublicBaseUrl = $PublicBaseUrl }
    if (-not [string]::IsNullOrWhiteSpace($SqlHost)) { $preflightArguments.SqlHost = $SqlHost }
    $powershellExe = (Get-Command powershell.exe -ErrorAction Stop).Source
    & $powershellExe -NoProfile -ExecutionPolicy Bypass -File $preflightPath @preflightArguments
    if ($LASTEXITCODE -ne 0) {
        throw 'IIS preflight reported one or more failures. Review the checks above before accepting this installation.'
    }
}
else {
    Write-Warning 'Test-PortalIisPrerequisites.ps1 was not found beside this installer; run the preflight script from the deployment package manually.'
}

Write-Host ''
Write-Host "Installation configuration completed for '$SiteName'." -ForegroundColor Green
Write-Host 'Verify HTTPS, SQL connectivity, initial company setup, and sign-in before accepting the installation.'
