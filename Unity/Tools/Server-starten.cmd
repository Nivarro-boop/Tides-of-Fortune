@echo off
setlocal
cd /d "%~dp0"
echo TIDES OF FORTUNE     -     Server
echo Start ueber server.cfg. Die Konsolenausgabe steht in Serverlauf.log.
echo Zum Speichern und Beenden bitte Server-stoppen.cmd oeffnen.
start "" /wait "%~dp0TidesOfFortune.exe" -batchmode -nographics -logFile "%~dp0Serverlauf.log" -- --server --stats
if errorlevel 1 (
  echo Start fehlgeschlagen. Pruefe Serverlauf.log und den UDP-Port.
  pause
) else (
  echo Server beendet.
)
endlocal

