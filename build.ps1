[CmdletBinding()]
param(
    [Parameter(Position=0)]
    [string]$GamePath = 'E:\SteamLibrary\steamapps\common\ARMORED CORE VI FIRES OF RUBICON\Game',
    [switch]$FirstPerson,
    [switch]$Test
)
$ErrorActionPreference = 'Stop'
$inputPath = (Resolve-Path -LiteralPath $GamePath).ProviderPath

$artifacts = Join-Path $PSScriptRoot 'artifacts'
$mod = Join-Path $artifacts 'mod'
$stage = Join-Path $artifacts ('build-' + [guid]::NewGuid().ToString('N'))
if ($inputPath -eq $mod -or $inputPath.StartsWith("$mod\", [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The game input cannot be inside the release directory.'
}
if ((Test-Path -LiteralPath $artifacts) -and (Get-Item -LiteralPath $artifacts -Force).LinkType) {
    throw 'The artifacts directory cannot be a link.'
}

Push-Location -LiteralPath $PSScriptRoot
try {
    if (!(Test-Path -LiteralPath 'lib/FS-WarpedSoft/WarpedSoft.csproj')) {
        git submodule update --init -- lib/FS-WarpedSoft
        if ($LASTEXITCODE) { throw 'Could not initialize FS-WarpedSoft.' }
    }
    dotnet build src/WarpedCoral.csproj --configuration Release --nologo
    if ($LASTEXITCODE) { throw 'Builder compilation failed.' }

    $builder = Join-Path $PSScriptRoot 'src/bin/Release/net10.0/WarpedCoral.dll'
    if ($Test) {
        & "$PSScriptRoot/tests/Test-Build.ps1" -Builder $builder -GamePath $inputPath -FirstPerson:$FirstPerson
    }

    $options = @('--output', $stage)
    if ($FirstPerson) { $options += '--first-person' }
    if ($Test) { $options += '--test' }
    dotnet $builder $inputPath @options
    if ($LASTEXITCODE) { throw 'Mod build failed.' }

    # Replace the entire release only after the build and requested tests pass.
    if (Test-Path -LiteralPath $mod) {
        $existing = Get-Item -LiteralPath $mod -Force
        if (!$existing.PSIsContainer -or $existing.LinkType -or $existing.FullName -ne $mod) {
            throw "Expected a local release directory at $mod."
        }
        Remove-Item -LiteralPath $mod -Recurse -Force
    }
    [IO.Directory]::Move($stage, $mod)
    Write-Host "Built $mod"
} finally {
    Pop-Location
    if ((Test-Path -LiteralPath $stage) -and (Resolve-Path -LiteralPath $stage).ProviderPath -ceq $stage) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
