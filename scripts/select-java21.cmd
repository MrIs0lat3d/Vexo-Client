@echo off
rem Called from build scripts which already use SETLOCAL.
setlocal DisableDelayedExpansion
set "_JAVA_OPTIONS="
set "JAVA_TOOL_OPTIONS="
set "JDK_JAVA_OPTIONS="
set "JAVA_OPTS="
set "GRADLE_OPTS="
set "VEXO_SELECTED_JAVA="
if defined VEXO_JAVA_HOME (
    call :candidate "%VEXO_JAVA_HOME%"
    if not defined VEXO_SELECTED_JAVA (
        echo VEXO_JAVA_HOME must point to a JDK 21 installation.
        exit /b 1
    )
)
if defined JAVA_HOME call :candidate "%JAVA_HOME%"
for /f "delims=" %%J in ('where java.exe 2^>nul') do call :candidate "%%~dpJ.."
for /d %%D in ("%ProgramFiles%\Eclipse Adoptium\jdk-21*" "%ProgramFiles%\Amazon Corretto\jdk21*" "%ProgramFiles%\Amazon Corretto\jdk-21*" "%ProgramFiles%\Java\jdk-21*" "%ProgramFiles%\Microsoft\jdk-21*") do call :candidate "%%~fD"
if not defined VEXO_SELECTED_JAVA (
    echo JDK 21 not found. Set VEXO_JAVA_HOME to the installed JDK 21 folder.
    exit /b 1
)
endlocal & set "JAVA_HOME=%VEXO_SELECTED_JAVA%" & set "PATH=%VEXO_SELECTED_JAVA%\bin;%PATH%" & set "_JAVA_OPTIONS=" & set "JAVA_TOOL_OPTIONS=" & set "JDK_JAVA_OPTIONS=" & set "JAVA_OPTS=" & set "GRADLE_OPTS="
echo Using build JDK: "%JAVA_HOME%"
"%JAVA_HOME%\bin\java.exe" -version
exit /b %errorlevel%

:candidate
if defined VEXO_SELECTED_JAVA exit /b 0
for %%D in ("%~1") do set "CANDIDATE=%%~fD"
if not exist "%CANDIDATE%\bin\java.exe" exit /b 0
if not exist "%CANDIDATE%\bin\javac.exe" exit /b 0
"%CANDIDATE%\bin\javac.exe" -version 2>&1 | findstr /b /c:"javac 21." >nul
if errorlevel 1 exit /b 0
set "VEXO_SELECTED_JAVA=%CANDIDATE%"
exit /b 0
