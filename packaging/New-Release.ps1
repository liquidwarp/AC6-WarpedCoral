# Called by build.ps1 after both staged presets have passed regression checks.
param(
    [Parameter(Mandatory)][string]$Stage,
    [Parameter(Mandatory)][string]$Version
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$releases = Join-Path $root 'artifacts/releases'
if ((Test-Path -LiteralPath $releases) -and (Get-Item -LiteralPath $releases -Force).LinkType) {
    throw 'The releases directory cannot be a link.'
}

# Only the files listed here can enter the ZIP.
$files = [ordered]@{}
foreach ($camera in 'Third Person', 'First Person') {
    $preset = $camera.Replace(' ', '')
    $files["mod/$preset/regulation.bin"] = Join-Path $Stage "$preset/regulation.bin"
    $name = "Warped Coral - $camera.me3"
    $files[$name] = Join-Path $Stage $name
    @"
profileVersion = "v1"
start_online = false

[[supports]]
game = "ac6"

[[packages]]
id = "warped-coral"
path = 'mod/$preset'

[[packages]]
id = "graphics"
path = 'mod/Graphics'
"@ | Set-Content -LiteralPath $files[$name] -Encoding ascii
}

# Both presets passed the same graphics digest check. Standalone regulation builds omit graphics.
$draw = 'param/drawparam'
$folder = Join-Path $Stage "ThirdPerson/$draw"
$graphics = if (Test-Path -LiteralPath $folder -PathType Container) {
    Get-ChildItem -LiteralPath $folder -File -Filter '*.gparam.dcx' | Sort-Object Name
}
if (!$graphics) {
    throw 'A release requires graphics overrides. Use -GamePath with the full game installation.'
}
foreach ($file in $graphics) {
    $files["mod/Graphics/$draw/$($file.Name)"] = $file.FullName
}

$files['README.md'] = Join-Path $root 'README.md'
$files['UNLICENSE'] = Join-Path $root 'UNLICENSE'

$name = "WarpedCoral-v$Version.zip"
$zip = Join-Path $Stage $name
$archive = [IO.Compression.ZipFile]::Open($zip, 'Create')
try {
    foreach ($entry in $files.GetEnumerator()) {
        $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive, $entry.Value, $entry.Key, 'Optimal')
    }
} finally {
    $archive.Dispose()
}

# Check the actual extracted download, including paths with spaces.
$check = Join-Path $Stage 'extracted release'
[IO.Compression.ZipFile]::ExtractToDirectory($zip, $check)
if (@(Get-ChildItem -LiteralPath $check -Recurse -File -Force).Count -ne $files.Count) {
    throw 'Unexpected release file count.'
}
$me3 = Get-Command me3 -CommandType Application -ErrorAction SilentlyContinue
foreach ($entry in $files.GetEnumerator()) {
    $path = Join-Path $check $entry.Key
    if ((Get-FileHash -LiteralPath $path).Hash -ne (Get-FileHash -LiteralPath $entry.Value).Hash) {
        throw "Failed ZIP verification for $($entry.Key)."
    }
    if ($me3 -and $path.EndsWith('.me3')) {
        & $me3.Source profile show --file $path
        if ($LASTEXITCODE) { throw "ME3 rejected $($entry.Key)." }
    }
}

& "$PSScriptRoot/Publish-Release.ps1" -Zip $zip -Directory $releases
Write-Host "Verified $($files.Count) files. Built $releases/$name and its SHA-256 checksum."
