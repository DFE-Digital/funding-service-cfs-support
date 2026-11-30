param (
    [Parameter(Mandatory = $true)][string]$rootFolder,
    [Parameter(Mandatory = $true)][string]$url,
    [Parameter(Mandatory = $true)][string]$apiKey
)

if ([string]::IsNullOrWhiteSpace($url)) {
    Write-Host "##vso[task.logissue type=error;] Null or empty url";
}
else {
    Write-Host "Definitions Url: $url";
}

# Enable TLS 1.3 for powershell
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls13

$headers = New-Object "System.Collections.Generic.Dictionary[[String],[String]]";
$headers.Add("sfa-userid", "8e9ad33b-9011-43be-a30c-eb6c8a6b7b49");
$headers.Add("sfa-username", "vsts");
$headers.Add("Accept", "application/json");
$headers.Add("Ocp-Apim-Subscription-Key", $apiKey);

Get-ChildItem -Path $rootFolder -Directory | 

ForEach-Object {

 $fundingStreamId = $_.Name

 Get-ChildItem -Path "$rootFolder\$fundingStreamId" | 
 
 ForEach-Object {

    $fundingPeriodId = $_.Name

    Get-ChildItem -Path "$rootFolder\$fundingStreamId\$fundingPeriodId" |

    ForEach-Object {

        $fundingLineIdFileName = $_.Name

        $fundingLineId = [System.IO.Path]::GetFileNameWithoutExtension($_.Name)

        $fundingDateFile = "$rootFolder\$fundingStreamId\$fundingPeriodId\$fundingLineIdFileName"
        
        $stopTrying = $false

        $retrycount = 1

        $responseData = New-Object PSObject;

        $jsonContent = Get-Content $fundingDateFile -Raw 

        $correlationId = [guid]::NewGuid().ToString()

        if ($headers.ContainsKey("sfa-correlationId") -eq $false) {
            $headers.Add("sfa-correlationId", $correlationId);
        }
        else {
            $headers["sfa-correlationId"] = $correlationId
        }

        $apiUrl = "$url/$fundingStreamId/$fundingPeriodId/$fundingLineId"

        Write-Host "Posting $fundingDateFile with correlation id $correlationId to $apiUrl " -ForegroundColor Yellow


        do {
            try {
                $responseData = Invoke-WebRequest -Uri $apiUrl -Method POST -Headers $headers -Body $jsonContent -ContentType "application/json; charset=utf-8" -DisableKeepAlive -UseBasicParsing
                Write-Host "$_ saved successfully" -ForegroundColor Green
                $stopTrying = $true
            }
            catch {
                $responseData = $_.Exception

                if ($retrycount -gt 3) {
                    Write-Host "##vso[task.logissue type=error;] $_ failed after 3 attempts, please check app insights with correlation id $correlationId" -ForegroundColor Red
                    Write-Error $responseData
                    $stopTrying = $true
                }
                else {
                    Write-Host "##vso[task.logissue type=warning;] $_ failed, retrying in 3 seconds." -ForegroundColor Yellow
                    Start-Sleep -Seconds 3
                    $retrycount = $retrycount + 1
                }

            }
        }
        While ($stopTrying -eq $false)
    }
 }
}
