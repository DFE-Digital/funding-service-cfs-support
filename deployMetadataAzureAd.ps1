param (
    [Parameter(Mandatory = $true)][string]$rootFolder,
    [Parameter(Mandatory = $true)][string]$url,
    [Parameter(Mandatory = $true)][string]$tokenServiceUrl,
    [Parameter(Mandatory = $true)][string]$scope,
    [Parameter(Mandatory = $true)][string]$clientId,
    [Parameter(Mandatory = $true)][string]$clientSecret,
    [Parameter(Mandatory = $true)][string]$httpVerb = "POST"
)

if ([string]::IsNullOrWhiteSpace($url)) {
    Write-Host "##vso[task.logissue type=error;] Null or empty url";
}
else {
    Write-Host "Definitions Url: $url";
}

# Enable TLS 1.3 for powershell
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls13

# get azure ad access token for the supplied credentials
$azureAdFormData = New-Object "System.Collections.Generic.Dictionary[[String],[String]]";
$azureAdFormData.Add("scope", $scope);
$azureAdFormData.Add("client_id", $clientId);
$azureAdFormData.Add("client_secret", $clientSecret);
$azureAdFormData.Add("grant_type", "client_credentials");

$azureAdHeaders = New-Object "System.Collections.Generic.Dictionary[[String],[String]]";
$azureAdHeaders.Add("Accept", "application/json");
$azureAdHeaders.Add("Content-Type", "application/x-www-form-urlencoded");

do {
    try {
        $responseData = Invoke-RestMethod -Uri $tokenServiceUrl -Method POST -Headers $headers -Body $azureAdFormData -DisableKeepAlive -UseBasicParsing
        $accessToken = $responseData.access_token;
        Write-Host "Succcessfully got AzureAD access token" -ForegroundColor Green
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

if ($null -eq $accessToken) {
    Write-Host "##vso[task.logissue type=error;] Access tokeb is null, cannot continue" -ForegroundColor Red
    exit;
}

$stopTrying = $false;

# make the meta data deployments
$headers = New-Object "System.Collections.Generic.Dictionary[[String],[String]]";
$headers.Add("sfa-userid", "8e9ad33b-9011-43be-a30c-eb6c8a6b7b49");
$headers.Add("sfa-username", "vsts");
$headers.Add("Accept", "application/json");
$headers.Add("Authorization", "Bearer $accessToken")

if (Test-Path $rootFolder) {
    Get-ChildItem "$rootFolder" -Include @("*.yaml","*.json") -rec |

            ForEach-Object {

                $stopTrying = $false
                $retrycount = 1

                $responseData = New-Object PSObject;

                $yamlContents = Get-Content $_.FullName -Raw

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
                        $responseData = Invoke-WebRequest -Uri $url -Method $httpVerb -Headers $headers -Body $yamlContents -ContentType "application/json; charset=utf-8" -DisableKeepAlive -UseBasicParsing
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