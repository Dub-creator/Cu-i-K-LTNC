@echo off
cd /d "%~dp0"
dotnet build Group9_LTNC.sln
if errorlevel 1 goto end
start "" "NetCafe.WinForms\bin\Debug\net8.0-windows\NetCafe.WinForms.exe" --configure-db
:end
pause
