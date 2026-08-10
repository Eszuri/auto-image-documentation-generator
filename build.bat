@echo off
echo [2/4] Membangun Proyek (Release Build)...
dotnet build -c Release
if %errorlevel% neq 0 (
    echo [ERROR] Gagal melakukan dotnet build!
    exit /b %errorlevel%
)
echo [SUKSES] Dotnet build selesai.
