@echo off
cd /d "%~dp0Resources"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /main:StandaloneEntry /win32icon:images\Trident.ico /out:runtime\offline-test.exe /reference:runtime\BouncyCastle.Cryptography.dll /reference:System.Security.dll /reference:System.Net.Http.dll /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll /reference:runtime\Microsoft.Web.WebView2.Core.dll /reference:runtime\Microsoft.Web.WebView2.WinForms.dll ui\Web\StandaloneEntry.cs ui\Web\Host.cs ui\Web\OffsetCatalog.cs ui\Web\ConnectionProbe.cs ui\Web\Fishing.cs ui\Web\FishingSupport.cs ui\Web\FishingAddons.cs ui\Web\DesktopFeatures.cs 
if errorlevel 1 exit /b 1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File tests\Offline.ps1 -Executable runtime\offline-test.exe
exit /b %errorlevel%
