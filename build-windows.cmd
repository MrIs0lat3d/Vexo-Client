@echo off
setlocal
cd /d "%~dp0"
call scripts\select-java21.cmd || exit /b 1
where gradle >nul 2>nul || (echo Install Gradle 8.8 and add its bin folder to PATH. & exit /b 1)
where node >nul 2>nul || (echo Install Node.js 22 LTS. & exit /b 1)
where npm >nul 2>nul || (echo npm missing. & exit /b 1)
call gradle "-Dorg.gradle.java.home=%JAVA_HOME%" -p client clean build --no-daemon || exit /b 1
if not exist "client\build\libs\vexo-ingame-0.6.0.jar" (echo Remapped mod jar missing. & exit /b 1)
if not exist assets\client mkdir assets\client
copy /y "client\build\libs\vexo-ingame-0.6.0.jar" "assets\client\vexo-ingame-1.21.1.jar" || exit /b 1
if /i "%~1"=="--all" (
  call build-legacy.cmd || exit /b 1
  call build-forge.cmd || exit /b 1
)
if /i "%~1"=="--legacy" (
  call build-legacy.cmd || exit /b 1
)
if /i "%~1"=="--forge" (
  call build-forge.cmd || exit /b 1
)
call build-installer.cmd
exit /b %errorlevel%
