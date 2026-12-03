[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$AppPath,
    [string]$AppPoolName,
    [string]$SqlHost,
    [ValidateRange(1, 65535)]
    [int]$SqlPort = 1433,
    [string]$PublicBaseUrl,
    [string]$DataProtectionKeysPath
)

$ErrorActionPreference = 'Stop'
$script:Failures = 0
$script:Warnings = 0

function Write-Check {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][ValidateSet('PASS', 'WARN', 'FAIL')][string]$Status,
        [Parameter(Mandatory = $true)][string]$Detail
    )
    switch ($Status) {
        'PASS' { Write-Host "[PASS] $Name - $Detail" -ForegroundColor Green }
        'WARN' { $script:Warnings++; Write-Host "[WARN] $Name - $Detail" -ForegroundColor Yellow }
        'FAIL' { $script:Failures++; Write-Host "[FAIL] $Name - $Detail" -ForegroundColor Red }
    }
}

Write-Host 'Work Portal - IIS deployment preflight' -ForegroundColor Cyan
Write-Host 'Read-only checks only; this script does not change IIS, SQL Server, or file permissions.'
Write-Host ''

if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
    Write-Check 'Windows Server' 'FAIL' 'Run this script on the target Windows Server.'
}
else {
    Write-Check 'Windows Server' 'PASS' 'Windows environment detected.'
}

try {
    $resolvedAppPath = (Resolve-Path -LiteralPath $AppPath -ErrorAction Stop).Path
    if (Test-Path -LiteralPath (Join-Path $resolvedAppPath 'SabaWorkPortal.dll') -PathType Leaf) {
        Write-Check 'Published application' 'PASS' 'SabaWorkPortal.dll exists.'
    }
    else {
        Write-Check 'Published application' 'FAIL' 'SabaWorkPortal.dll was not found in the supplied publish folder.'
    }
    $webConfigPath = Join-Path $resolvedAppPath 'web.config'
    if (Test-Path -LiteralPath $webConfigPath -PathType Leaf) {
        try {
            [xml]$webConfig = Get-Content -LiteralPath $webConfigPath -Raw
            $aspNetCoreNode = $webConfig.SelectSingleNode("//*[local-name()='system.webServer']/*[local-name()='aspNetCore']")
            if ($null -ne $aspNetCoreNode) {
                Write-Check 'IIS web.config' 'PASS' 'ASP.NET Core handler element exists, including inside a location wrapper.'
            }
            else {
                Write-Check 'IIS web.config' 'FAIL' 'The system.webServer/aspNetCore element was not found.'
            }
        }
        catch {
            Write-Check 'IIS web.config' 'FAIL' 'web.config could not be parsed as XML.'
        }
    }
    else {
        Write-Check 'IIS web.config' 'FAIL' 'web.config is missing from the publish output.'
    }
}
catch {
    Write-Check 'Application folder' 'FAIL' 'The supplied application folder does not exist or cannot be read.'
}

try {
    $runtimeOutput = (& dotnet --list-runtimes 2>$null | Out-String)
    if ($LASTEXITCODE -eq 0 -and $runtimeOutput -match 'Microsoft\.AspNetCore\.App 10\.') {
        Write-Check '.NET 10 runtime' 'PASS' '.NET 10 ASP.NET Core shared runtime is installed.'
    }
    else {
        Write-Check '.NET 10 runtime' 'FAIL' 'Install the .NET 10 Hosting Bundle (x64), then restart IIS.'
    }
}
catch {
    Write-Check '.NET 10 runtime' 'FAIL' 'The dotnet host was not found. Install the .NET 10 Hosting Bundle (x64).'
}

$webAdministrationAvailable = $false
try {
    Import-Module WebAdministration -ErrorAction Stop
    $webAdministrationAvailable = $true
    if ($null -ne (Get-WebGlobalModule -Name 'AspNetCoreModuleV2' -ErrorAction SilentlyContinue)) {
        Write-Check 'IIS ASP.NET Core Module' 'PASS' 'AspNetCoreModuleV2 is registered.'
    }
    else {
        Write-Check 'IIS ASP.NET Core Module' 'FAIL' 'AspNetCoreModuleV2 is missing. Repair/reinstall the .NET 10 Hosting Bundle.'
    }
}
catch {
    Write-Check 'IIS management tools' 'FAIL' 'WebAdministration is unavailable. Install IIS management scripting tools and run elevated.'
}

if (-not [string]::IsNullOrWhiteSpace($AppPoolName) -and $webAdministrationAvailable) {
    $poolPath = "IIS:\AppPools\$AppPoolName"
    if (Test-Path $poolPath) {
        $pool = Get-ItemProperty $poolPath
        $identityType = [string]$pool.processModel.identityType
        if ($identityType -eq '0' -or $identityType -eq 'LocalSystem') {
            Write-Check 'Application Pool identity' 'FAIL' 'LocalSystem is not acceptable. Use ApplicationPoolIdentity or a dedicated low-privilege service account.'
        }
        else {
            Write-Check 'Application Pool identity' 'PASS' 'The pool is not configured as LocalSystem; verify its NTFS permissions are least-privilege.'
        }
        if ([string]::IsNullOrEmpty($pool.managedRuntimeVersion)) {
            Write-Check 'Application Pool CLR' 'PASS' 'No Managed Code is selected.'
        }
        else {
            Write-Check 'Application Pool CLR' 'WARN' 'Select No Managed Code for the ASP.NET Core application pool.'
        }
    }
    else {
        Write-Check 'Application Pool' 'FAIL' "IIS application pool '$AppPoolName' was not found."
    }
}

