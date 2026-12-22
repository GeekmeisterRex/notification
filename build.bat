@echo off
rem Rebuilds MessageWindow.exe with the C# compiler that comes with Windows.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:MessageWindow.exe /win32icon:icon.ico /resource:icon.ico /r:System.Windows.Forms.dll,System.Drawing.dll MessageWindow.cs
if errorlevel 1 (echo Build failed.) else (echo Built MessageWindow.exe)
pause
