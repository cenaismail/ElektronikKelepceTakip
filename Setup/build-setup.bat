@echo off
chcp 65001 > nul
rem =====================================================================
rem  EKTM kurulum dosyasını (setup.exe) üretir
rem  1) Uygulamayı Release modunda "publish" klasörüne yayınlar
rem     (self-contained: kurulacak bilgisayarda .NET kurulu olması gerekmez)
rem  2) Inno Setup ile Setup\Output\EKTM_Setup_1.0.0.exe dosyasını oluşturur
rem =====================================================================

cd /d "%~dp0.."

echo [1/2] Uygulama yayinlaniyor...
if exist publish rmdir /s /q publish
dotnet publish ElektronikKelepceTakip.csproj -c Release -r win-x64 --self-contained true -o publish
if errorlevel 1 (
    echo.
    echo HATA: Yayinlama basarisiz oldu. Visual Studio'da Release derlemesini kontrol edin.
    pause
    exit /b 1
)

echo.
echo [2/2] Kurulum dosyasi olusturuluyor...
set ISCC=
if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set ISCC="%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set ISCC="%ProgramFiles%\Inno Setup 6\ISCC.exe"
if exist "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe" set ISCC="%LocalAppData%\Programs\Inno Setup 6\ISCC.exe"
if exist "%ProgramFiles(x86)%\Inno Setup 7\ISCC.exe" set ISCC="%ProgramFiles(x86)%\Inno Setup 7\ISCC.exe"
if exist "%ProgramFiles%\Inno Setup 7\ISCC.exe" set ISCC="%ProgramFiles%\Inno Setup 7\ISCC.exe"
if exist "%LocalAppData%\Programs\Inno Setup 7\ISCC.exe" set ISCC="%LocalAppData%\Programs\Inno Setup 7\ISCC.exe"
if not defined ISCC (
    echo.
    echo HATA: Inno Setup 6 ya da 7 bulunamadi. https://jrsoftware.org/isdl.php adresinden kurun.
    pause
    exit /b 1
)

%ISCC% "Setup\EKTM.iss"
if errorlevel 1 (
    echo.
    echo HATA: Kurulum dosyasi olusturulamadi.
    pause
    exit /b 1
)

echo.
echo Tamamlandi: Setup\Output\EKTM_Setup_1.0.0.exe
explorer "Setup\Output"
pause
