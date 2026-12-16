$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root 'src'
$dist = Join-Path $root 'dist'
$buildDir = Join-Path $root 'build'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
New-Item -ItemType Directory -Force -Path $buildDir | Out-Null

$csc = 'C:\Program Files\dotnet\sdk\11.0.100\Roslyn\bincore\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = (Get-ChildItem 'C:\Program Files\dotnet\sdk' -Directory | Sort-Object Name -Descending | ForEach-Object {
        Join-Path $_.FullName 'Roslyn\bincore\csc.exe'
    } | Where-Object { Test-Path $_ } | Select-Object -First 1)
}
if (-not $csc) { throw 'Roslyn csc.exe not found. Install .NET SDK.' }

$refDir = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
if (-not (Test-Path $refDir)) { throw '.NET Framework 4.8 reference assemblies not found.' }

$cscArgs = New-Object System.Collections.Generic.List[string]
$cscArgs.Add('/nologo')
$cscArgs.Add('/target:winexe')
$cscArgs.Add('/platform:anycpu')
$cscArgs.Add('/langversion:latest')
$cscArgs.Add('/optimize+')
$cscArgs.Add('/nostdlib+')
$cscArgs.Add('/win32icon:' + (Join-Path $root 'assets\app.ico'))
$cscArgs.Add('/win32manifest:' + (Join-Path $src 'app.manifest'))
$cscArgs.Add('/out:' + (Join-Path $dist 'SteamStudio.exe'))
foreach ($name in @('mscorlib.dll','System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Management.dll','System.Web.Extensions.dll')) {
    $cscArgs.Add('/reference:' + (Join-Path $refDir $name))
}
Get-ChildItem $src -Filter *.cs | Sort-Object Name | ForEach-Object { $cscArgs.Add($_.FullName) }

& $csc $cscArgs.ToArray()
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE" }

$exe = Join-Path $dist 'SteamStudio.exe'
Write-Host "Built: $exe"
Get-Item $exe | Select-Object FullName, Length, LastWriteTime | Format-List