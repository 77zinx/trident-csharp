@echo off
setlocal
cd /d "%~dp0"
if exist "runtime\Microsoft.Web.WebView2.Core.dll" if exist "runtime\Microsoft.Web.WebView2.WinForms.dll" if exist "runtime\WebView2Loader.dll" goto compile
set "SDKROOT=%LOCALAPPDATA%\TridentMacro\WebView2SDK"
set "SDK=%SDKROOT%\1.0.3537.50-x64"
set "ARCH=x64"
if exist "%SDK%\Microsoft.Web.WebView2.Core.dll" goto found
echo The WebView2 SDK cache used by your existing Trident edition was not found.
echo No files in your existing edition have been changed.
goto fail
:found
if not exist "%SDK%\Microsoft.Web.WebView2.WinForms.dll" goto fail
if not exist "%SDK%\WebView2Loader.dll" goto fail
if not exist runtime mkdir runtime
for %%F in (Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.WinForms.dll WebView2Loader.dll) do (
  copy /y "%SDK%\%%F" "runtime\%%F" >nul
  if errorlevel 1 goto fail
)
:compile
set "ARCH=x64"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" goto fail
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Prepare-Host.ps1"
if errorlevel 1 goto fail
"%CSC%" /nologo /target:winexe /platform:%ARCH% /optimize+ /main:StandaloneEntry /win32icon:images\Trident.ico /out:runtime\trident-csharp.build.exe /reference:runtime\BouncyCastle.Cryptography.dll /reference:System.Security.dll /reference:System.Net.Http.dll /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll /reference:runtime\Microsoft.Web.WebView2.Core.dll /reference:runtime\Microsoft.Web.WebView2.WinForms.dll ui\Web\StandaloneEntry.cs runtime\Host.build.cs ui\Web\OffsetCatalog.cs ui\Web\ConnectionProbe.cs ui\Web\Fishing.cs ui\Web\FishingSupport.cs ui\Web\FishingAddons.cs ui\Web\DesktopFeatures.cs >Trident-CSharp-Build.txt 2>&1
if errorlevel 1 (
  type Trident-CSharp-Build.txt
  goto fail
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Sign-Release.ps1" -Build "%~dp0runtime\trident-csharp.build.exe"
if errorlevel 1 goto fail
move /y "runtime\trident-csharp.build.exe" "..\trident-csharp.exe" >nul
if errorlevel 1 goto fail
move /y "runtime\trident-csharp.build.exe.sig" "release.sig" >nul
if errorlevel 1 goto fail
if /i "%~1"=="--build-only" exit /b 0
echo Build succeeded. Starting the independent C# edition.
start "" "..\trident-csharp.exe"
exit /b 0
:fail
echo Build failed. Send Resources\Trident-CSharp-Build.txt if it exists.
pause
exit /b 1






