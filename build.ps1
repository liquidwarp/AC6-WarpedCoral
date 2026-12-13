[CmdletBinding()]
param(
    [Parameter(Position=0)]
    [string]$GamePath = 'E:\SteamLibrary\steamapps\common\ARMORED CORE VI FIRES OF RUBICON\Game',
    [switch]$FirstPerson,
    [switch]$IncreasedAmmo,
    [switch]$InfiniteRepairKits,
    [switch]$ReducedBossHealth,
    [switch]$Test
)
$ErrorActionPreference = 'Stop'
$inputPath = (Resolve-Path -LiteralPath $GamePath).ProviderPath
Push-Location -LiteralPath $PSScriptRoot
try {
    dotnet build src/WarpedCoral.csproj --configuration Release --nologo
    if ($LASTEXITCODE) { throw 'Builder compilation failed.' }

    $builder = Join-Path $PSScriptRoot 'src/bin/Release/net10.0/WarpedCoral.dll'
    $options = @()
    if ($FirstPerson) { $options += '--first-person' }
    if ($IncreasedAmmo) { $options += '--increased-ammo' }
    if ($InfiniteRepairKits) { $options += '--infinite-repair-kits' }
    if ($ReducedBossHealth) { $options += '--reduced-boss-health' }
    dotnet $builder $inputPath @options
    if ($LASTEXITCODE) { throw 'Warped Coral build failed.' }

    if ($Test) {
        & "$PSScriptRoot/tests/Test-Build.ps1" -Builder $builder -GamePath $inputPath
    }
} finally {
    Pop-Location
}
