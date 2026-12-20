@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo [1/3] Kiem tra .NET SDK
where dotnet >nul 2>&1
if errorlevel 1 (
  echo Chua tim thay .NET SDK. Hay cai .NET 8 SDK, hoac mo .sln bang Visual Studio 2022.
  pause
  exit /b 1
)
dotnet --list-sdks
echo [2/3] Restore + Build
call dotnet restore "QuanLyCuaHangDienThoai.sln"
if errorlevel 1 (
 echo Restore that bai. Kiem tra Internet/NuGet, chup man hinh loi.
 pause
 exit /b 1
)
call dotnet build "QuanLyCuaHangDienThoai.sln" -c Debug --no-restore
if errorlevel 1 (
 echo Build that bai. Hay xem loi phia tren.
 pause
 exit /b 1
)
echo [3/3] Chay ung dung
call dotnet run --project "View\QuanLyCuaHangDienThoai.View.csproj" -c Debug --no-build
if errorlevel 1 pause
