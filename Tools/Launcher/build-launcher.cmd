@echo off
rem HH-15: builds the launcher ("Chronicles of Tellune.exe") into the folder given (default: this folder), with the
rem C# compiler that comes with Windows' .NET Framework 4. PlayerBuild.cs runs this for every release build.
setlocal
set OUT=%~1
if "%OUT%"=="" set OUT=%~dp0
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Launcher not built: %CSC% is missing.
  exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:"%~dp0crpg.ico" /r:System.Windows.Forms.dll /out:"%OUT%\Chronicles of Tellune.exe" "%~dp0CrpgLauncher.cs"
exit /b %ERRORLEVEL%
