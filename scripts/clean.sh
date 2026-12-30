#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
rm -rf "${ROOT}/artifacts" "${ROOT}/dist" "${ROOT}/TestResults"
find "${ROOT}" \( -name "bin" -o -name "obj" \) -type d -prune -exec rm -rf {} +
echo "Clean complete."
