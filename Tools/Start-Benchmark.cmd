@echo off
setlocal
cd /d "%~dp0"
if not exist "BenchmarkBuild.json" (
  echo Copy this launcher beside the Day19QA BlackoutProtocol.exe and BenchmarkBuild.json.
  exit /b 2
)
if not exist "BlackoutProtocol_Data\Managed\Game.Diagnostics.dll" (
  echo Diagnostic runtime missing. Use the full Day19QA folder.
  exit /b 2
)
if not exist "BenchmarkResults" mkdir "BenchmarkResults"
echo Automated 1080p QA. Keep the game focused and do not interact.
echo Results stay in BenchmarkResults. Nothing is uploaded.
"%~dp0BlackoutProtocol.exe" -blackout-benchmark -blackout-benchmark-output "%~dp0BenchmarkResults" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "%~dp0BenchmarkResults\Player-%RANDOM%-%RANDOM%.log"
