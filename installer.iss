#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif

[Setup]
AppId={{8D6B4F7A-9C3E-4A2B-B1D5-7E4A2F9C6E10}
AppName=MyDock
AppVersion={#MyAppVersion}
AppPublisher=Diego Filho
AppPublisherURL=https://github.com/diegofilho19/MyDock
AppSupportURL=https://github.com/diegofilho19/MyDock/issues
DefaultDirName={localappdata}\MyDock
DefaultGroupName=MyDock
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
LicenseFile=LICENSE
OutputDir=dist
OutputBaseFilename=MyDock-Setup-v{#MyAppVersion}
SetupIconFile=app.ico
UninstallDisplayIcon={app}\MyDock.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "MyDock.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "logo.png"; DestDir: "{app}"; Flags: ignoreversion
Source: "app.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\MyDock"; Filename: "{app}\MyDock.exe"; IconFilename: "{app}\app.ico"
Name: "{autodesktop}\MyDock"; Filename: "{app}\MyDock.exe"; IconFilename: "{app}\app.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\MyDock.exe"; Description: "Iniciar o MyDock agora"; Flags: nowait postinstall skipifsilent