$connectionString = [Environment]::GetEnvironmentVariable('ConnectionStrings__Portal', 'Machine')
if ([string]::IsNullOrWhiteSpace($connectionString)) {
    $connectionString = [Environment]::GetEnvironmentVariable('ConnectionStrings__Portal', 'Process')
}
if ([string]::IsNullOrWhiteSpace($connectionString)) {
    Write-Check 'SQL connection configuration' 'WARN' 'ConnectionStrings__Portal was not found in Machine or Process environment variables. It may be supplied through IIS web.config or a secret store; verify the effective application configuration manually.'
}
elseif ($connectionString -match '(?i)TrustServerCertificate\s*=\s*true') {
    Write-Check 'SQL TLS configuration' 'FAIL' 'TrustServerCertificate=True is present. Configure a trusted SQL Server certificate for production.'
}
else {
    Write-Check 'SQL connection configuration' 'PASS' 'ConnectionStrings__Portal is configured and does not enable TrustServerCertificate=True.'
}

if (-not [string]::IsNullOrWhiteSpace($SqlHost)) {
    $endpoint = '{0}:{1}' -f $SqlHost, $SqlPort
    try {
        $tcp = Test-NetConnection -ComputerName $SqlHost -Port $SqlPort -WarningAction SilentlyContinue
        if ($tcp.TcpTestSucceeded) {
            Write-Check 'SQL network path' 'PASS' "TCP connection to $endpoint succeeded. This does not verify SQL credentials or database permissions."
        }
        else {
            Write-Check 'SQL network path' 'FAIL' "TCP connection to $endpoint failed. Check routing, firewall, SQL listener, and port."
        }
    }
    catch {
        Write-Check 'SQL network path' 'FAIL' "The TCP connectivity check to $endpoint could not run."
    }
}

if ([string]::IsNullOrWhiteSpace($DataProtectionKeysPath)) {
    $DataProtectionKeysPath = [Environment]::GetEnvironmentVariable('DataProtection__KeysPath', 'Machine')
}
if ([string]::IsNullOrWhiteSpace($DataProtectionKeysPath)) {
    $DataProtectionKeysPath = [Environment]::GetEnvironmentVariable('DataProtection__KeysPath', 'Process')
}
if ([string]::IsNullOrWhiteSpace($DataProtectionKeysPath)) {
    Write-Check 'Data Protection key storage' 'WARN' 'DataProtection__KeysPath was not found. Production startup requires a persistent key directory outside the web root.'
}
else {
    try {
        $keysPath = [IO.Path]::GetFullPath($DataProtectionKeysPath)
        $webRoot = [IO.Path]::GetFullPath((Join-Path $resolvedAppPath 'wwwroot'))
        $webRootPrefix = $webRoot.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
        if ($keysPath.Equals($webRoot, [StringComparison]::OrdinalIgnoreCase) -or $keysPath.StartsWith($webRootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
            Write-Check 'Data Protection key storage' 'FAIL' 'The key directory must be outside the application web root.'
        }
        elseif (Test-Path -LiteralPath $keysPath -PathType Container) {
            Write-Check 'Data Protection key storage' 'PASS' 'The persistent key directory exists and is outside the web root.'
            if (-not [string]::IsNullOrWhiteSpace($AppPoolName)) {
                Write-Check 'Data Protection NTFS permissions' 'WARN' "Confirm IIS AppPool\$AppPoolName has Modify permission on the key directory; this script does not change or impersonate the pool identity."
            }
        }
        else {
            Write-Check 'Data Protection key storage' 'FAIL' 'The configured key directory does not exist. Create it and grant least-privilege NTFS access before starting the application.'
        }
    }
    catch {
        Write-Check 'Data Protection key storage' 'FAIL' 'The configured key directory path is invalid or cannot be resolved.'
    }
}

if (-not [string]::IsNullOrWhiteSpace($PublicBaseUrl)) {
    $parsedUrl = $null
    if ([Uri]::TryCreate($PublicBaseUrl, [UriKind]::Absolute, [ref]$parsedUrl) -and $parsedUrl.Scheme -eq 'https') {
        Write-Check 'PublicBaseUrl' 'PASS' 'An absolute HTTPS URL was supplied.'
    }
    else {
        Write-Check 'PublicBaseUrl' 'FAIL' 'PublicBaseUrl must be an absolute HTTPS URL.'
    }
}

Write-Host ''
Write-Host ("Summary: {0} failure(s), {1} warning(s)." -f $script:Failures, $script:Warnings)
if ($script:Failures -gt 0) { exit 1 }
exit 0
