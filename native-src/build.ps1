$ErrorActionPreference = "Stop"

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $here "out"
New-Item -ItemType Directory -Force -Path $out | Out-Null

$candidates = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
$csc = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) {
    throw "Cannot find csc.exe. Install .NET Framework 4.8."
}

$sources = Get-ChildItem -LiteralPath $here -Filter *.cs |
    Sort-Object Name |
    ForEach-Object { $_.FullName }

$arguments = @(
    "/nologo",
    "/target:winexe",
    "/codepage:65001",
    "/optimize+",
    "/win32manifest:$here\app.manifest",
    "/win32icon:$here\app.ico",
    "/out:$out\DesktopPet.exe",
    "/r:System.Windows.Forms.dll",
    "/r:System.Drawing.dll",
    "/r:System.Web.Extensions.dll",
    "/r:System.Core.dll"
)

& $csc @arguments $sources
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$char = Join-Path (Split-Path -Parent $here) "bin\char.png"
if (Test-Path -LiteralPath $char) {
    Copy-Item -LiteralPath $char -Destination (Join-Path $out "char.png") -Force
}

Write-Host "Built: $out\DesktopPet.exe" -ForegroundColor Green
