@echo off
setlocal
cd /d "%~dp0"
if not exist "assets\client\vexo-ingame-1.21.1.jar" (echo Bundled Minecraft module missing. Run build-windows.cmd first. & exit /b 1)
where npm >nul 2>nul || (echo Install Node.js LTS first. & exit /b 1)
call npm install --no-audit --no-fund || exit /b 1
call npm run check || exit /b 1
call npm run check:deps || exit /b 1
call npm test || exit /b 1
node scripts/icon.cjs || exit /b 1
set CSC_IDENTITY_AUTO_DISCOVERY=false
call npm run dist || exit /b 1
if not exist "dist\Vexo-Client-Setup-0.4.0.exe" (echo Installer missing. & exit /b 1)
if not exist "dist\latest.yml" (echo Installer created but update manifest missing. Check publish configuration. & exit /b 1)
echo Build complete: dist\Vexo-Client-Setup-0.4.0.exe
echo Upload the EXE, blockmap and latest.yml to a public GitHub release.
exit /b 0
