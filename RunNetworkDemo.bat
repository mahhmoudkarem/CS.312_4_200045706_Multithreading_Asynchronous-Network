@echo off
rem Builds the solution once, then starts the server and two student clients.
cd /d "%~dp0"
dotnet build StudentManagementSystem.sln -c Release
if errorlevel 1 (
  echo Build failed.
  pause
  exit /b 1
)
start "Server" dotnet run --no-build -c Release --project src\StudentManagementSystem.Server
timeout /t 8 /nobreak >nul
start "Client 1" dotnet run --no-build -c Release --project src\StudentManagementSystem.Client
start "Client 2" dotnet run --no-build -c Release --project src\StudentManagementSystem.Client
