#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
ARCH="${1:-x64}"
RID="linux-${ARCH}"
OUT="${ROOT}/artifacts/${RID}"

echo "==> Checking .NET SDK..."
dotnet --version

echo "==> Restoring solution..."
dotnet restore "${ROOT}/UsemiFileConverter.sln"

echo "==> Building solution..."
dotnet build "${ROOT}/UsemiFileConverter.sln" -c Release --no-restore

echo "==> Publishing GUI (${RID})..."
mkdir -p "${OUT}"
dotnet publish "${ROOT}/src/Usemi.FileConverter.App/Usemi.FileConverter.App.csproj" \
  -c Release \
  -r "${RID}" \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o "${OUT}"

echo "==> Publishing CLI (${RID})..."
dotnet publish "${ROOT}/src/Usemi.FileConverter.CLI/Usemi.FileConverter.CLI.csproj" \
  -c Release \
  -r "${RID}" \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o "${OUT}"

chmod +x "${OUT}/UsemiFileConverter" "${OUT}/usemi-converter"
echo "==> Done! Outputs in: ${OUT}"
