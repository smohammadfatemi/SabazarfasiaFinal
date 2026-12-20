[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$PackagePath,
    [string]$SiteName = 'UMI-MOM',
    [string]$DataDirectory = 'C:\UMI-MOM_Data',
    [string]$BackupRoot = 'C:\UMI-MOM_Backups'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module WebAdministration -ErrorAction Stop

$PackagePath = (Resolve-Path -LiteralPath $PackagePath -ErrorAction Stop).Path
foreach ($required in @((Join-Path $PackagePath 'UmiMom.Api.dll'), (Join-Path $PackagePath 'web.config'))) {
    if (-not (Test-Path -LiteralPath $required -PathType Leaf)) { throw "Integrated UMI-MOM package is incomplete: $required" }
}
$site = Get-Website -Name $SiteName -ErrorAction Stop
$bindingInfo = @(Get-WebBinding -Name $SiteName | ForEach-Object { [string]$_.bindingInformation })
if ($bindingInfo.Count -ne 1 -or $bindingInfo[0] -ne '127.0.0.1:8090:') {
    throw "UMI-MOM engine must have exactly one loopback-only binding (127.0.0.1:8090). Found: $($bindingInfo -join ', ')"
}
$appRoot = [IO.Path]::GetFullPath([Environment]::ExpandEnvironmentVariables($site.PhysicalPath))
$appPool = $site.ApplicationPool
if (-not (Test-Path -LiteralPath $appRoot -PathType Container)) { throw "UMI-MOM IIS root does not exist: $appRoot" }
if (-not (Test-Path -LiteralPath $DataDirectory -PathType Container)) { throw "UMI-MOM data directory does not exist: $DataDirectory" }

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
New-Item -ItemType Directory -Path $BackupRoot -Force | Out-Null
$backupApp = Join-Path $BackupRoot "app-$stamp"
$backupData = Join-Path $BackupRoot "data-$stamp"
$stage = Join-Path $env:TEMP "UMI-MOM-Integrated-$stamp"
$poolWasStarted = (Get-WebAppPoolState -Name $appPool).Value -eq 'Started'
$siteWasStarted = (Get-Website -Name $SiteName).State -eq 'Started'
$committed = $false
$backupCompleted = $false

function Wait-ForPoolStop([string]$Name, [int]$Seconds = 90) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-WebAppPoolState -Name $Name).Value -ne 'Stopped' -and (Get-Date) -lt $deadline) { Start-Sleep -Seconds 1 }
    if ((Get-WebAppPoolState -Name $Name).Value -ne 'Stopped') { throw "IIS app pool '$Name' did not stop." }
}
function Test-EngineHealth([string]$ExpectedMode, [string]$SelectedMode) {
    $health = Invoke-RestMethod -Uri 'http://127.0.0.1:8090/api/umi-mom/health' -Headers @{ 'X-UMI-Data-Mode' = $SelectedMode } -TimeoutSec 20
    if ($health.status -ne 'ok' -or $health.storageMode -ne $ExpectedMode) {
        throw "Unexpected UMI-MOM engine health: $($health | ConvertTo-Json -Compress)"
    }
}

