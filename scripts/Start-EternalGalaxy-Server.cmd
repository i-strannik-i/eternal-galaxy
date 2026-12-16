@echo off
setlocal
pushd "%~dp0"
if not defined EG_LAN_LISTEN set "EG_LAN_LISTEN=auto"
"%~dp0EternalGalaxy.Server.exe" "--Lan:Listen=%EG_LAN_LISTEN%"
if errorlevel 1 pause
popd
