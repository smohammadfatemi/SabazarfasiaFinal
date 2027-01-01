[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RepositoryRoot,
    [Parameter(Mandatory)][string]$ReleaseNotesPath,
    [Parameter(Mandatory)][string]$CommitSha,
    [string]$Repository = $env:GITHUB_REPOSITORY,
    [string]$GitHubToken = $env:GITHUB_TOKEN,
    [string]$BaselineCommit = $env:PORTAL_RELEASE_BASELINE_COMMIT,
    [switch]$IncludePullRequestDetails
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($CommitSha -notmatch '^[0-9a-f]{40}$') { throw "Invalid release commit SHA: $CommitSha" }

$RepositoryRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$ReleaseNotesPath = [IO.Path]::GetFullPath($ReleaseNotesPath)
if (-not (Test-Path -LiteralPath $ReleaseNotesPath)) { throw "Release notes file not found: $ReleaseNotesPath" }
$entries = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($ReleaseNotesPath, [Text.Encoding]::UTF8))
$latestRecordedCommit = $null
foreach ($candidate in $entries) {
    $property = $candidate.PSObject.Properties['commitSha']
    if ($null -eq $property -or [string]::IsNullOrWhiteSpace([string]$property.Value)) { continue }
    $candidateSha = [string]$property.Value
    & git -C $RepositoryRoot merge-base --is-ancestor $candidateSha $CommitSha 2>$null
    if ($LASTEXITCODE -eq 0) { $latestRecordedCommit = $candidateSha; break }
}
if (-not [string]::IsNullOrWhiteSpace($latestRecordedCommit)) { $BaselineCommit = $latestRecordedCommit }
if ($BaselineCommit -notmatch '^[0-9a-f]{40}$') { throw 'A known deployed baseline commit is required to build complete release history.' }
$recordedShas = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($entry in $entries) {
    $shaProperty = $entry.PSObject.Properties['commitSha']
    if ($null -ne $shaProperty -and -not [string]::IsNullOrWhiteSpace([string]$shaProperty.Value)) {
        [void]$recordedShas.Add([string]$shaProperty.Value)
    }
}
$range = "$BaselineCommit..$CommitSha"
$commitShas = @(& git -C $RepositoryRoot rev-list --first-parent --reverse $range)
if ($LASTEXITCODE -ne 0) { throw "Could not enumerate release commits in range $range." }
if ($commitShas.Count -eq 0 -and -not $recordedShas.Contains($CommitSha)) {
    $commitShas = @($CommitSha)
}
$now = [DateTime]::UtcNow
$tehran = [TimeZoneInfo]::FindSystemTimeZoneById('Iran Standard Time')
$localDate = [TimeZoneInfo]::ConvertTimeFromUtc($now, $tehran).ToString('yyyy.MM.dd')
if ($env:GITHUB_RUN_NUMBER -match '^\d+$') { $runSequence = [int]$env:GITHUB_RUN_NUMBER }
else { $runSequence = [int]$now.ToString('HHmmss') }
$maxSameDaySequence = 0
foreach ($existingEntry in $entries) {
    $versionMatch = [regex]::Match([string]$existingEntry.version, ('^' + [regex]::Escape($localDate) + '\.(\d+)$'))
    if ($versionMatch.Success) {
        $maxSameDaySequence = [Math]::Max($maxSameDaySequence, [int]$versionMatch.Groups[1].Value)
    }
}
$sequenceBase = [Math]::Max($runSequence, $maxSameDaySequence + 1)
$addedEntries = [Collections.Generic.List[object]]::new()
$headers = $null
if ($IncludePullRequestDetails -and -not [string]::IsNullOrWhiteSpace($Repository) -and -not [string]::IsNullOrWhiteSpace($GitHubToken)) {
    $headers = @{ Authorization = "Bearer $GitHubToken"; Accept = 'application/vnd.github+json'; 'X-GitHub-Api-Version' = '2022-11-28' }
}
$index = 0
foreach ($sha in $commitShas) {
    if ($recordedShas.Contains($sha)) { continue }
    $subject = (& git -C $RepositoryRoot log -1 --format=%s $sha).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($subject)) { throw "Could not read release commit $sha." }
    if ($subject -match '(?i)\[skip ci\]|\[no ci\]|release history metadata') { continue }
    $commitDateText = (& git -C $RepositoryRoot show -s --format=%cI $sha).Trim()
    $commitDate = if ($commitDateText) { [DateTimeOffset]::Parse($commitDateText).UtcDateTime } else { $now }
    $title = [regex]::Unescape("\u0628\u0647\u200C\u0631\u0648\u0632\u0631\u0633\u0627\u0646\u06CC \u062E\u0648\u062F\u06A9\u0627\u0631 \u0633\u0627\u0645\u0627\u0646\u0647")
    $summary = [regex]::Unescape("\u062A\u063A\u06CC\u06CC\u0631\u0627\u062A \u062B\u0628\u062A\u200C\u0634\u062F\u0647 \u062F\u0631 \u062A\u0627\u0631\u06CC\u062E\u0686\u0647 \u0645\u062E\u0632\u0646 \u0633\u0627\u0645\u0627\u0646\u0647.")
    $added = [Collections.Generic.List[string]]::new()
    $fixed = [Collections.Generic.List[string]]::new()
    $changed = [Collections.Generic.List[string]]::new()
    if ($null -ne $headers) {
        try {
            $associated = Invoke-RestMethod -Method Get -Uri "https://api.github.com/repos/$Repository/commits/$sha/pulls" -Headers $headers
            $pr = @($associated | Where-Object { $_.merged_at } | Sort-Object merged_at -Descending | Select-Object -First 1)[0]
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
        }
        catch { Write-Warning ("Could not retrieve PR details for commit {0}: {1}" -f $sha, $_) }
    }
    if ($added.Count -eq 0 -and $fixed.Count -eq 0) { $changed.Add("Commit: $subject") }
    $version = "$localDate.$($sequenceBase + $index)"
    $entry = [ordered]@{
        version = $version
        releasedAtUtc = $commitDate.ToString('o')
        lastCommitAtUtc = $commitDate.ToString('o')
        title = $title
        summary = $summary
        added = @($added)
        fixed = @($fixed)
        changed = @($changed)
        status = 'ready-for-deployment'
        commitSha = $sha
    }
    $addedEntries.Add([pscustomobject]$entry)
    [void]$recordedShas.Add($sha)
    $index++
}
if ($addedEntries.Count -eq 0) {
    Write-Host "No unrecorded commits were found after baseline $BaselineCommit."
    exit 0
}
$newEntries = @($addedEntries | Sort-Object { [version]$_.version } -Descending)
$entries = $newEntries + @($entries)
$json = ConvertTo-Json -InputObject $entries -Depth 12
[IO.File]::WriteAllText($ReleaseNotesPath, $json + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
Write-Host "Added $($addedEntries.Count) release history entries from $BaselineCommit through $CommitSha."
