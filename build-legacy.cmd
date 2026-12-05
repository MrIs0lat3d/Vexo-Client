@echo off
setlocal
cd /d "%~dp0"
call scripts\select-java21.cmd || exit /b 1
where gradle >nul 2>nul || (echo Gradle 8.8 required. & exit /b 1)
call gradle "-Dorg.gradle.java.home=%JAVA_HOME%" -p client-fabric-1201 clean build --no-daemon || exit /b 1
if not exist "client-fabric-1201\build\libs\vexo-fabric-1201-0.6.0.jar" (echo Legacy HUD jar missing. & exit /b 1)
if not exist assets\client mkdir assets\client
copy /y "client-fabric-1201\build\libs\vexo-fabric-1201-0.6.0.jar" "assets\client\vexo-fabric-1.20.1.jar" || exit /b 1
echo Fabric 1.20.1 HUD preview bundled.
