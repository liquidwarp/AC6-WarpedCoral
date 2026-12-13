# Integration tests use a private output directory and the caller's clean input.
param([string]$Builder, [string]$GamePath)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

$root = Split-Path -Parent $PSScriptRoot
$parent = (Resolve-Path -LiteralPath (Join-Path $root 'artifacts')).Path
$folder = 'test-' + [guid]::NewGuid().ToString('N')
$dir = Join-Path $parent $folder
$null = New-Item -ItemType Directory -Path $dir
$null = New-Item -ItemType Directory -Path "$dir/patches"
Copy-Item -LiteralPath "$root/layouts" -Destination $dir -Recurse
Get-ChildItem -Path "$root/patches/10-furo-*.csv","$root/patches/20-update-furo-1.09.1.csv" |
    Copy-Item -Destination "$dir/patches"

function Invoke-CheckedBuild([string]$Source, [string]$Expected, [switch]$ShouldFail, [switch]$CheckGraphics,
                             [string[]]$Options = @()) {
    $result = (& dotnet $Builder $Source @Options 2>&1 | Out-String)
    if (($LASTEXITCODE -ne 0) -ne $ShouldFail.IsPresent -or !$result.Contains($Expected)) {
        throw "Expected '$Expected'. Builder returned $LASTEXITCODE. $result"
    }
    if ($CheckGraphics) {
        # SHA-256 of each UTF-8 filename followed by its decoded GPARAM in layout order.
        # Derived from Raw Graphics CA + Vignette and the remaining stock fields.
        $graphics = 'DBB8917BD8CF8BF9DA230AEC48C61A91814A7282713C6114BBD043AA2FD6A2A8'
        $draw = 'artifacts/mod/param/drawparam'
        if (!$result.Contains($graphics) -or @(Get-ChildItem $draw -File).Count -ne 222) {
            throw "Unexpected CA and vignette output. $result"
        }
    }
}

