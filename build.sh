#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")"
dotnet run --project Tests -c Release
dotnet publish Client -c Release -o out/web
dotnet publish Windows -c Release -r win-x64 --self-contained true -o out/windows
python3 Android/package.py
