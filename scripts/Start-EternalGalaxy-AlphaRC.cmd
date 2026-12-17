@echo off
setlocal
pushd "%~dp0"
if not defined EG_LAN_LISTEN set "EG_LAN_LISTEN=auto"
if not defined EG_ALPHA_RC_DATA set "EG_ALPHA_RC_DATA=%LOCALAPPDATA%\EternalGalaxy\AlphaRcServer"
"%~dp0EternalGalaxy.Server.exe" "--Lan:Listen=%EG_LAN_LISTEN%" --Lan:Port=48271 --Lan:EmulatorPort=48279 --Lan:CodePagePort=48277 --Lan:DiscoveryPort=48278 "--Lan:DataPath=%EG_ALPHA_RC_DATA%" --NewEdenIndustryProfile=kern-alpha-rc
set "rc=%ERRORLEVEL%"
popd
exit /b %rc%
