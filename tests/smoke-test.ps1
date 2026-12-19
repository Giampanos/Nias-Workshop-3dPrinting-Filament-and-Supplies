param(
    [string]$Exe
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Exe) {
    $candidates = @(
        (Join-Path $root 'dist\Nias Workshop 3dPrinting Filament and Supplies.exe'),
        (Join-Path $root 'Nias Workshop 3dPrinting Filament and Supplies.exe')
    )
    $Exe = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}
if (-not $Exe -or -not (Test-Path -LiteralPath $Exe)) {
    throw 'Built EXE not found. Run build.ps1 first or pass -Exe <path>.'
}

# Run from a throwaway copy so the smoke test never writes inventory streams,
# window placement or view state into the build output or the real app.
$tempDir = Join-Path ([IO.Path]::GetTempPath()) ('NiasWorkshop-smoke-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tempDir | Out-Null
$copy = Join-Path $tempDir 'NiasWorkshopSmoke.exe'
Copy-Item -LiteralPath $Exe -Destination $copy

$process = $null
try {
    $process = Start-Process -FilePath $copy -ArgumentList '--smoke-test --no-update-check' -PassThru
    $deadline = (Get-Date).AddSeconds(25)
    $opened = $false
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 400
        if ($process.HasExited) {
            throw "Nias Workshop exited during startup with code $($process.ExitCode)."
        }
        $process.Refresh()
        if ($process.MainWindowHandle -ne [IntPtr]::Zero) {
            $opened = $true
            break
        }
    }
    if (-not $opened) { throw 'Nias Workshop did not open a window within 25 seconds.' }
    if (-not $process.WaitForExit(15000)) {
        throw 'Nias Workshop did not close itself after the smoke-test run.'
    }
    if ($process.ExitCode -ne 0) {
        throw "Nias Workshop smoke test exited with code $($process.ExitCode)."
    }
    Write-Host 'Smoke test passed: main window opened and closed cleanly.'
}
finally {
    if ($process -and -not $process.HasExited) {
        $process.CloseMainWindow() | Out-Null
        if (-not $process.WaitForExit(5000)) { $process.Kill(); $process.WaitForExit(3000) | Out-Null }
    }
    Remove-Item -LiteralPath $tempDir -Recurse -Force -ErrorAction SilentlyContinue
}
