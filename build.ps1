[CmdletBinding()]
param(
    [Parameter(Position=0)]
    [string]$GamePath = 'E:\SteamLibrary\steamapps\common\ARMORED CORE VI FIRES OF RUBICON\Game',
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
    if ($LASTEXITCODE) { throw 'Warped Coral build failed.' }

    if ($Test) {
        & "$PSScriptRoot/tests/Test-Build.ps1" -Builder $builder -GamePath $inputPath
    }
} finally {
    Pop-Location
}
