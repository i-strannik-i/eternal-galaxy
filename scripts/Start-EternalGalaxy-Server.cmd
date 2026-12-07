@echo off
setlocal
pushd "%~dp0"
"%~dp0EternalGalaxy.Server.exe" --Lan:Listen=auto --Lan:OpenCodePage=true
if errorlevel 1 pause
popd
