param (
    [Parameter(Mandatory = $true)][string]$url,
    [Parameter(Mandatory = $true)][string]$apiKey,
    [Parameter(Mandatory = $true)][string]$rootFolder,
    [Parameter(Mandatory = $true)][string]$csvFilename,
    [Parameter(Mandatory = $true)][string]$fundingStream,
    [Parameter(Mandatory = $true)][string]$providerVersionId,
    [Parameter(Mandatory = $true)][string]$providerVersionName,
    [Parameter(Mandatory = $true)][string]$providerImportType,
    [Parameter(Mandatory = $true)][string]$targetDate,
    [Parameter(Mandatory = $true)][int]$providerVersion,
    [Parameter(Mandatory = $true)][string]$providerVersionDescription
)

Write-Host "Starting import";

if ([string]::IsNullOrWhiteSpace($url)) {
    Write-Host "##vso[task.logissue type=error;] Null or empty url";
}
else {
    Write-Host "Import Providers Url: $url";
}

if ([string]::IsNullOrWhiteSpace($apiKey)) {
    Write-Host "##vso[task.logissue type=error;] Null or empty api key ";
}

if ([string]::IsNullOrWhiteSpace($csvFilename)) {
    Write-Host "##vso[task.logissue type=error;] Null or empty csv file name";
}
else {
    Write-Host "Import Providers from $csvFilename";
}


If ("Custom", "SystemImported" -NotContains $providerImportType) { 
    Write-Host "##vso[task.logissue type=error;] $(providerImportType) is not a valid name! Please use Custom or SystemImported";
} 

if ($providerVersion -lt 1) {
    Write-Host "##vso[task.logissue type=error;] version should be at least version 1";
}

$versionsUrl = "$url/$providerVersionId";

Write-Host "Url to post to: $versionsUrl";

$headers = New-Object "System.Collections.Generic.Dictionary[[String],[String]]";
$headers.Add("sfa-userid", "8e9ad33b-9011-43be-a30c-eb6c8a6b7b49");
$headers.Add("sfa-username", "vsts");
$headers.Add("Accept", "application/json");
$headers.Add("Ocp-Apim-Subscription-Key", "$apiKey");
    
$stopTrying = $false
$retrycount = 1

$responseData = New-Object PSObject;
        
$columns = 'UKPRN', 'URN', 'LA (code)', 'LA (name)', 'OpenDate', 'CloseDate', 'EstablishmentTypeGroup (name)', 'TypeOfEstablishment (name)', 'PhaseOfEducation (name)', 'ReasonEstablishmentOpened (name)', 'EstablishmentStatus (name)', 'ReasonEstablishmentClosed (name)', 'EstablishmentName', 'EstablishmentNumber', 'Town', 'Postcode', 'Successor', 'TrustSchoolFlag (name)', 'Trusts (name)', 'Trusts (code)', 'RSCRegion (name)', 'GOR (name)', 'GOR (code)', 'DistrictAdministrative (name)', 'DistrictAdministrative (code)', 'AdministrativeWard (name)', 'AdministrativeWard (code)', 'CensusAreaStatisticWard (name)', 'MSOA (name)', 'MSOA (code)', 'LSOA (name)', 'LSOA (code)', 'ParliamentaryConstituency (name)', 'ParliamentaryConstituency (code)', 'Country (name)', 'ONS_Country_Code', 'ONS_Country_Name', 'ONS_LocalGovernmentGroupTypeCode', 'ONS_LocalGovernmentGroupTypeName', 'Street', 'Locality', 'Address3', 'PaymentOrganisationIdentifier', 'PaymentOrganisationName','PaymentOrganisationUkprn'

Write-Host "Assembling Providers from csv";

$providers = @();

$importedData = import-csv $rootFolder\$csvFilename | Select $columns


