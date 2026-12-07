@echo off
setlocal
pushd "%~dp0"
"%~dp0EternalGalaxy.Server.exe" --Lan:Listen=auto
if errorlevel 1 pause
popd
