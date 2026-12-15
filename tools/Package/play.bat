@echo off
setlocal
set "PACKAGE_ROOT=%~dp0"
if "%PACKAGE_ROOT:~-1%"=="\" set "PACKAGE_ROOT=%PACKAGE_ROOT:~0,-1%"

if "%~1"=="--help" (
    echo Usage: play.bat [--port 4174] [--bind 127.0.0.1] [--data-dir PATH] [--no-marvelcdb]
    echo Default: local-only on http://127.0.0.1:4174/?ui=v2
    echo Use --bind 0.0.0.0 to allow LAN access from other devices.
    echo Saves: %%MC_DATA_DIR%% or %%LOCALAPPDATA%%\champions-offline
    exit /b 0
)

if not defined PORT set "PORT=4174"
if not defined MC_BIND set "MC_BIND=127.0.0.1"
if not defined MC_DATA_DIR set "MC_DATA_DIR=%LOCALAPPDATA%\champions-offline"

set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "DOTNET_EnableDiagnostics=0"
set "ASPNETCORE_ENVIRONMENT=Production"

set "CLIENT_ARGS="
if exist "%PACKAGE_ROOT%\.local\rebuilt-client\build.json" set "CLIENT_ARGS=--rebuilt-client"

echo Marvel Champions: Offline Edition
echo Opening http://127.0.0.1:%PORT%/?ui=v2  (stop with Ctrl-C)
start "" "http://127.0.0.1:%PORT%/?ui=v2"
"%PACKAGE_ROOT%\app\Host.exe" --root "%PACKAGE_ROOT%" --play --port "%PORT%" --bind "%MC_BIND%" --data-dir "%MC_DATA_DIR%" %CLIENT_ARGS% %*
