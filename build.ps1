[CmdletBinding()]
param(
    [Parameter(Mandatory, Position=0)]
    [string]$GamePath,
    [switch]$Test
)
$ErrorActionPreference = 'Stop'
$inputPath = (Resolve-Path -LiteralPath $GamePath).ProviderPath
Push-Location -LiteralPath $PSScriptRoot
try {
    dotnet build src/WarpedCoral.csproj --configuration Release --nologo
    if ($LASTEXITCODE) { throw 'Builder compilation failed.' }

    $builder = Join-Path $PSScriptRoot 'src/bin/Release/net10.0/WarpedCoral.dll'
    dotnet $builder $inputPath
    if ($LASTEXITCODE) { throw 'Regulation build failed.' }

    if ($Test) {
        & "$PSScriptRoot/tests/Test-Build.ps1" -Builder $builder -GamePath $inputPath
    }
} finally {
    Pop-Location
}
