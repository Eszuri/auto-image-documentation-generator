#!/usr/bin/env bash
set -e

echo "[4/4] Mengompilasi Installer Inno Setup (.iss)..."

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
echo "[SUKSES] File installer setup_output/DokumentasiGambarGenerator-v1.0.1-Setup.exe berhasil dibuat."