Push-Location -LiteralPath $dir
try {
    $outFile = 'artifacts/mod/regulation.bin'
    $stock = Get-Item -LiteralPath $GamePath
    if ($stock.PSIsContainer) {
        $stock = Get-Item -LiteralPath "$GamePath/regulation.bin","$GamePath/Game/regulation.bin" -ErrorAction SilentlyContinue |
            Select-Object -First 1
    }
    $hasGraphics = Test-Path -LiteralPath "$($stock.DirectoryName)/Data0.bhd"
    # Exercise standalone regulation builds without recompressing graphics for each layer.
    Copy-Item -LiteralPath $stock.FullName -Destination 'stock.bin'
    $beforeMissiles = 'D54F6775050610A303714CEB15C7A5254D646A3177789910B5ABBB54031CA41D'
    Invoke-CheckedBuild 'stock.bin' $beforeMissiles
    Write-Output 'PASS  Original balance layers match the pre-missile baseline.'

    Copy-Item -LiteralPath "$root/patches/30-balance-missile-timing.csv" -Destination 'patches'
    $beforeCamera = '740419234EE34B689B4FAE0D6077D80BD2268F009D50E3CF013BDF4EA8B45174'
    Invoke-CheckedBuild 'stock.bin' $beforeCamera
    Write-Output 'PASS  Missile timing matches the pre-camera baseline.'

    Copy-Item -LiteralPath "$root/patches/40-camera.csv" -Destination 'patches'
    $beforeMovement = '97220E27C0674CD61CCDF0A8AA7A835F641FC1EB5B9AB53C7C6C58BD68D3E521'
    Invoke-CheckedBuild 'stock.bin' $beforeMovement
    Write-Output 'PASS  Camera layer matches the pre-movement baseline.'

    Copy-Item -LiteralPath "$root/patches/50-struggle-movement.csv" -Destination 'patches'
    # Independently derived by copying the 263 changed MovementAcTypeParam values
    # from Struggle Inc. 1.0 FULL into the pre-movement baseline.
    $beforeNext = 'E43AF915C635E55B0B45A4570BCBA24267604EBF52EF7018B0F027D3505A1CB8'
    Invoke-CheckedBuild 'stock.bin' $beforeNext
    Write-Output 'PASS  Struggle movement matches the pre-NEXT baseline.'

    Copy-Item -LiteralPath "$root/patches/60-next-movement.csv" -Destination 'patches'
    # Independently verified against the previous binder with NEXT's 82 selected
    # changes scaled from its 1.06.1 baseline to our 1.09.1 values.
    $beforeResponsive = '6AF252A025A7E7322DF3A4A1F6B02F362A627C92FAC08FDF82DEEB41A938BBC0'
    Invoke-CheckedBuild 'stock.bin' $beforeResponsive
    Write-Output 'PASS  NEXT changes match the pre-responsive baseline.'

    Copy-Item -LiteralPath "$root/patches/70-responsive-camera.csv" -Destination 'patches'
    # Nine follow rates per standard row, one third toward 0.95, rounded to hundredths.
    $digest = '37CBDD7B8A5B48B0FBF689B0931ADDAB51DD6DB698DBC976CCB2C92439A3B865'
    Invoke-CheckedBuild $GamePath $digest -CheckGraphics:$hasGraphics
    $previous = (Get-FileHash -LiteralPath $outFile).Hash
    Invoke-CheckedBuild 'stock.bin' 'first-person.csv' -Options '--first-person' -ShouldFail
    Invoke-CheckedBuild 'stock.bin' 'Usage' -Options '--first-persn' -ShouldFail
    if ((Get-FileHash -LiteralPath $outFile).Hash -cne $previous) { throw 'Invalid camera build replaced output.' }
    Copy-Item -LiteralPath "$root/patches/first-person" -Destination 'patches' -Recurse
    # Independently computed by copying the 98 stock camera IDs and 62 model
    # payloads from the 120 FOV download into the default binder without resizing.
    $firstPerson = 'B8F5FB58AF47070E80FB0A654BC6317855D6130C3A8A52C0AF3A62D64EF4B99E'
    Invoke-CheckedBuild 'stock.bin' $firstPerson -Options '--first-person'
    Write-Output 'PASS  First person matches the reference camera and model settings.'
    Invoke-CheckedBuild $GamePath $digest -CheckGraphics:$hasGraphics
    Write-Output 'PASS  Default responsive camera reproduced before and after first person.'
    if ($hasGraphics) {
        Write-Output 'PASS  Both builds match all 222 decoded CA and vignette overrides.'
        $layout = 'layouts/drawparam.csv'
        $original = Get-Content -LiteralPath $layout -Raw
        $previous = (Get-FileHash -LiteralPath $outFile).Hash
        Set-Content -LiteralPath $layout -Value ($original.Replace('default.gparam.dcx,65453,', 'default.gparam.dcx,65453,0'))
        Invoke-CheckedBuild $GamePath 'default.gparam.dcx differs from vanilla' -ShouldFail
        if ((Get-FileHash -LiteralPath $outFile).Hash -cne $previous) { throw 'Graphics failure replaced regulation.' }
        Set-Content -LiteralPath $layout -Value $original -NoNewline
        Write-Output 'PASS  A mismatched graphics input stops publication.'
    }

    $header = 'Table,Id,Occurrence,Field,Expect,Operation,Value,Label'
    $custom = 'patches/90-test.csv'
    $lock = 'TentativePlayerParam,0,1,normalLock_MaxDist,1500,scale,0.8,test'
    Set-Content -LiteralPath $custom -Value @($header, $lock)
    Set-Content -LiteralPath 'patches/91-test.csv' -Value @(
        $header,
        'TentativePlayerParam,0,1,normalLock_MaxDist,1200,set,1500,"test, restored"'
    )
    Invoke-CheckedBuild 'stock.bin' $digest
    Write-Output 'PASS  Later layers read earlier values and can restore them.'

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
