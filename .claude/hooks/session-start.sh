#!/bin/bash
set -euo pipefail

if [ "${CLAUDE_CODE_REMOTE:-}" != "true" ]; then
  exit 0
fi

cd "${CLAUDE_PROJECT_DIR:-.}"

# .NET SDK 10 (Fable needs it)
if ! command -v dotnet >/dev/null 2>&1 || ! dotnet --list-sdks 2>/dev/null | grep -q "^10\."; then
  echo "session-start: installing .NET SDK 10..." >&2
  apt-get update >/dev/null 2>&1 || true
  apt-get install -y --no-install-recommends dotnet-sdk-10.0 >/dev/null 2>&1
fi

# Fable tool (pinned in .config/dotnet-tools.json)
if ! dotnet tool list 2>/dev/null | grep -q "fable"; then
  dotnet tool restore
fi

# npm
hashes=node_modules/.session-start.sha256
if ! sha256sum --check --status "$hashes" 2>/dev/null; then
  rm -f "$hashes"
  npm install
  sha256sum .claude/hooks/session-start.sh package.json package-lock.json > "$hashes" || rm -f "$hashes"
fi

# Python: pyarrow (NFL EPA build script)
pyhashes="$(python3 -I -c 'import sysconfig; print(sysconfig.get_path("purelib"))')/.session-start-tonight.sha256"
if ! sha256sum --check --status "$pyhashes" 2>/dev/null; then
  rm -f "$pyhashes"
  python3 -m pip install pyarrow --quiet
  sha256sum .claude/hooks/session-start.sh > "$pyhashes" || rm -f "$pyhashes"
fi
