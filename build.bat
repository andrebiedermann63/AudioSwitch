@echo off
setlocal EnableDelayedExpansion
cd /d "%~dp0"

rem ============================================================
rem  AudioSwitch bauen. Symbol der EXE: Datei im Ordner Icons.
rem ============================================================
set "EXE_ICON=Icons\AudioSwitch.ico"

rem --- Sprache der Meldungen: Deutsch, wenn Windows auf Deutsch eingestellt ist ---
set "DE="
for /f "tokens=3" %%L in ('reg query "HKCU\Control Panel\International" /v LocaleName 2^>nul ^| find "LocaleName"') do set "LOC=%%L"
if /i "!LOC:~0,2!"=="de" set "DE=1"

rem --- Liegt die Datei am richtigen Ort? (Projektordner mit src\, nicht im Ordner App) ---
for %%D in ("%CD%") do set "HERE=%%~nxD"
if /i "!HERE!"=="App" goto wrongplace
if not exist "src\Program.cs" goto wrongplace

rem --- C#-Compiler des .NET Framework suchen (ist bei Windows 10/11 dabei) ---
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    if defined DE (echo FEHLER: csc.exe nicht gefunden. Das .NET Framework 4.8 fehlt.) else (echo ERROR: csc.exe not found. .NET Framework 4.8 is missing.)
    pause
    exit /b 1
)

if not exist "App" mkdir "App"

rem --- laufende Instanz beenden, sonst ist die EXE gesperrt ---
taskkill /im AudioSwitch.exe /f >nul 2>&1
timeout /t 1 /nobreak >nul

set "ICON="
if exist "%EXE_ICON%" set "ICON=/win32icon:%EXE_ICON%"

if defined DE (echo Kompiliere AudioSwitch ...) else (echo Compiling AudioSwitch ...)
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 %ICON% /win32manifest:src\app.manifest ^
    /out:"App\AudioSwitch.exe" ^
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
    src\*.cs

if errorlevel 1 (
    echo.
    if defined DE (echo *** Build fehlgeschlagen ***) else (echo *** Build failed ***)
    pause
    exit /b 1
)

rem --- Hat Windows Defender die neue EXE gleich wieder entfernt? ---
timeout /t 2 /nobreak >nul
if not exist "App\AudioSwitch.exe" (
    echo.
    if defined DE (
        echo *** App\AudioSwitch.exe fehlt nach dem Bauen. ***
        echo Vermutlich hat Windows Defender sie als Bedrohung entfernt.
        echo Siehe INSTALL-DE.md, Abschnitt "Windows Defender".
    ) else (
        echo *** App\AudioSwitch.exe is missing after the build. ***
        echo Windows Defender has probably removed it as a threat.
        echo See INSTALL-EN.md, section "Windows Defender".
    )
    pause
    exit /b 1
)

rem --- Mitgelieferte Sprachdateien nach App\Languages\Default; AudioSwitch gleicht sie beim Start mit den eigenen ab ---
xcopy "Languages" "App\Languages\Default\" /e /i /y /q >nul

echo.
if defined DE (echo Fertig: App\AudioSwitch.exe wird gestartet.) else (echo Done: starting App\AudioSwitch.exe.)
start "" "App\AudioSwitch.exe"
timeout /t 3 /nobreak >nul
exit /b 0

:wrongplace
echo.
if defined DE (
    echo *** build.bat liegt am falschen Ort. ***
    echo Sie muss im Projektordner liegen, neben den Ordnern src und Languages,
    echo nicht im Ordner App.
) else (
    echo *** build.bat is in the wrong place. ***
    echo It must be in the project folder, next to the folders src and Languages,
    echo not in the App folder.
)
pause
exit /b 1
