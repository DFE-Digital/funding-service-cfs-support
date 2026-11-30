[cmdletbinding()]
param(
    [Parameter(Mandatory=$true)]
    [string] $BaseDir
)


function Test-JsonFileIsValid
{
    param(
        [Parameter(Mandatory=$true)]
        [string] $Path
    )

    $fileContent = Get-Content -Path $Path -Raw

    $isValid = Test-Json -Json $fileContent

    return $isValid
}

function Get-FilesToValidate
{
    param(
        [Parameter(Mandatory=$true)]
        [string] $BaseDir
    )

    $foldersToValidate = @("MetaData", "systemconfig")
    $filesToValidate = @()

    foreach($folder in $foldersToValidate) {
        $filePath = Join-Path -Path $baseDir -ChildPath $folder
        $filesInFolder = Get-ChildItem -Recurse -Path $filePath -Filter *.json

        $filesInFolder | ForEach-Object { $filesToValidate += $_.FullName }
    }

    return $filesToValidate
}

$exitCode = 0

$filesToValidate = Get-FilesToValidate -BaseDir $BaseDir

foreach($file in $filesToValidate) {
    Write-Verbose "Validating file $file"
    $isValid = Test-JsonFileIsValid -Path $file

    if(-not $isValid) {
        Write-Error "File '$file' is not valid json!"
        $exitCode = 1
    } else {
        Write-Verbose "File validates ok."
    }
}

exit $exitCode