@echo off
rem Opens the PhoneShopSimulator project directly in the Unity 6000.7.0f1 editor.
rem Set UNITY_EXE to your Unity.exe path if Unity is not in a standard Unity Hub folder.
set "VER=6000.7.0f1"
set "EDITOR=%UNITY_EXE%"
if not defined EDITOR if exist "%USERPROFILE%\UnityEditors\%VER%\Editor\Unity.exe" set "EDITOR=%USERPROFILE%\UnityEditors\%VER%\Editor\Unity.exe"
if not defined EDITOR if exist "C:\Program Files\Unity\Hub\Editor\%VER%\Editor\Unity.exe" set "EDITOR=C:\Program Files\Unity\Hub\Editor\%VER%\Editor\Unity.exe"
if not defined EDITOR if exist "%LOCALAPPDATA%\Unity\Hub\Editor\%VER%\Editor\Unity.exe" set "EDITOR=%LOCALAPPDATA%\Unity\Hub\Editor\%VER%\Editor\Unity.exe"
if not defined EDITOR (
  echo Unity %VER% not found. Install it with Unity Hub or set UNITY_EXE to your Unity.exe path.
  pause
  exit /b 1
)
start "" "%EDITOR%" -projectPath "%~dp0PhoneShopSimulator"
