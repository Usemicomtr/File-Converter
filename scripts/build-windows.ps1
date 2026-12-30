$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $PSScriptRoot
$Solution = Join-Path $Root "UsemiFileConverter.sln"
$AppOut = Join-Path $Root "artifacts\windows-x64"
$CliOut = Join-Path $Root "artifacts\windows-x64"
$PortableZip = Join-Path $Root "artifacts\UsemiFileConverter-1.0.0-win-x64-portable.zip"

Write-Host "==> Checking .NET SDK..." -ForegroundColor Cyan
dotnet --version

Write-Host "==> Restoring & building solution..." -ForegroundColor Cyan
dotnet restore $Solution
dotnet build $Solution -c Release --no-restore

Write-Host "==> Publishing Windows x64 GUI (self-contained)..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $AppOut | Out-Null
dotnet publish (Join-Path $Root "src\Usemi.FileConverter.App\Usemi.FileConverter.App.csproj") `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o $AppOut

Write-Host "==> Publishing Windows x64 CLI (self-contained)..." -ForegroundColor Cyan
dotnet publish (Join-Path $Root "src\Usemi.FileConverter.CLI\Usemi.FileConverter.CLI.csproj") `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -o $CliOut

Write-Host "==> Creating portable ZIP..." -ForegroundColor Cyan
if (Test-Path $PortableZip) { Remove-Item $PortableZip -Force }
Compress-Archive -Path "$AppOut\*" -DestinationPath $PortableZip

Write-Host "==> Done! Outputs in: $AppOut" -ForegroundColor Green
