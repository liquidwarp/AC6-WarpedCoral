# Integration tests use a private output directory and the caller's clean input.
param([string]$Builder, [string]$GamePath, [switch]$FirstPerson, [switch]$SkipAlternateCamera)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

$root = Split-Path -Parent $PSScriptRoot
$parent = [IO.Directory]::CreateDirectory((Join-Path $root 'artifacts')).FullName
$folder = 'test-' + [guid]::NewGuid().ToString('N')
$dir = Join-Path $parent $folder
$null = New-Item -ItemType Directory -Path $dir

function Invoke-CheckedBuild([string]$Source, [string]$Expected, [switch]$ShouldFail,
                             [string[]]$Options = @()) {
    $result = (& dotnet $Builder $Source @Options 2>&1 | Out-String)
    if (($LASTEXITCODE -ne 0) -ne $ShouldFail.IsPresent -or !$result.Contains($Expected)) {
        throw "Expected '$Expected'. Builder returned $LASTEXITCODE. $result"
    }
}

Push-Location -LiteralPath $dir
try {
    $null = New-Item -ItemType Directory -Path "$dir/patches"
    Copy-Item -LiteralPath "$root/layouts" -Destination $dir -Recurse
    $outFile = 'artifacts/mod/regulation.bin'
    $stock = Get-Item -LiteralPath $GamePath
    if ($stock.PSIsContainer) {
        $stock = Get-Item -LiteralPath "$GamePath/regulation.bin","$GamePath/Game/regulation.bin" -ErrorAction SilentlyContinue |
            Select-Object -First 1
    }
    $hasGraphics = Test-Path -LiteralPath "$($stock.DirectoryName)/Data0.bhd"
    # Exercise standalone regulation builds without recompressing graphics for each case.
    Copy-Item -LiteralPath $stock.FullName -Destination 'stock.bin'
    # Isolate the negative cases from layers that change the reference digest after layer 80.
    Get-ChildItem -LiteralPath "$root/patches" -Filter '*.csv' -File |
        Where-Object { $_.Name -match '^([0-7][0-9]|80)-' } |
        Copy-Item -Destination 'patches'
    $quickBoostDigest = 'A13F488F3E64FE28DFB44D67422F894E8B04783977483A72E5D5414DDE28FA57'
    Invoke-CheckedBuild 'stock.bin' $quickBoostDigest

    $header = 'Table,Id,Occurrence,Field,Expect,Operation,Value,Label'
    $custom = 'patches/81-test.csv'
    $lock = 'TentativePlayerParam,0,1,normalLock_MaxDist,1500,scale,0.8,test'
    Set-Content -LiteralPath $custom -Value @($header, $lock)
    Set-Content -LiteralPath 'patches/82-test.csv' -Value @(
        $header,
        'TentativePlayerParam,0,1,normalLock_MaxDist,1200,set,1500,"test, restored"'
    )
    Invoke-CheckedBuild 'stock.bin' $quickBoostDigest
    Write-Output 'PASS  Later layers read earlier values and can restore them.'

    # Both source rows are edited by earlier numbered files. Copies must start from stock.
    $copyHeader = 'Table,SourceId,Occurrence,NewId,Label'
    $copies = 'patches/84-test.copies.csv'
    $source = 'Bullet_Npc,42010701,2,2000000000,Second occurrence'
    Set-Content -LiteralPath $copies -Value @(
        $copyHeader, $source,
        'TentativePlayerParam,1,1,2000000000,Same ID in a different table'
    )
    Set-Content -LiteralPath 'patches/83-copy-edits.csv' -Value @(
        $header,
        'Bullet_Npc,2000000000,1,life,1,set,2,Edit only the new row',
        'TentativePlayerParam,2000000000,1,normalLock_MaxDist,450,scale-vanilla,2,Stock baseline'
    )
    $copyDigest = '3D9B8F907FA12362943A4D6D6C1DA01547817098C4CA8894E722924AF3DD768E'
    Invoke-CheckedBuild 'stock.bin' $copyDigest
    Write-Output 'PASS  Copies preserve source occurrences and support field edits in multiple tables.'

    $previous = (Get-FileHash -LiteralPath $outFile).Hash
    $badCopy = 'patches/extra.copies.csv'
    foreach ($case in @(
        @{ Row = $source; Message = 'Copy destination Bullet_Npc 2000000000 already exists' }
        @{ Row = 'TentativePlayerParam,1,1,0,stock'; Message = 'Copy destination TentativePlayerParam 0 already exists' }
        @{ Row = 'TentativePlayerParam,1,2,123,missing'; Message = 'Missing source row' }
        @{ Row = 'TentativePlayerParam,2000000000,1,123,chain'; Message = 'Missing source row' }
        @{ Row = 'Unknown,1,1,123,table'; Message = 'Unknown table' }
    )) {
        Set-Content -LiteralPath $badCopy -Value @($copyHeader, $case.Row)
        Invoke-CheckedBuild 'stock.bin' $case.Message -ShouldFail
    }
    if ((Get-FileHash -LiteralPath $outFile).Hash -cne $previous) { throw 'Invalid copy replaced output.' }
    Remove-Item -LiteralPath $copies, $badCopy, 'patches/83-copy-edits.csv'
    Invoke-CheckedBuild 'stock.bin' $quickBoostDigest
    Write-Output 'PASS  Invalid copies rejected and removing copy layers restores the baseline.'

    Remove-Item -LiteralPath $custom, 'patches/82-test.csv'
    $previous = (Get-FileHash -LiteralPath $outFile).Hash
    Invoke-CheckedBuild '--help' '--first-person'
    Invoke-CheckedBuild '--first-person' '<input>' -ShouldFail
    foreach ($option in '--increased-ammo', '--infinite-repair-kits', '--reduced-boss-health', '--no-first-person', '--first-persn') {
        Invoke-CheckedBuild 'stock.bin' 'Usage' -Options $option -ShouldFail
    }
    Invoke-CheckedBuild 'stock.bin' 'may only be specified once' -Options @('--first-person', '--first-person') -ShouldFail
    Invoke-CheckedBuild 'stock.bin' '99-first-person.csv' -Options '--first-person' -ShouldFail
    if ((Get-FileHash -LiteralPath $outFile).Hash -cne $previous) { throw 'Invalid build replaced output.' }
    Write-Output 'PASS  Invalid options and missing first-person layer rejected. Previous output preserved.'

    foreach ($layer in '40-camera.csv', '70-responsive-camera.csv') {
        Remove-Item -LiteralPath "patches/$layer"
        Invoke-CheckedBuild 'stock.bin' $layer -ShouldFail
        Copy-Item -LiteralPath "$root/patches/$layer" -Destination 'patches'
    }

    Copy-Item -Path "$root/patches/*.csv" -Destination 'patches' -Force
    # Packaging already verifies both presets. A local build verifies only the selected one.
    if (!$SkipAlternateCamera) {
        $other = @('--test', '--output', 'alternate')
        if (!$FirstPerson) { $other += '--first-person' }
        Invoke-CheckedBuild $GamePath 'Regression tests passed.' -Options $other
        Write-Output 'PASS  Alternate camera with the full patch set.'
    }

    # Extra layers must participate in regression checks even when their names are new.
    Set-Content -LiteralPath $custom -Value @($header, $lock)
    Invoke-CheckedBuild 'stock.bin' 'Decoded regulation digest mismatch' -Options @('--test', '--output', 'custom') -ShouldFail
    Remove-Item -LiteralPath $custom
    Write-Output 'PASS  An unrecognized tuning change fails the output check.'

    if ($hasGraphics) {
        $layout = 'layouts/drawparam.csv'
        $original = Get-Content -LiteralPath $layout
        $previous = (Get-FileHash -LiteralPath $outFile).Hash
        # default.gparam.dcx is audited even though it needs no edits.
        $default = $original | Where-Object { $_.StartsWith('default.gparam.dcx,') }
        Set-Content -LiteralPath $layout -Value ($original | Where-Object { $_ -ne $default })
        Invoke-CheckedBuild $GamePath 'Expected 284 draw parameters, found 283' -ShouldFail
        Set-Content -LiteralPath $layout -Value ($original + $default)
        Invoke-CheckedBuild $GamePath 'Duplicate draw parameter' -ShouldFail
        Set-Content -LiteralPath $layout -Value ($original -replace '^default\.gparam\.dcx,65453,', 'default.gparam.dcx,65453,0')
        Invoke-CheckedBuild $GamePath 'default.gparam.dcx differs from vanilla' -ShouldFail
        if ((Get-FileHash -LiteralPath $outFile).Hash -cne $previous) { throw 'Graphics failure replaced regulation.' }
        Set-Content -LiteralPath $layout -Value $original
        Write-Output 'PASS  Missing, duplicate and modified graphics inputs rejected.'
    }

    $previous = (Get-FileHash -LiteralPath $outFile).Hash
    $cases = @(
        @{ Rows = @($lock,$lock); Message = 'Duplicate edit' }
        @{ Rows = @($lock.Replace('1500,','1501,')); Message = 'expected 1501' }
        @{ Rows = @($lock.Replace(',0,1,',',0,9,')); Message = 'Missing row' }
        @{ Rows = @($lock.Replace('normalLock_MaxDist','missing')); Message = 'Unknown field' }
        @{ Rows = @($lock.Replace('scale','unknown')); Message = 'Unknown operation' }
        @{ Rows = @('EquipParamWeapon,10000200,1,unk54c_3,0,set,2,bit'); Message = 'Expected 0..1' }
        @{ Rows = @('AtkParam_Pc,10200000,1,staggerCriticalRate_Phys,24,set,2.5,integer'); Message = 'whole number' }
    )
    foreach ($case in $cases) {
        Set-Content -LiteralPath $custom -Value (@($header) + $case.Rows)
        Invoke-CheckedBuild $GamePath $case.Message -ShouldFail
    }
    Copy-Item -LiteralPath $outFile -Destination 'modified.bin'
    Invoke-CheckedBuild 'modified.bin' 'differs from vanilla' -ShouldFail
    Invoke-CheckedBuild $outFile 'input cannot also be the output' -ShouldFail
    Invoke-CheckedBuild 'missing' 'No regulation.bin' -ShouldFail
    if ((Get-FileHash -LiteralPath $outFile).Hash -cne $previous) { throw 'Failed build replaced the previous output.' }
    Write-Output 'PASS  Ten invalid builds rejected. Previous output preserved.'
} finally {
    Pop-Location
    $resolved = (Resolve-Path -LiteralPath $dir).Path
    if ($resolved -ceq (Join-Path $parent $folder) -and $folder -cmatch '^test-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
