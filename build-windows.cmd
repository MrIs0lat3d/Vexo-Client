@echo off
setlocal
cd /d "%~dp0"
where java >nul 2>nul || (echo Install JDK 21 and add it to PATH. & exit /b 1)
where gradle >nul 2>nul || (echo Install Gradle 8.8 and add its bin folder to PATH. & exit /b 1)
where node >nul 2>nul || (echo Install Node.js 22 LTS. & exit /b 1)
where npm >nul 2>nul || (echo npm missing. & exit /b 1)
java -version
call gradle -p client clean build --no-daemon || exit /b 1
if not exist "client\build\libs\vexo-ingame-0.3.0.jar" (echo Remapped mod jar missing. & exit /b 1)
if not exist assets\client mkdir assets\client
copy /y "client\build\libs\vexo-ingame-0.3.0.jar" "assets\client\vexo-ingame-1.21.1.jar" || exit /b 1
call npm install --no-audit --no-fund || exit /b 1
call npm run check || exit /b 1
call npm test || exit /b 1
node scripts/icon.cjs || exit /b 1
set CSC_IDENTITY_AUTO_DISCOVERY=false
call npm run dist || exit /b 1
if not exist "dist\Vexo-Client-Setup-0.3.0.exe" (echo Installer missing. & exit /b 1)
echo Build complete: dist\Vexo-Client-Setup-0.3.0.exe
exit /b 0
