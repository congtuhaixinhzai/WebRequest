@echo off
setlocal
title BUILD AZURE APP SERVICE PACKAGE
cd /d "%~dp0"

where dotnet >nul 2>&1
if errorlevel 1 (
    echo Khong tim thay .NET 10 SDK.
    pause
    exit /b 1
)

if exist "publish" rmdir /s /q "publish"
if exist "bin" rmdir /s /q "bin"
if exist "obj" rmdir /s /q "obj"

dotnet restore
if errorlevel 1 goto :error

dotnet publish ^
  APP_BEAUTY_AUTH_SERVER.csproj ^
  -c Release ^
  -o "%~dp0publish" ^
  --no-restore

if errorlevel 1 goto :error

echo.
echo BUILD THANH CONG: %~dp0publish
pause
exit /b 0

:error
echo.
echo BUILD THAT BAI.
pause
exit /b 1
