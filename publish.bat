@echo off
echo [3/4] Menerbitkan Biner (.NET Publish Multi-File)...
dotnet publish AutoDocxGenerator.csproj -c Release -r win-x64 --no-restore --self-contained false -o ./publish
if %errorlevel% neq 0 (
    echo [ERROR] Gagal melakukan dotnet publish!
    exit /b %errorlevel%
)
echo [SUKSES] Dotnet publish multi-file selesai di folder ./publish.
