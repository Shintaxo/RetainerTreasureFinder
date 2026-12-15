#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
: "${DALAMUD_HOME:?Set DALAMUD_HOME to official API15 reference DLL directory}"
dotnet build RetainerTreasureFinder -c Release --disable-build-servers --nologo
dotnet run --project Tests -c Release --disable-build-servers
python3 tools/verify-package.py
python3 tools/verify-ui.py
