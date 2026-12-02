[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$BaseUrl,
    [switch]$AllowHttpForTesting,
    [ValidateRange(1, 120)][int]$TimeoutSeconds = 15
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$uri = $null
if (-not [Uri]::TryCreate($BaseUrl, [UriKind]::Absolute, [ref]$uri)) {
    throw 'BaseUrl must be an absolute URL.'
}
if ($uri.Scheme -ne 'https' -and -not ($AllowHttpForTesting -and $uri.Scheme -eq 'http')) {
    throw 'HTTPS is required. AllowHttpForTesting is only for isolated non-production checks.'
}
if (-not [string]::IsNullOrWhiteSpace($uri.UserInfo) -or -not [string]::IsNullOrWhiteSpace($uri.Query) -or -not [string]::IsNullOrWhiteSpace($uri.Fragment)) {
    throw 'BaseUrl must not contain credentials, query parameters, or a fragment.'
}

$base = $uri.AbsoluteUri.TrimEnd('/')
$client = [System.Net.Http.HttpClient]::new()
$client.Timeout = [TimeSpan]::FromSeconds($TimeoutSeconds)

try {
    foreach ($endpoint in @('live', 'ready')) {
        $requestUri = "$base/health/$endpoint"
        try {
            $response = $client.GetAsync($requestUri).GetAwaiter().GetResult()
        }
        catch {
            throw "Health endpoint '$requestUri' could not be reached. Check DNS, firewall, TLS certificate trust, and IIS binding."
        }

        try {
            $statusCode = [int]$response.StatusCode
            if (-not $response.IsSuccessStatusCode) {
                throw "Health endpoint '/health/$endpoint' returned HTTP $statusCode. The application is not ready."
            }
            Write-Host "[PASS] /health/$endpoint returned HTTP $statusCode." -ForegroundColor Green
        }
        finally {
            $response.Dispose()
        }
    }
}
finally {
    $client.Dispose()
}

Write-Host 'Portal HTTP health checks passed.' -ForegroundColor Green
