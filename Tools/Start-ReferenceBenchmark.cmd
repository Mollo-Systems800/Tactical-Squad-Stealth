@echo off
setlocal
cd /d "%~dp0"
if not exist "REFERENCE_RELEASE.json" (
  echo Missing candidate identity. Extract the complete versioned QA package first.
  exit /b 2
)
if not exist "BlackoutProtocol_Data\Managed\Game.Diagnostics.dll" (
  echo Diagnostic runtime missing. This launcher requires the QA package.
  exit /b 2
)
if not exist "BenchmarkResults" mkdir "BenchmarkResults"
if not exist "BenchmarkResults" (
  echo Cannot create the local results folder. Extract into a writable folder.
  exit /b 2
)
echo QA ONLY: automatic 1080p benchmark of the candidate in REFERENCE_RELEASE.json.
echo Keep the game focused. Do not pause or interact. It closes when complete.
echo Results remain local in BenchmarkResults. Nothing is uploaded.
start "" /wait "%~dp0BlackoutProtocol.exe" -blackout-benchmark -blackout-benchmark-output "%~dp0BenchmarkResults" -blackout-phase-seconds 30 -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "%~dp0BenchmarkResults\Player-%RANDOM%-%RANDOM%.log"
set "benchmarkExit=%ERRORLEVEL%"
if not "%benchmarkExit%"=="0" echo Benchmark did not complete. Keep the log for diagnosis.
exit /b %benchmarkExit%
