@echo off
setlocal
rem AudioSwitch - fertig gebaute Version als ZIP fuer GitHub-Releases erstellen
rem Creates a ready-built AudioSwitch ZIP for GitHub releases
rem Baut in einen eigenen, sauberen Ordner: keine Einstellungen, Sicherungen oder Logs aus deinem Ordner App.
rem Builds into its own clean folder: no settings, backups or logs from your App folder.
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto nocsc

set "OUT=%~dp0Release\AudioSwitch"
if exist "%~dp0Release" rmdir /s /q "%~dp0Release"
mkdir "%OUT%"

"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:Icons\AudioSwitch.ico /win32manifest:src\app.manifest ^
    /out:"%OUT%\AudioSwitch.exe" ^
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
    src\*.cs
if errorlevel 1 (
  echo.
  echo Build fehlgeschlagen. / Build failed.
  pause
  exit /b 1
)

rem Nur was ein Benutzer braucht / only what a user needs
xcopy "Languages" "%OUT%\Languages\Default\" /e /i /y /q >nul
copy /y "LIESMICH-README.txt" "%OUT%\LIESMICH-README.txt" >nul
copy /y "LICENSE" "%OUT%\LICENSE.txt" >nul
copy /y "CHANGELOG-DE.md" "%OUT%\" >nul
copy /y "CHANGELOG-EN.md" "%OUT%\" >nul

rem Versionsnummer aus src\AppInfo.cs lesen und ZIP erstellen / read version and create ZIP
powershell -NoProfile -Command ^
  "$m = Select-String -Path '%~dp0src\AppInfo.cs' -Pattern 'Version = \"(\d+)\"' | Select-Object -First 1;" ^
  "$v = $m.Matches[0].Groups[1].Value;" ^
  "$zip = '%~dp0Release\AudioSwitch-' + $v + '-Windows.zip';" ^
  "Compress-Archive -Path '%OUT%' -DestinationPath $zip -Force;" ^
  "Write-Host ''; Write-Host ('Fertig / Done: ' + $zip)"
if errorlevel 1 (
  echo ZIP konnte nicht erstellt werden. / Could not create the ZIP.
  pause
  exit /b 1
)
echo.
echo Diese ZIP auf GitHub unter Releases anhaengen. / Attach this ZIP to a GitHub release.
explorer "%~dp0Release"
pause
exit /b 0

:nocsc
echo csc.exe nicht gefunden: Das .NET Framework 4.8 fehlt. / csc.exe not found: .NET Framework 4.8 is missing.
pause
exit /b 1
