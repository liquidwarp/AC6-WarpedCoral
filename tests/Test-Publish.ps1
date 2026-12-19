# Exercise publication independently of the game and .NET builder.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$publish = Join-Path $root 'packaging/Publish-Release.ps1'
$dir = [IO.Directory]::CreateTempSubdirectory('WarpedCoral-publish-').FullName
try {
    $zip = Join-Path $dir 'sample.zip'
    $releases = Join-Path $dir 'releases'
    $target = Join-Path $releases 'sample.zip'
    Set-Content -LiteralPath $zip -Value 'first build'
    & $publish -Zip $zip -Directory $releases
    $originalZip = (Get-FileHash -LiteralPath $target).Hash
    $originalChecksum = Get-Content -LiteralPath "$target.sha256" -Raw

    if ($IsWindows) {
        $lock = [IO.File]::Open("$target.sha256", 'Open', 'Read', 'None')
        try {
            Set-Content -LiteralPath $zip -Value 'blocked replacement'
            try {
                & $publish -Zip $zip -Directory $releases
                throw 'Unexpectedly replaced a locked checksum.'
            } catch [IO.IOException], [UnauthorizedAccessException] {
                if (Test-Path -LiteralPath $zip) { throw 'Failure happened before the ZIP was replaced.' }
            }
        } finally { $lock.Dispose() }
        if ((Get-FileHash -LiteralPath $target).Hash -cne $originalZip -or
            (Get-Content -LiteralPath "$target.sha256" -Raw) -cne $originalChecksum) {
            throw 'Checksum failure damaged the previous release.'
        }
        Write-Output 'PASS  Locked checksum preserves the previous ZIP and checksum.'
    }

    Set-Content -LiteralPath $zip -Value 'next build'
    $nextHash = (Get-FileHash -LiteralPath $zip).Hash
    & $publish -Zip $zip -Directory $releases
    if ((Get-FileHash -LiteralPath $target).Hash -cne $nextHash -or
        (Get-Content -LiteralPath "$target.sha256" -Raw).Trim() -cne "$($nextHash.ToLowerInvariant())  sample.zip" -or
        @(Get-ChildItem -LiteralPath $releases -Force).Count -ne 2) {
        throw 'Release replacement left incorrect files.'
    }
    Write-Output 'PASS  Release replacement publishes only the new ZIP and matching checksum.'
} finally {
    $resolved = (Resolve-Path -LiteralPath $dir).Path
    $temp = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath())
    if ($resolved -ceq $dir -and [IO.Path]::GetDirectoryName($resolved) -eq $temp) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
