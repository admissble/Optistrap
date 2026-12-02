@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

"%CSC%" /nologo /target:winexe /optimize+ /out:"%~dp0OptiStrap.exe" ^
    /win32icon:"%~dp0app.ico" ^
    /resource:"%~dp0logo.png",OptiStrap.logo.png ^
    /r:System.Windows.Forms.dll ^
    /r:System.Drawing.dll ^
    /r:System.Web.Extensions.dll ^
    /r:System.IO.Compression.dll ^
    /r:System.IO.Compression.FileSystem.dll ^
    /r:System.Security.dll ^
    "%~dp0Program.cs" "%~dp0MainForm.cs" "%~dp0Config.cs" "%~dp0Optimizer.cs" "%~dp0Deployer.cs" "%~dp0RegionManager.cs" "%~dp0UiControls.cs"
