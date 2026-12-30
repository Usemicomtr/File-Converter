#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
VERSION="1.0.0"
ARCH="${1:-amd64}"

case "${ARCH}" in
  amd64|x64) DOTNET_ARCH="x64"; DEB_ARCH="amd64" ;;
  arm64|aarch64) DOTNET_ARCH="arm64"; DEB_ARCH="arm64" ;;
  *) echo "Unsupported arch: ${ARCH}" >&2; exit 1 ;;
esac

if ! command -v dpkg-deb >/dev/null 2>&1; then
  echo "Error: dpkg-deb not found. Install dpkg first." >&2
  exit 1
fi

"${ROOT}/scripts/build-linux.sh" "${DOTNET_ARCH}"

PKG_ROOT="${ROOT}/artifacts/deb-root-${DEB_ARCH}"
rm -rf "${PKG_ROOT}"
mkdir -p "${PKG_ROOT}/DEBIAN"
mkdir -p "${PKG_ROOT}/opt/usemi-file-converter"
mkdir -p "${PKG_ROOT}/usr/bin"
mkdir -p "${PKG_ROOT}/usr/share/applications"

cp -r "${ROOT}/artifacts/linux-${DOTNET_ARCH}/." "${PKG_ROOT}/opt/usemi-file-converter/"
ln -s /opt/usemi-file-converter/UsemiFileConverter "${PKG_ROOT}/usr/bin/usemi-file-converter"
ln -s /opt/usemi-file-converter/usemi-converter "${PKG_ROOT}/usr/bin/usemi-converter"
cp "${ROOT}/installer/linux/usemi-file-converter.desktop" "${PKG_ROOT}/usr/share/applications/"

cat > "${PKG_ROOT}/DEBIAN/control" <<EOF
Package: usemi-file-converter
Version: ${VERSION}
Section: video
Priority: optional
Architecture: ${DEB_ARCH}
Maintainer: Usemi <support@usemi.example>
Depends: libc6, libgcc-s1, libstdc++6, libx11-6, libice6, libsm6, libfontconfig1, libxrandr2, libxi6
Recommends: ffmpeg
Description: Lightweight cross-platform media converter built with C# and Avalonia UI.
 Usemi File Converter supports video, audio, and image conversion using FFmpeg.
EOF

OUT_DEB="${ROOT}/artifacts/usemi-file-converter_${VERSION}_${DEB_ARCH}.deb"
dpkg-deb --build --root-owner-group "${PKG_ROOT}" "${OUT_DEB}"
rm -rf "${PKG_ROOT}"
echo "==> Created DEB package: ${OUT_DEB}"
