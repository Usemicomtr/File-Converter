#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
VERSION="1.0.0"

if ! command -v rpmbuild >/dev/null 2>&1; then
  echo "Error: rpmbuild not found. Install rpm-build first (e.g., sudo dnf install rpm-build)." >&2
  exit 1
fi

"${ROOT}/scripts/build-linux.sh" x64

RPM_TOP="${ROOT}/artifacts/rpmbuild"
rm -rf "${RPM_TOP}"
mkdir -p "${RPM_TOP}"/{BUILD,RPMS,SOURCES,SPECS,SRPMS}

cp "${ROOT}/installer/linux/usemi-file-converter.spec" "${RPM_TOP}/SPECS/"
mkdir -p "${RPM_TOP}/SOURCES/usemi-file-converter-${VERSION}"
cp -r "${ROOT}/artifacts/linux-x64/." "${RPM_TOP}/SOURCES/usemi-file-converter-${VERSION}/"
cp "${ROOT}/installer/linux/usemi-file-converter.desktop" "${RPM_TOP}/SOURCES/usemi-file-converter-${VERSION}/"

tar -czf "${RPM_TOP}/SOURCES/usemi-file-converter-${VERSION}.tar.gz" -C "${RPM_TOP}/SOURCES" "usemi-file-converter-${VERSION}"

rpmbuild --define "_topdir ${RPM_TOP}" -ba "${RPM_TOP}/SPECS/usemi-file-converter.spec"
cp "${RPM_TOP}/RPMS/x86_64/"*.rpm "${ROOT}/artifacts/"
echo "==> RPM package copied to ${ROOT}/artifacts/"
