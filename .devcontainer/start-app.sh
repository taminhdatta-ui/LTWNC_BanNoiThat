#!/usr/bin/env bash
set -euo pipefail

cd /workspace

if pgrep -f "Website_BánNộiThất" >/dev/null 2>&1; then
  echo "Furniturio app is already running."
  exit 0
fi

for i in $(seq 1 30); do
  if (echo >/dev/tcp/db/1433) >/dev/null 2>&1; then
    break
  fi
  sleep 1
done

echo "Starting Furniturio on http://0.0.0.0:5196 ..."
setsid dotnet run --project "Webisite_BánNộiThất/Website_BánNộiThất.csproj" --no-launch-profile --urls "http://0.0.0.0:5196" </dev/null >/tmp/furniturio.log 2>&1 &
