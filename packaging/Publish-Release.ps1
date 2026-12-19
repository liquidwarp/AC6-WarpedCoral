param(
    [Parameter(Mandatory)][string]$Zip,
    [Parameter(Mandatory)][string]$Directory
)
$ErrorActionPreference = 'Stop'
$Zip = (Resolve-Path -LiteralPath $Zip).ProviderPath
$name = [IO.Path]::GetFileName($Zip)
$hash = (Get-FileHash -LiteralPath $Zip -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $name" | Set-Content -LiteralPath "$Zip.sha256" -Encoding ascii
$destination = [IO.Path]::GetFullPath($Directory, $PWD.ProviderPath)
$null = [IO.Directory]::CreateDirectory($destination)
$target = Join-Path $destination $name

# Hash the absolute target to keep the mutex name short and free of path separators.
$lockPath = if ($IsWindows) { $target.ToUpperInvariant() } else { $target }
$lockId = [Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($lockPath))
$lock = [Threading.Mutex]::new($false, "WarpedCoral-$([Convert]::ToHexString($lockId))")
$acquired = $false
try {
    try { $acquired = $lock.WaitOne(0) }
    catch [Threading.AbandonedMutexException] { $acquired = $true }
    if (!$acquired) { throw "Another build is publishing $name." }

    $existing = [IO.File]::Exists($target)
    if ($existing) {
        # Keep the backup outside the automatically cleaned staging directory.
        $backup = "$target.$([guid]::NewGuid().ToString('N')).bak"
        [IO.File]::Replace($Zip, $target, $backup)
    } else {
        [IO.File]::Move($Zip, $target)
    }

    try {
        [IO.File]::Move("$Zip.sha256", "$target.sha256", $true)
    } catch {
        if ($existing) {
            [IO.File]::Move($backup, $target, $true)
        } else {
            [IO.File]::Delete($target)
        }
        throw
    }
    if ($existing) { [IO.File]::Delete($backup) }
} finally {
    if ($acquired) { $lock.ReleaseMutex() }
    $lock.Dispose()
}
