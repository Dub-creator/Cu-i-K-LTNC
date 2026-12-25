@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0KIEM_THU_TU_DONG.ps1"
if errorlevel 1 echo KIEM THU THAT BAI - Xem ket qua hoac loi build.
pause