foreach ($item in $importedData) {
   
    $dateOpened = $null
    $dateClosed = $null

    $dateOpenedString = $item.'OpenDate';

    if ([string]::IsNullOrWhiteSpace($dateOpenedString) -eq $false) {
        try {
            $dateOpened = [Datetime]::ParseExact($dateOpenedString, [string[]]('dd/MM/yyyy', 'dd-MM-yyyy'), [Globalization.CultureInfo]::CreateSpecificCulture('en-GB'), [System.Globalization.DateTimeStyles]::None)
        }
        catch {
            Write-Error "Unable to parse open date $dateOpenedString in provider $($item.UKPRN)";
        }
    }

    $dateClosedString = $item.'CloseDate';
    if ([string]::IsNullOrWhiteSpace($dateClosedString) -eq $false) {
        try {
            $dateClosed = [Datetime]::ParseExact($dateClosedString, [string[]]('dd/MM/yyyy', 'dd-MM-yyyy'), [Globalization.CultureInfo]::CreateSpecificCulture('en-GB'), [System.Globalization.DateTimeStyles]::None)
        }
        catch {
            Write-Error "Unable to parse close date $dateClosedString in provider $($item.UKPRN)";
        }
    }

    if ([string]::IsNullOrWhiteSpace($item.UKPRN) -eq $false) { 

        $provider = @{
            providerVersionId_providerId  = $providerVersionId + "_" + $item.UKPRN
            providerId                    = $item.UKPRN
            providerVersionId             = $providerVersionId
            name                          = $item.'EstablishmentName'
            urn                           = $item.URN
            ukPrn                         = $item.UKPRN
            upin                          = ""
            establishmentNumber           = $item.'EstablishmentNumber'
            dfeEstablishmentNumber        = $item.'LA (code)' + "" + $item.'EstablishmentNumber'
            authority                     = $item.'LA (name)'
            providerType                  = $item.'EstablishmentTypeGroup (name)'
            providerSubType               = $item.'TypeOfEstablishment (name)'
            dateOpened                    = $dateOpened
            dateClosed                    = $dateClosed
            providerProfileIdType         = ""
            laCode                        = $item.'LA (code)'
            navVendorNo                   = ""
            crmAccountId                  = ""
            legalName                     = ""
            status                        = $item.'EstablishmentStatus (name)'
            phaseOfEducation              = $item.'PhaseOfEducation (name)'
            reasonEstablishmentOpened     = $item.'ReasonEstablishmentOpened (name)'
            reasonEstablishmentClosed     = $item.'ReasonEstablishmentClosed (name)'
            successor                     = $item.Successor
            trustStatus                   = $item.'TrustSchoolFlag (name)'
            trustName                     = $item.'Trusts (name)'
            trustCode                     = $item.'Trusts (code)'
            town                          = $item.'Town'
            postcode                      = $item.'Postcode'
            localAuthorityName            = $item.'LA (name)'
            companiesHouseNumber          = ""
            groupIdNumber                 = ""
            rscRegionName                 = $item.'RSCRegion (name)'
            rscRegionCode                 = ""
            governmentOfficeRegionName    = $item.'GOR (name)'
            governmentOfficeRegionCode    = $item.'GOR (code)'
            districtName                  = $item.'DistrictAdministrative (name)'
            districtCode                  = $item.'DistrictAdministrative (code)'
            wardName                      = $item.'AdministrativeWard (name)'
            wardCode                      = $item.'AdministrativeWard (code)'
            censusWardName                = $item.'CensusAreaStatisticWard (name)'
            censusWardCode                = ""
            middleSuperOutputAreaName     = $item.'MSOA (name)'
            middleSuperOutputAreaCode     = $item.'MSOA (code)'
            lowerSuperOutputAreaName      = $item.'LSOA (name)'
            lowerSuperOutputAreaCode      = $item.'LSOA (code)'
            parliamentaryConstituencyName = $item.'ParliamentaryConstituency (name)'
            parliamentaryConstituencyCode = $item.'ParliamentaryConstituency (code)'
            countryCode                   = $item.'ONS_Country_Code'
            countryName                   = $item.'ONS_Country_Name'
            localGovernmentGroupTypeCode  = $item.'ONS_LocalGovernmentGroupTypeCode'
            localGovernmentGroupTypeName  = $item.'ONS_LocalGovernmentGroupTypeName'
            street                        = $item.'Street'
            locality                      = $item.'Locality'
            address3                      = $item.'Address3'
            paymentOrganisationIdentifier = $item.'PaymentOrganisationIdentifier'
            paymentOrganisationName       = $item.'PaymentOrganisationName'
			PaymentOrganisationUkprn 	  = $item.'PaymentOrganisationUkprn'
            providerTypeCode         	  = $item.'EstablishmentTypeGroup (code)'
            providerSubTypeCode 	      = $item.'TypeOfEstablishment (code)'
            previousLACode 	              = $item.'PreviousLA (code)'
            previousLAName 	              = $item.'PreviousLA (name)'
            previousEstablishmentNumber   = $item.'PreviousEstablishmentNumber'
        }

        $providers += $provider
    }
}

$versionProviders = @{
    name              = $providerVersionName
    providerVersionId = $providerVersionId
    versionType       = $providerImportType
    description       = $providerVersionDescription
    version           = $providerVersion
    fundingStream     = $fundingStream
    targetDate        = $targetDate
    created           = [System.DateTimeOffset]::Now
    providers         = $providers
}
       
$correlationId = [guid]::NewGuid().ToString()

if ($headers.ContainsKey("sfa-correlationId") -eq $false) {
    $headers.Add("sfa-correlationId", $correlationId);
}
else {
    $headers["sfa-correlationId"] = $correlationId
}

Write-Host "Importing $_ with correlation id $correlationId" -ForegroundColor Yellow
        
$jsonVersionProviders = $versionProviders | ConvertTo-Json

Write-Debug $jsonVersionProviders

do {
    try {
        $responseData = Invoke-WebRequest -Uri $versionsUrl -Method POST -Headers $headers -Body  $jsonVersionProviders -ContentType "application/json; charset=utf-8" -DisableKeepAlive -UseBasicParsing;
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
    