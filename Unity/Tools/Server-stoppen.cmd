@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -Command "$line = Select-String -LiteralPath '.\server.cfg' -Pattern '^\s*slot\s*=\s*' | Select-Object -First 1; if (-not $line) {throw 'slot fehlt in server.cfg'}; $slot = ($line.Line -split '=',2)[1].Trim().Trim([char]34); if ($slot -notmatch '^[a-zA-Z0-9_-]+$') {throw 'slot mit ungueltigen Zeichen'}; $base = Join-Path $env:APPDATA 'TidesOfFortune\Unity\saves'; New-Item -ItemType Directory -Force -Path $base | Out-Null; Set-Content -LiteralPath (Join-Path $base ($slot + '.stop')) -Value 'stop' -Encoding Ascii"
if errorlevel 1 (
  echo Server konnte nicht beendet werden.
  pause
) else (
  echo Der Server speichert und beendet sich innerhalb von 5 Sekunden.
)
endlocal