try {
    if ($PSCmdlet.ShouldProcess($appRoot, "Back up UMI-MOM app/data and deploy integrated engine from $PackagePath")) {
        New-Item -ItemType Directory -Path $stage -Force | Out-Null
        Copy-Item -Path (Join-Path $PackagePath '*') -Destination $stage -Recurse -Force
        if (-not (Test-Path (Join-Path $stage 'UmiMom.Api.dll'))) { throw 'Staging copy is missing UmiMom.Api.dll.' }

        $oldConfigPath = Join-Path $appRoot 'web.config'
        [xml]$oldConfig = Get-Content -LiteralPath $oldConfigPath -Raw
        [xml]$newConfig = Get-Content -LiteralPath (Join-Path $stage 'web.config') -Raw
        $oldAsp = $oldConfig.SelectSingleNode("//*[local-name()='aspNetCore']")
        $newAsp = $newConfig.SelectSingleNode("//*[local-name()='aspNetCore']")
        if ($null -eq $newAsp) { throw 'Published UMI-MOM web.config has no aspNetCore element.' }
        if ($null -ne $oldAsp) {
            foreach ($attribute in @('stdoutLogEnabled','stdoutLogFile','hostingModel')) {
                $value = $oldAsp.GetAttribute($attribute)
                if (-not [string]::IsNullOrWhiteSpace($value)) { $newAsp.SetAttribute($attribute,$value) }
            }
            $newEnv = $newAsp.SelectSingleNode("./*[local-name()='environmentVariables']")
            if ($null -eq $newEnv) {
                $newEnv = $newConfig.CreateElement('environmentVariables')
                [void]$newAsp.AppendChild($newEnv)
            }
            $oldEnv = $oldAsp.SelectNodes("./*[local-name()='environmentVariables']/*[local-name()='environmentVariable']")
            foreach ($item in $oldEnv) {
                if ($item.name -notin @('UMIMOM_DATA_DIR','UMIMOM_OPTIMIZER_URL','ASPNETCORE_ENVIRONMENT','DOTNET_ENVIRONMENT')) { continue }
                $existing = $newEnv.SelectSingleNode("./*[local-name()='environmentVariable' and @name='$($item.name)']")
                if ($null -eq $existing) {
                    $copy = $newConfig.CreateElement('environmentVariable')
                    $copy.SetAttribute('name',[string]$item.name)
                    $copy.SetAttribute('value',[string]$item.value)
                    [void]$newEnv.AppendChild($copy)
                } else {
                    $existing.SetAttribute('value',[string]$item.value)
                }
            }
        }
        $modeNode = $newAsp.SelectSingleNode("./*[local-name()='environmentVariables']/*[local-name()='environmentVariable' and @name='UMIMOM_MODE']")
        if ($null -eq $modeNode) {
            $envNode = $newAsp.SelectSingleNode("./*[local-name()='environmentVariables']")
            if ($null -eq $envNode) {
                $envNode = $newConfig.CreateElement('environmentVariables')
                [void]$newAsp.AppendChild($envNode)
            }
            $modeNode = $newConfig.CreateElement('environmentVariable')
            $modeNode.SetAttribute('name','UMIMOM_MODE')
            [void]$envNode.AppendChild($modeNode)
        }
        $modeNode.SetAttribute('value','PortalIntegrated')
        $newConfig.Save((Join-Path $stage 'web.config'))

        # Preserve site-specific production settings not emitted by dotnet publish.
        foreach ($settings in (Get-ChildItem -LiteralPath $appRoot -Filter 'appsettings.*.json' -File -ErrorAction SilentlyContinue)) {
            $destination = Join-Path $stage $settings.Name
            if (-not (Test-Path -LiteralPath $destination)) { Copy-Item -LiteralPath $settings.FullName -Destination $destination -Force }
        }

        if ($poolWasStarted) { Stop-WebAppPool -Name $appPool; Wait-ForPoolStop -Name $appPool }
        if ($siteWasStarted) { Stop-Website -Name $SiteName }
        New-Item -ItemType Directory -Path $backupApp -Force | Out-Null
        Copy-Item -Path (Join-Path $appRoot '*') -Destination $backupApp -Recurse -Force
        $backupCompleted = $true
        New-Item -ItemType Directory -Path $backupData -Force | Out-Null
        Copy-Item -Path (Join-Path $DataDirectory '*') -Destination $backupData -Recurse -Force
        Get-ChildItem -LiteralPath $appRoot -Force | Remove-Item -Recurse -Force
        Copy-Item -Path (Join-Path $stage '*') -Destination $appRoot -Recurse -Force

        $acl = "IIS AppPool\$appPool" + ':(OI)(CI)(M)'
        & icacls.exe $DataDirectory /grant $acl /T /C | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Could not grant $appPool access to $DataDirectory." }

        if ($poolWasStarted) { Start-WebAppPool -Name $appPool }
        if ($siteWasStarted) { Start-Website -Name $SiteName }
        $deadline = (Get-Date).AddSeconds(60)
        do {
            try {
                Test-EngineHealth 'portal-company-connected-sqlite' 'connected'
                Test-EngineHealth 'standalone-sqlite' 'independent'
                break
            }
            catch { if ((Get-Date) -ge $deadline) { throw }; Start-Sleep -Seconds 2 }
        } while ((Get-Date) -lt $deadline)

        foreach ($mode in @('connected','independent')) {
            try {
                Invoke-RestMethod -Uri 'http://127.0.0.1:8090/api/umi-mom/projects' -Headers @{ 'X-UMI-Data-Mode' = $mode } -TimeoutSec 10 | Out-Null
                throw "Unauthenticated direct UMI-MOM API request unexpectedly succeeded in $mode mode."
            } catch {
                if ($_.Exception.Response -and [int]$_.Exception.Response.StatusCode -eq 401) {
                    Write-Host "Direct unauthenticated API access correctly returns 401 in $mode mode."
                } elseif ($_.Exception.Message -like '*unexpectedly succeeded*') { throw }
                else { throw "Direct API rejection check failed in $mode mode: $($_.Exception.Message)" }
            }
        }
        if (-not (Test-Path -LiteralPath (Join-Path $DataDirectory 'umi-mom.db') -PathType Leaf)) {
            throw 'The independent UMI-MOM database was not created.'
        }

        $committed = $true
        Write-Host "Integrated UMI-MOM engine deployed. App backup: $backupApp"
        Write-Host "UMI-MOM data backup: $backupData"
    }
}
catch {
    $failure = $_
    if ($backupCompleted -and (Test-Path -LiteralPath $backupApp -PathType Container)) {
        try {
            if ((Get-WebAppPoolState -Name $appPool).Value -eq 'Started') { Stop-WebAppPool -Name $appPool; Wait-ForPoolStop -Name $appPool }
            Get-ChildItem -LiteralPath $appRoot -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
            Copy-Item -Path (Join-Path $backupApp '*') -Destination $appRoot -Recurse -Force
            if ($poolWasStarted) { Start-WebAppPool -Name $appPool }
            if ($siteWasStarted) { Start-Website -Name $SiteName }
            Write-Warning "Previous UMI-MOM application restored from $backupApp"
        } catch { Write-Error "Automatic UMI-MOM rollback also failed: $($_.Exception.Message)" }
    }
    if (-not $backupCompleted) {
        if ($poolWasStarted -and (Get-WebAppPoolState -Name $appPool).Value -eq 'Stopped') { Start-WebAppPool -Name $appPool }
        if ($siteWasStarted -and (Get-Website -Name $SiteName).State -ne 'Started') { Start-Website -Name $SiteName }
    }
    throw $failure
}
finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue }
}
