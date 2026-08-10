#!/usr/bin/env bash
set -e
echo "[3/4] Menerbitkan Biner (.NET Publish Multi-File)..."
dotnet publish AutoDocxGenerator.csproj -c Release -r win-x64 --no-restore --self-contained false -o ./publish
echo "[SUKSES] Dotnet publish multi-file selesai di folder ./publish."
