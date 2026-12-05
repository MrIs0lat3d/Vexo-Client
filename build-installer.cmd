@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul || (echo Install the .NET 8 SDK for Windows x64. & exit /b 1)
if not exist "assets\client\vexo-ingame-1.21.1.jar" (echo Bundled Fabric module missing. Run build-windows.cmd first. & exit /b 1)
set "ISCC="
for /f "delims=" %%I in ('where ISCC.exe 2^>nul') do if not defined ISCC set "ISCC=%%I"
if not defined ISCC if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not defined ISCC (echo Install Inno Setup 6 from jrsoftware.org before packaging. & exit /b 1)
if exist "dist\publish" rmdir /s /q "dist\publish"
if exist "dist\publish" (echo Cannot clear publish output. Close Vexo and retry. & exit /b 1)
dotnet publish "launcher\Vexo.Client.csproj" -c Release -r win-x64 --self-contained true -o "dist\publish" || exit /b 1
if not exist "dist\publish\Vexo Client.exe" (echo Native executable missing. & exit /b 1)
if exist "dist\Vexo-Client-Setup-0.7.0.exe" del /q "dist\Vexo-Client-Setup-0.7.0.exe"
"%ISCC%" "installer\Vexo.iss" || exit /b 1
if not exist "dist\Vexo-Client-Setup-0.7.0.exe" (echo Installer missing. & exit /b 1)
echo Build complete: dist\Vexo-Client-Setup-0.7.0.exe
echo Publish that EXE in a stable GitHub Release tagged v0.7.0.
exit /b 0
