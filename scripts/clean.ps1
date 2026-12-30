$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot

@("artifacts", "dist", "TestResults") | ForEach-Object {
  $p = Join-Path $Root $_
  if (Test-Path $p) { Remove-Item -Recurse -Force $p }
}

Get-ChildItem -Path $Root -Include bin, obj -Recurse -Directory | Remove-Item -Recurse -Force
Write-Host "Clean complete." -ForegroundColor Green
