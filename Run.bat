@echo off
cd /d "%~dp0"
dotnet run --project src\StudentManagementSystem.WinForms -c Release
pause
