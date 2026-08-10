@echo off
setlocal enabledelayedexpansion

echo [4/4] Mengompilasi Installer Inno Setup (.iss)...
set "ISCC_PATH=C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
if exist "!ISCC_PATH!" goto HAVE_ISCC

set "ISCC_PATH=C:\Program Files\Inno Setup 6\ISCC.exe"
if exist "!ISCC_PATH!" goto HAVE_ISCC

where iscc >nul 2>nul
if %errorlevel% equ 0 (
    set "ISCC_PATH=iscc"
    goto HAVE_ISCC
)

echo [ERROR] Inno Setup Compiler ISCC.exe tidak ditemukan!
echo Silakan instal Inno Setup dari https://jrsoftware.org/isdl.php
exit /b 1

:HAVE_ISCC
"!ISCC_PATH!" installer.iss
if %errorlevel% neq 0 (
    echo [ERROR] Gagal mengompilasi installer.iss!
    exit /b %errorlevel%
)

echo [SUKSES] File installer setup_output\DokumentasiGambarGenerator-v1.0.0-Setup.exe berhasil dibuat.
