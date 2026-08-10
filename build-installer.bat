@echo off
setlocal enabledelayedexpansion

echo ========================================================
echo Memulai Proses Build, Publish dan Kompilasi Installer
echo ========================================================

echo.
echo [1/4] Mengembalikan Dependensi (.NET Restore)...
dotnet restore AutoDocxGenerator.csproj -r win-x64
if %errorlevel% neq 0 (
    echo [ERROR] Gagal melakukan dotnet restore!
    exit /b %errorlevel%
)

echo.
echo [2/4] Membangun Proyek (Release Build)...
dotnet build AutoDocxGenerator.csproj -c Release -r win-x64 --no-restore
if %errorlevel% neq 0 (
    echo [ERROR] Gagal melakukan dotnet build!
    exit /b %errorlevel%
)

echo.
echo [3/4] Menerbitkan Biner (.NET Publish)...
dotnet publish AutoDocxGenerator.csproj -c Release -r win-x64 --no-restore --self-contained false -o ./publish
if %errorlevel% neq 0 (
    echo [ERROR] Gagal melakukan dotnet publish!
    exit /b %errorlevel%
)

echo.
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

echo.
echo ========================================================
echo BERHASIL! File Setup Installer resmi telah dibuat:
echo setup_output\DokumentasiGambarGenerator-v1.0.0-Setup.exe
echo ========================================================
