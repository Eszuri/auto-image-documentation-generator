#!/usr/bin/env bash
set -e
echo "[2/4] Membangun Proyek (Release Build)..."
dotnet build -c Release
echo "[SUKSES] Dotnet build selesai."
