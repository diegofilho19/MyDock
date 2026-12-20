@echo off
setlocal
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set NET=C:\Windows\Microsoft.NET\Framework64\v4.0.30319
set WPF=%NET%\WPF
set WINMD=C:\Windows\System32\WinMetadata

echo Compilando MyDock.exe...
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:"%~dp0app.ico" /out:"%~dp0MyDock.exe" ^
  /r:"%WPF%\PresentationCore.dll" ^
  /r:"%WPF%\PresentationFramework.dll" ^
  /r:"%WPF%\WindowsBase.dll" ^
  /r:"%NET%\System.Xaml.dll" ^
  /r:"%NET%\System.Drawing.dll" ^
  /r:"%NET%\System.Windows.Forms.dll" ^
  /r:"%NET%\System.Xml.dll" ^
  /r:"%NET%\System.Data.dll" ^
  /r:"%NET%\System.Management.dll" ^
  /r:"%NET%\System.Runtime.dll" ^
  /r:"%NET%\System.Threading.Tasks.dll" ^
  /r:"%WINMD%\Windows.Foundation.winmd" ^
  /r:"%WINMD%\Windows.Devices.winmd" ^
  /r:"%WINMD%\Windows.Media.winmd" ^
  /r:"%WINMD%\Windows.Storage.winmd" ^
  /r:"%WINMD%\Windows.UI.winmd" ^
  /r:"%WINMD%\Windows.Data.winmd" ^
  /r:"%WINMD%\Windows.ApplicationModel.winmd" ^
  "%~dp0Program.cs" ^
  "%~dp0Win32Interop.cs" ^
  "%~dp0DockConfig.cs" ^
  "%~dp0PinnedAppsService.cs" ^
  "%~dp0ThemePalette.cs" ^
  "%~dp0LiquidGlassEngine.cs" ^
  "%~dp0IconExtractor.cs" ^
  "%~dp0WindowTracker.cs" ^
  "%~dp0SystemServices.cs" ^
  "%~dp0HardwareMonitor.cs" ^
  "%~dp0DockWindow.cs" ^
  "%~dp0WindowPreviewPopup.cs" ^
  "%~dp0AltTabSwitcher.cs" ^
  "%~dp0TopBarWindow.cs" ^
  "%~dp0TopBarFlyouts.cs" ^
  "%~dp0SettingsWindow.cs" ^
  "%~dp0TrayManager.cs"

if %ERRORLEVEL% NEQ 0 (
    echo Erro na compilacao!
    exit /b %ERRORLEVEL%
)

echo Sucesso! Executavel gerado em: %~dp0MyDock.exe
endlocal
