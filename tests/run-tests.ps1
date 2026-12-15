$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$bin = Join-Path $PSScriptRoot 'bin'
if (-not (Test-Path $bin)) { New-Item -ItemType Directory -Force -Path $bin | Out-Null }
$out = Join-Path $bin 'NiasWorkshop.Tests.exe'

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

if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out -Force }
$sources = @(Get-ChildItem -Path $root -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName })
$compilerArgs = @(
    '/nologo',
    '/target:exe',
    '/platform:anycpu',
    '/langversion:latest',
    '/nullable:enable',
    '/main:NiasWorkshop.Tests.TestProgram',
    ('/out:"' + $out + '"')
) + $references + $sources + @(
    (Join-Path $PSScriptRoot 'NiasWorkshop.Tests.cs')
)

Write-Host 'Compiling Nias Workshop tests...'
& $csc $compilerArgs
if ($LASTEXITCODE -ne 0) { throw "Test compilation failed with exit code $LASTEXITCODE" }

& $out
$testExit = $LASTEXITCODE
if ($testExit -ne 0) { throw "Tests failed with exit code $testExit" }
Remove-Item -LiteralPath $out -Force -ErrorAction SilentlyContinue
Write-Host 'All tests passed.'
