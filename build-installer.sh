#!/usr/bin/env bash

set -e

echo "========================================================"
echo "🚀 Memulai Proses Build, Publish & Kompilasi Installer"
echo "========================================================"

echo ""
echo "[1/4] 📦 Mengembalikan Dependensi (.NET Restore)..."
dotnet restore AutoDocxGenerator.csproj -r win-x64

echo ""
echo "[2/4] ⚙️ Membangun Proyek (Release Build)..."
dotnet build AutoDocxGenerator.csproj -c Release -r win-x64 --no-restore

echo ""
echo "[3/4] 🚀 Menerbitkan Biner (.NET Publish)..."
dotnet publish AutoDocxGenerator.csproj -c Release -r win-x64 --no-restore --self-contained false -o ./publish

echo ""
echo "[4/4] 🏗️ Mengompilasi Installer Inno Setup (.iss)..."

ISCC_CMD=""
if [ -f "/c/Program Files (x86)/Inno Setup 6/ISCC.exe" ]; then
    ISCC_CMD="/c/Program Files (x86)/Inno Setup 6/ISCC.exe"
elif [ -f "/c/Program Files/Inno Setup 6/ISCC.exe" ]; then
    ISCC_CMD="/c/Program Files/Inno Setup 6/ISCC.exe"
elif command -v iscc &> /dev/null; then
    ISCC_CMD="iscc"
elif command -v ISCC.exe &> /dev/null; then
    ISCC_CMD="ISCC.exe"
else
    echo "❌ Inno Setup Compiler (ISCC.exe) tidak ditemukan!"
    echo "Silakan instal Inno Setup dari https://jrsoftware.org/isdl.php"
    exit 1
fi

"$ISCC_CMD" installer.iss

echo ""
echo "========================================================"
echo "✨ BERHASIL! File Setup Installer resmi telah dibuat:"
echo "📁 setup_output/DokumentasiGambarGenerator-v1.0.0-Setup.exe"
echo "========================================================"
