$ErrorActionPreference = 'Continue'
$hostIp = '192.168.10.11'
$ports = @(80, 443, 3306, 5038, 8088)
Write-Host "PBX host: $hostIp"
Write-Host "Runner: $env:COMPUTERNAME"
foreach ($port in $ports) {
    $result = Test-NetConnection -ComputerName $hostIp -Port $port -InformationLevel Quiet -WarningAction SilentlyContinue
    if ($result) {
        Write-Host ("TCP {0}: OPEN" -f $port)
    } else {
        Write-Host ("TCP {0}: CLOSED_OR_FILTERED" -f $port)
    }
}
foreach ($scheme in @('http','https')) {
    try {
        $url = $scheme + '://' + $hostIp + '/'
        $response = Invoke-WebRequest -Uri $url -MaximumRedirection 0 -TimeoutSec 6 -UseBasicParsing
        Write-Host ("{0} HTTP status: {1}" -f $scheme, [int]$response.StatusCode)
    } catch {
        if ($_.Exception.Response -and $_.Exception.Response.StatusCode) {
            Write-Host ("{0} HTTP status: {1}" -f $scheme, [int]$_.Exception.Response.StatusCode)
        } else {
            Write-Host ("{0} HTTP: NO_RESPONSE ({1})" -f $scheme, $_.Exception.Message)
        }
    }
}
Write-Host "Read-only connectivity check finished. No PBX settings or data were changed."
