# Sends realistic reading traffic to the Learning Portal API, so that the monitoring pages and the bill have something to show.
# In each round: the catalog, every course in it, the status and the health endpoint.
# Enrollments need a signed-in student, so this script only reads.
# Example: ./scripts/traffic.ps1 -BaseUrl https://<the API's address> -Rounds 2
param(
    [Parameter(Mandatory = $true)]
    [string]$BaseUrl,

    [int]$Rounds = 10
)

$BaseUrl = $BaseUrl.TrimEnd('/')

function Send-PortalRequest {
    param(
        [string]$Path
    )

    $uri = "$BaseUrl$Path"
    try {
        $response = Invoke-WebRequest -Uri $uri -Method Get -UseBasicParsing
        $status = [int]$response.StatusCode
    }
    catch {
        $status = 0
        if ($null -ne $_.Exception.Response) {
            $status = [int]$_.Exception.Response.StatusCode
        }
        $response = $null
    }

    Write-Host ('GET   {0,-28} {1}' -f $Path, $status)

    # A short pause keeps the traffic well below the distro's sampling limit of five traces per second.
    Start-Sleep -Milliseconds 300
    return $response
}

$requests = 0
for ($round = 1; $round -le $Rounds; $round++) {
    Write-Host "Round $round of $Rounds"

    $catalog = Send-PortalRequest -Path '/api/courses'
    $requests++

    if ($null -ne $catalog) {
        foreach ($course in ($catalog.Content | ConvertFrom-Json)) {
            Send-PortalRequest -Path "/api/courses/$($course.id)" | Out-Null
            $requests++
        }
    }

    Send-PortalRequest -Path '/api/status' | Out-Null
    Send-PortalRequest -Path '/health' | Out-Null
    $requests += 2
}

Write-Host "Sent $requests requests."
