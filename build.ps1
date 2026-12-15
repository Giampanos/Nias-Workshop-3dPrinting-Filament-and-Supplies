param(
    [switch]$NoDesktopCopy
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dist = Join-Path $root 'dist'
if (-not (Test-Path $dist)) { New-Item -ItemType Directory -Force -Path $dist | Out-Null }
$out = Join-Path $dist 'NiasWorkshop.exe'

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
    ('/out:"' + $out + '"')
) + $references + $sources

Write-Host 'Compiling Nias Workshop for .NET Framework 4.8...'
& $csc $args
if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }
Write-Host ("Built {0} ({1:N0} bytes)" -f $out, (Get-Item $out).Length)

if (-not $NoDesktopCopy) {
    $desktop = [Environment]::GetFolderPath('Desktop')
    if ($desktop) {
        $desktopExe = Join-Path $desktop 'NiasWorkshop.exe'
        Copy-Item -LiteralPath $out -Destination $desktopExe -Force
        Write-Host "Copied to $desktopExe"
    }
}
