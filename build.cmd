@echo off
setlocal
chcp 65001 >nul
cd /d "%~dp0"

set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "WPF=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\WPF"

if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.x csc.exe not found at "%CSC%".
    exit /b 1
)

if not exist "dist" mkdir "dist"

powershell -NoProfile -ExecutionPolicy Bypass -Command "$q=[char]34; $infoVer='v1.0.0'; $fileVer='1.0.0.0'; if($env:NVUV_VERSION){ $raw=$env:NVUV_VERSION.Trim().TrimStart('v','V'); if($raw -match '^(\d+\.\d+\.\d+)'){ $fileVer=$Matches[1]+'.0'; $infoVer='v'+$raw } } elseif(Test-Path '.git'){ $desc=''; try{ $desc=(& git describe --tags --long --dirty --match 'v[0-9]*' 2>$null | Select-Object -First 1) }catch{}; if($desc -and $desc -match '^v(\d+\.\d+\.\d+)-(\d+)-g[0-9a-f]+(-dirty)?$'){ $ver=$Matches[1]; $cnt=[int]$Matches[2]; $dirty=$Matches[3]; $rev=[Math]::Min($cnt,65534); $fileVer=$ver+'.'+$rev; $infoVer='v'+$ver+$(if($cnt -gt 0){'+'+$cnt}else{''})+$(if($dirty){'-dirty'}else{''}) } else { $st=''; try{ $st=(& git status --porcelain 2>$null | Select-Object -First 1) }catch{}; if($st){ $infoVer='v1.0.0-dirty' } } }; $cs='using System.Reflection;'+[Environment]::NewLine+'[assembly: AssemblyVersion('+$q+$fileVer+$q+')]'+[Environment]::NewLine+'[assembly: AssemblyFileVersion('+$q+$fileVer+$q+')]'+[Environment]::NewLine+'[assembly: AssemblyInformationalVersion('+$q+$infoVer+$q+')]'+[Environment]::NewLine; [System.IO.File]::WriteAllText('dist\VersionInfo.g.cs',$cs,(New-Object System.Text.UTF8Encoding($false))); Write-Host ('[0/3] Version: '+$infoVer+' (PE '+$fileVer+')')"
if errorlevel 1 exit /b 1

set "ICON_ARG="
if exist "assets\nv-u_v.ico" set "ICON_ARG=/win32icon:assets\nv-u_v.ico"
set "RES_ARG="
if exist "assets\logo.png" set "RES_ARG=/resource:assets\logo.png,logo.png"

echo [1/3] Compiling dist\NV-Unlock-View.exe ...
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /utf8output ^
    %ICON_ARG% %RES_ARG% ^
    /out:"dist\NV-Unlock-View.exe" ^
    /r:System.dll ^
    /r:System.Core.dll ^
    /r:System.Xaml.dll ^
    /r:System.Net.Http.dll ^
    /r:System.Web.Extensions.dll ^
    /r:System.IO.Compression.dll ^
    /r:System.IO.Compression.FileSystem.dll ^
    /r:"%WPF%\WindowsBase.dll" ^
    /r:"%WPF%\PresentationCore.dll" ^
    /r:"%WPF%\PresentationFramework.dll" ^
    dist\VersionInfo.g.cs src\Models.cs src\I18n.cs src\HardwareProbe.cs src\TensorBench.cs src\LogParsers.cs src\Updater.cs src\NvApiDrs.cs src\WindowsTweaks.cs src\ThemeAndDialogs.cs src\MainWindow.cs src\Program.cs
if errorlevel 1 (
    del /q "dist\VersionInfo.g.cs" >nul 2>&1
    exit /b 1
)

echo [2/3] Compiling and running unit + live tests ...
"%CSC%" /nologo /target:exe /platform:x64 /optimize+ /utf8output ^
    /out:"dist\NV-Unlock-View.Tests.exe" ^
    /r:System.dll ^
    /r:System.Core.dll ^
    /r:System.Web.Extensions.dll ^
    /r:System.IO.Compression.dll ^
    /r:System.IO.Compression.FileSystem.dll ^
    dist\VersionInfo.g.cs src\Models.cs src\I18n.cs src\HardwareProbe.cs src\TensorBench.cs src\LogParsers.cs src\Updater.cs src\NvApiDrs.cs src\WindowsTweaks.cs tests\Tests.cs
if errorlevel 1 (
    del /q "dist\VersionInfo.g.cs" >nul 2>&1
    exit /b 1
)

"dist\NV-Unlock-View.Tests.exe"
set "TRC=%ERRORLEVEL%"
del /q "dist\NV-Unlock-View.Tests.exe" >nul 2>&1
del /q "dist\VersionInfo.g.cs" >nul 2>&1
if not "%TRC%"=="0" (
    del /q "dist\NV-Unlock-View.exe" >nul 2>&1
    exit /b %TRC%
)

echo [3/3] Build OK: %~dp0dist\NV-Unlock-View.exe
exit /b 0
