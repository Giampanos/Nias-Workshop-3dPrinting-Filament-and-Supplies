param(
    [switch]$NoDesktopCopy,
    [switch]$Force,
    [string]$SignCertPath = $env:NIAS_SIGN_CERT,
    [string]$SignCertPassword = $env:NIAS_SIGN_PASSWORD,
    [string]$TimestampUrl = 'http://timestamp.digicert.com'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dist = Join-Path $root 'dist'
if (-not (Test-Path $dist)) { New-Item -ItemType Directory -Force -Path $dist | Out-Null }
$exeName = 'Nias Workshop 3dPrinting Filament and Supplies.exe'
$out = Join-Path $dist $exeName

function Test-HasInventoryStreams {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $false }
    foreach ($stream in @('NiasInventoryA', 'NiasInventoryB')) {
        try {
            $streamItem = Get-Item -LiteralPath $Path -Stream $stream -ErrorAction Stop
            if ($streamItem.Length -gt 0) { return $true }
        }
        catch {
        }
    }
    return $false
}

if (Test-HasInventoryStreams -Path $out) {
    if (-not $Force) {
        throw "Refusing to overwrite $out because it contains embedded inventory streams (NiasInventoryA/B). Move or back up that inventory-bearing EXE first, or pass -Force to overwrite it anyway."
    }
    Write-Warning "Overwriting $out even though it contains embedded inventory streams (-Force)."
}

$desktopExe = $null
if (-not $NoDesktopCopy) {
    $desktop = [Environment]::GetFolderPath('Desktop')
    if ($desktop) {
        $desktopExe = Join-Path $desktop $exeName
        if (Test-HasInventoryStreams -Path $desktopExe) {
            if (-not $Force) {
                throw "Refusing to overwrite $desktopExe because it contains embedded inventory streams (NiasInventoryA/B). Move or back up that inventory-bearing EXE first, or pass -Force to overwrite it anyway."
            }
            Write-Warning "Overwriting $desktopExe even though it contains embedded inventory streams (-Force)."
        }
    }
}

# Roslyn compiler from Visual Studio Build Tools (C# 5 csc.exe cannot compile this source).
$cscCandidates = @(
    'C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe',
    'C:\Program Files\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe',
    'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe',
    'C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\Roslyn\csc.exe',
    'C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\Roslyn\csc.exe'
)
$csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
        if ($found -and (Test-Path $found)) { $csc = $found }
    }
}
if (-not $csc) { throw 'Roslyn csc.exe was not found. Install Visual Studio Build Tools 2022.' }

$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$references = @(
    'mscorlib.dll',
    'System.dll',
    'System.Core.dll',
    'System.Drawing.dll',
    'System.Runtime.Serialization.dll',
    'System.Web.Extensions.dll',
    'System.Windows.Forms.dll',
    'System.Xml.dll'
) | ForEach-Object { '/reference:"' + (Join-Path $fw $_) + '"' }

$sources = @(Get-ChildItem -Path $root -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName })
$args = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/langversion:latest',
    '/nullable:enable',
    '/optimize+',
    '/warn:4',
    ('/win32manifest:"' + (Join-Path $root 'app.manifest') + '"'),
    ('/win32icon:"' + (Join-Path $root 'assets\filament.ico') + '"'),
    ('/resource:"' + (Join-Path $root 'assets\filament.ico') + '",NiasWorkshop.filament.ico'),
    ('/resource:"' + (Join-Path $root 'assets\brand-mark.png') + '",NiasWorkshop.brand-mark.png'),
    ('/out:"' + $out + '"')
) + $references + $sources

Write-Host 'Compiling Nias Workshop for .NET Framework 4.8...'
& $csc $args
if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }
Write-Host ("Built {0} ({1:N0} bytes)" -f $out, (Get-Item $out).Length)

if ($SignCertPath) {
    if (-not (Test-Path -LiteralPath $SignCertPath)) { throw "Signing certificate not found: $SignCertPath" }
    $signtool = $null
    $command = Get-Command signtool.exe -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($command) { $signtool = $command.Source }
    if (-not $signtool) {
        $kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
        if (Test-Path $kits) {
            $signtool = Get-ChildItem -Path $kits -Filter signtool.exe -Recurse -ErrorAction SilentlyContinue |
                Where-Object { $_.FullName -match '\\x64\\' } |
                Sort-Object FullName -Descending |
                Select-Object -First 1 -ExpandProperty FullName
        }
    }
    if (-not $signtool) { throw 'Code signing was requested but signtool.exe was not found. Install the Windows SDK.' }
    $signArgs = @('sign', '/fd', 'SHA256', '/f', $SignCertPath, '/tr', $TimestampUrl, '/td', 'SHA256')
    if ($SignCertPassword) { $signArgs += @('/p', $SignCertPassword) }
    $signArgs += $out
    & $signtool @signArgs
    if ($LASTEXITCODE -ne 0) { throw "Code signing failed with exit code $LASTEXITCODE" }
    Write-Host 'Signed EXE with Authenticode certificate.'
}

$hash = (Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash
$hashFile = "$out.sha256"
Set-Content -LiteralPath $hashFile -Value ($hash + '  ' + $exeName) -Encoding ASCII
Write-Host "SHA-256: $hash"
Write-Host "Checksum written to $hashFile"

if (-not $NoDesktopCopy -and $desktopExe) {
    Copy-Item -LiteralPath $out -Destination $desktopExe -Force
    Write-Host "Copied to $desktopExe"
}
