@echo off
rem Builds bin\Clipo.exe and bin\ClipoSetup.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
setlocal
cd /d "%~dp0src"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
if not exist "%FW%\csc.exe" set FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319
set WPF=/r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" /r:"%FW%\System.Xaml.dll"
set OPTS=/nologo /target:winexe /optimize+ /codepage:65001
if not exist ..\bin mkdir ..\bin

"%FW%\csc.exe" %OPTS% /win32manifest:app.manifest /win32icon:clipo.ico /out:..\bin\Clipo.exe %WPF% /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Runtime.Serialization.dll /r:System.Xml.dll /r:System.Core.dll Clipo.cs
if errorlevel 1 exit /b 1

"%FW%\csc.exe" %OPTS% /win32manifest:setup.manifest /win32icon:clipo.ico /out:..\bin\ClipoSetup.exe %WPF% /r:System.Xml.dll /r:System.Core.dll /resource:..\bin\Clipo.exe,Clipo.exe /resource:LICENSE.txt,LICENSE.txt /resource:clipo.ico,clipo.ico Setup.cs
if errorlevel 1 exit /b 1

echo Done: bin\Clipo.exe, bin\ClipoSetup.exe
