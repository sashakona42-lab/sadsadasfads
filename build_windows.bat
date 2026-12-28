@echo off
setlocal
set "PROJECT_DIR=%~dp0"
set "LOG_DIR=%PROJECT_DIR%Logs"
if not exist "%LOG_DIR%" mkdir "%LOG_DIR%"

if "%UNITY_PATH%"=="" set "UNITY_PATH=C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe"

if not exist "%UNITY_PATH%" (
  echo Unity Editor not found: "%UNITY_PATH%"
  echo Set the UNITY_PATH environment variable to your Unity.exe and run this file again.
  echo Example: set UNITY_PATH=C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe
  exit /b 1
)

"%UNITY_PATH%" -batchmode -quit -projectPath "%PROJECT_DIR%." -buildTarget StandaloneWindows64 -executeMethod TrainSurfBuildTools.BuildWindowsBatch -logFile "%LOG_DIR%\build_windows.log"
if errorlevel 1 (
  echo Build failed. See "%LOG_DIR%\build_windows.log"
  exit /b 1
)

echo Build finished: "%PROJECT_DIR%Builds\Windows\TrainSurfPrototype.exe"
exit /b 0
