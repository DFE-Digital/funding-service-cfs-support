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

if (Test-Path $rootFolder) {
	Get-ChildItem "$rootFolder" -Include @("*.yaml") -rec |

		ForEach-Object {

		$stopTrying = $false
		$retrycount = 1

		$responseData = New-Object PSObject;

		$yamlContents = Get-Content $_.FullName -Raw -Encoding UTF8

		$correlationId = [guid]::NewGuid().ToString()

		if ($headers.ContainsKey("yaml-file") -eq $false) {
			$headers.Add("yaml-file", $_.Name);
		}
		else {
			$headers["yaml-file"] = $_.Name
		}

		if ($headers.ContainsKey("sfa-correlationId") -eq $false) {
			$headers.Add("sfa-correlationId", $correlationId);
		}
		else {
			$headers["sfa-correlationId"] = $correlationId
		}

		Write-Host "Saving $_ with correlation id $correlationId" -ForegroundColor Yellow


    do {
        try {
            $responseData = Invoke-WebRequest -Uri $url -Method POST -Headers $headers -Body $yamlContents -ContentType "application/json; charset=utf-8" -DisableKeepAlive -UseBasicParsing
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
		
		Get-ChildItem "$rootFolder" -Include @("*.json") -rec |

		ForEach-Object {

		$stopTrying = $false
		$retrycount = 1

		$responseData = New-Object PSObject;

		$jsonContents = Get-Content $_.FullName -Raw -Encoding UTF8

		$correlationId = [guid]::NewGuid().ToString()

		if ($headers.ContainsKey("json-file") -eq $false) {
			$headers.Add("json-file", $_.Name);
		}
		else {
			$headers["json-file"] = $_.Name
		}

		if ($headers.ContainsKey("sfa-correlationId") -eq $false) {
			$headers.Add("sfa-correlationId", $correlationId);
		}
		else {
			$headers["sfa-correlationId"] = $correlationId
		}

		Write-Host "Saving $_ with correlation id $correlationId" -ForegroundColor Yellow


    do {
        try {
            $responseData = Invoke-WebRequest -Uri $url -Method POST -Headers $headers -Body $jsonContents -ContentType "application/json; charset=utf-8" -DisableKeepAlive -UseBasicParsing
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
else {
	Write-Host "##vso[task.logissue type=warning;] $rootFolder could not be found"
}