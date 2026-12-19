[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RepositoryRoot,
    [Parameter(Mandatory)][string]$ReleaseNotesPath,
    [Parameter(Mandatory)][string]$CommitSha,
    [string]$Repository = $env:GITHUB_REPOSITORY,
    [string]$GitHubToken = $env:GITHUB_TOKEN
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($CommitSha -notmatch '^[0-9a-f]{40}$') { throw "Invalid release commit SHA: $CommitSha" }
$RepositoryRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$ReleaseNotesPath = [IO.Path]::GetFullPath($ReleaseNotesPath)
if (-not (Test-Path -LiteralPath $ReleaseNotesPath)) { throw "Release notes file not found: $ReleaseNotesPath" }
$entries = @(Get-Content -LiteralPath $ReleaseNotesPath -Raw -Encoding UTF8 | ConvertFrom-Json)
if (@($entries | Where-Object { $a=$_.PSObject.Properties["commitSha"]; $b=$_.PSObject.Properties["deployedCommitSha"]; ($null -ne $a -and $a.Value -eq $CommitSha) -or ($null -ne $b -and $b.Value -eq $CommitSha) }).Count -gt 0) {
    Write-Host "Release history already contains commit $CommitSha; no duplicate entry was added."
    exit 0
}
$subject = (& git -C $RepositoryRoot log -1 --format=%s $CommitSha).Trim()
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($subject)) { throw 'Could not read the release commit subject.' }
$body = (& git -C $RepositoryRoot log -1 --format=%b $CommitSha) -join [Environment]::NewLine
$title = [regex]::Unescape("\u0628\u0647\u200C\u0631\u0648\u0632\u0631\u0633\u0627\u0646\u06CC \u062E\u0648\u062F\u06A9\u0627\u0631 \u0633\u0627\u0645\u0627\u0646\u0647")
$summary = "تغییرات این نسخه از سابقه Commit و درخواست ادغام دریافت شده است. عنوان ثبت‌شده: $subject"
$added = [Collections.Generic.List[string]]::new()
$fixed = [Collections.Generic.List[string]]::new()
$changed = [Collections.Generic.List[string]]::new()
$pr = $null
if (-not [string]::IsNullOrWhiteSpace($Repository) -and -not [string]::IsNullOrWhiteSpace($GitHubToken)) {
    try {
        $headers = @{ Authorization = "Bearer $GitHubToken"; Accept = 'application/vnd.github+json'; 'X-GitHub-Api-Version' = '2022-11-28' }
        $associated = Invoke-RestMethod -Method Get -Uri "https://api.github.com/repos/$Repository/commits/$CommitSha/pulls" -Headers $headers
        $pr = @($associated | Where-Object { $_.merged_at } | Sort-Object merged_at -Descending | Select-Object -First 1)[0]
    }
    catch { Write-Warning "Could not retrieve the merged PR description for release notes: $_" }
}
if ($null -ne $pr) {
    if (-not [string]::IsNullOrWhiteSpace([string]$pr.title)) { $title = [string]$pr.title }
    $lines = @(([string]$pr.body -split '\r?\n') | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $summaryLines = @($lines | Where-Object { $_ -notmatch '^(#+|[-*]|\d+\.)' } | Select-Object -First 3)
    if ($summaryLines.Count -gt 0) { $summary = ($summaryLines -join ' ').Trim() }
    foreach ($line in $lines) {
        if ($line -match '^[-*]\s+(.+)$') {
            $item = $Matches[1].Trim()
            if ($item -match '(?i)fix|correct|prevent|resolve|repair|رفع|اصلاح|جلوگیری|برطرف') { $fixed.Add($item) }
            else { $added.Add($item) }
        }
    }
}
if ($added.Count -eq 0 -and $fixed.Count -eq 0) {
    $changed.Add("Commit: $subject")
}
$now = [DateTime]::UtcNow
$tehran = [TimeZoneInfo]::FindSystemTimeZoneById('Iran Standard Time')
$localDate = [TimeZoneInfo]::ConvertTimeFromUtc($now, $tehran).ToString('yyyy.MM.dd')
$existingToday = @($entries | Where-Object { ([string]$_.version).StartsWith("$localDate.") } | ForEach-Object {
    $parts = ([string]$_.version).Split('.')
    if ($parts.Count -eq 4) { [int]$parts[3] } else { 0 }
})
if ($env:GITHUB_RUN_NUMBER -match '^\d+$') { $sequence = [int]$env:GITHUB_RUN_NUMBER } else { $sequence = if ($existingToday.Count -gt 0) { ($existingToday | Measure-Object -Maximum).Maximum + 1 } else { 1 } }
$version = "$localDate.$sequence"
$newEntry = [ordered]@{
    version = $version
    releasedAtUtc = $now.ToString('o')
    title = $title
    summary = $summary
    added = @($added)
    fixed = @($fixed)
    changed = @($changed)
    status = 'ready-for-deployment'
    commitSha = $CommitSha
}
$entries = @($newEntry) + @($entries)
$json = ConvertTo-Json -InputObject $entries -Depth 12
[IO.File]::WriteAllText($ReleaseNotesPath, $json + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
Write-Host "Release history entry $version added for commit $CommitSha."
