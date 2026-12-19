[CmdletBinding(DefaultParameterSetName='Build')]
param(
    [Parameter(Position=0)]
    [string]$GamePath = $env:AC6_GAME_PATH,
    [Parameter(ParameterSetName='Build')]
    [switch]$FirstPerson,
    [Parameter(ParameterSetName='Release', Mandatory)]
    [switch]$PackageRelease,
    [Parameter(ParameterSetName='Release')]
    [ValidatePattern('\A[0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?\z')]
    [string]$Version = '1.0.0',
    [switch]$Test
)
$ErrorActionPreference = 'Stop'
if (!$GamePath) {
    $game = 'steamapps/common/ARMORED CORE VI FIRES OF RUBICON/Game'
    $libraries = @("${env:ProgramFiles(x86)}/Steam")
    $libraries += Get-PSDrive -PSProvider FileSystem |
        Where-Object { $_.Name.Length -eq 1 -and !$_.DisplayRoot } |
        ForEach-Object { Join-Path $_.Root 'SteamLibrary' }
    $found = @($libraries | ForEach-Object { "$_/$game" } |
        Where-Object { Test-Path -LiteralPath "$_/regulation.bin" -PathType Leaf -ErrorAction SilentlyContinue })
    if ($found.Count -ne 1) { throw 'Specify the AC6 game folder with -GamePath or AC6_GAME_PATH.' }
    $GamePath = $found[0]
}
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

$verify = $Test -or $PackageRelease
function Invoke-ModBuild([string]$OutputPath, [switch]$FirstPerson) {
    $options = @('--output', $OutputPath)
    if ($FirstPerson) { $options += '--first-person' }
    if ($verify) { $options += '--test' }
    dotnet $builder $inputPath @options
    if ($LASTEXITCODE) { throw "Mod build failed for $OutputPath." }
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
    if ($verify) {
        & "$PSScriptRoot/tests/Test-Publish.ps1"
        & "$PSScriptRoot/tests/Test-Build.ps1" -Builder $builder -GamePath $inputPath `
            -FirstPerson:$FirstPerson -SkipAlternateCamera:$PackageRelease
    }

    if ($PackageRelease) {
        # Keep the developer's active camera in artifacts/mod untouched.
        Invoke-ModBuild "$stage/ThirdPerson"
        Invoke-ModBuild "$stage/FirstPerson" -FirstPerson
        & "$PSScriptRoot/packaging/New-Release.ps1" -Stage $stage -Version $Version
        return
    }

    Invoke-ModBuild $stage -FirstPerson:$FirstPerson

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
