# Checks a running Learning Portal API after a deployment, as in Section 26:
# /health says Healthy, /api/status has the expected version, and the catalog returns courses.
# Example: ./scripts/smoke-check.ps1 -BaseUrl https://localhost:5081 -ExpectedVersion 1.0.0
param(
    [Parameter(Mandatory = $true)]
    [string]$BaseUrl,

    [Parameter(Mandatory = $true)]
    [string]$ExpectedVersion
)

$BaseUrl = $BaseUrl.TrimEnd('/')
$passed = 0
$total = 3

# A new revision, or an API that scaled to zero, can need a few seconds for its first answer.
function Invoke-WithRetry {
    param([string]$Path)

    for ($attempt = 1; $attempt -le 10; $attempt++) {
        try {
            return Invoke-WebRequest -Uri "$BaseUrl$Path" -UseBasicParsing -TimeoutSec 30
        }
        catch {
            if ($attempt -eq 10) {
                return $null
            }
            Start-Sleep -Seconds 6
        }
    }
}

$health = Invoke-WithRetry -Path '/health'
if ($null -ne $health -and $health.Content -eq 'Healthy') {
    Write-Host 'PASS health'
    $passed++
}
else {
    Write-Host 'FAIL health: /health did not say Healthy'
}

# Right after a release, the previous revision can still answer for some seconds, so an old version is asked again.
$version = $null
for ($attempt = 1; $attempt -le 10; $attempt++) {
    $status = Invoke-WithRetry -Path '/api/status'
    $version = if ($null -ne $status) { ($status.Content | ConvertFrom-Json).version } else { $null }
    if ($version -eq $ExpectedVersion -or $attempt -eq 10) {
        break
    }
    Start-Sleep -Seconds 6
}

if ($version -eq $ExpectedVersion) {
    Write-Host "PASS version $version"
    $passed++
}
else {
    Write-Host "FAIL version: expected $ExpectedVersion, got $version"
}

$catalog = Invoke-WithRetry -Path '/api/courses'
$courses = if ($null -ne $catalog) { @($catalog.Content | ConvertFrom-Json) } else { @() }
if ($courses.Count -gt 0) {
    Write-Host "PASS catalog, $($courses.Count) courses"
    $passed++
}
else {
    Write-Host 'FAIL catalog: no courses'
}

if ($passed -lt $total) {
    Write-Host "Smoke checks failed, $passed of $total."
    exit 1
}

Write-Host "Smoke checks passed, $passed of $total."
