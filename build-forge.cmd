@echo off
setlocal
cd /d "%~dp0"
where gradle >nul 2>nul || (echo Gradle 8.8 required. & exit /b 1)
call gradle -p client-forge clean build --no-daemon || exit /b 1
if not exist "client-forge\build\libs\vexo-forge-0.6.0.jar" (echo Forge jar missing. & exit /b 1)
if not exist assets\client mkdir assets\client
copy /y "client-forge\build\libs\vexo-forge-0.6.0.jar" "assets\client\vexo-forge-1.21.1.jar" || exit /b 1
echo Forge HUD preview bundled. Run build-installer.cmd to package.
