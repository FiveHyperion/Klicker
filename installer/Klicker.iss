; Installer fuer Klicker. Bauen mit: build.ps1 -Installer
; Installiert nur fuer den angemeldeten Benutzer, ohne Administratorrechte.
#ifndef AppVersion
  #error AppVersion fehlt, bitte ueber build.ps1 bauen
#endif

[Setup]
AppId={{6B0C6E0B-7D7C-4C43-9B0E-5B1D0C7A2F61}
AppName=Klicker
AppVersion={#AppVersion}
AppPublisher=FiveHyperion
AppPublisherURL=https://github.com/FiveHyperion/Klicker
AppSupportURL=https://github.com/FiveHyperion/Klicker/issues
VersionInfoVersion={#AppVersion}
PrivilegesRequired=lowest
DefaultDirName={autopf}\Klicker
DisableProgramGroupPage=yes
DefaultGroupName=Klicker
UninstallDisplayIcon={app}\Klicker.exe
SetupIconFile=..\src\klicker.ico
LicenseFile=..\LICENSE
OutputDir=..\dist
OutputBaseFilename=Klicker-Setup-{#AppVersion}
; Muss zum Mutex in src/Klicker.cs passen
AppMutex=FiveHyperion.Klicker
WizardStyle=modern
SolidCompression=yes

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"

[Files]
Source: "..\dist\Klicker.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Klicker"; Filename: "{app}\Klicker.exe"
Name: "{autodesktop}\Klicker"; Filename: "{app}\Klicker.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Klicker.exe"; Description: "{cm:LaunchProgram,Klicker}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{userappdata}\Klicker\einstellungen.json"
Type: files; Name: "{userappdata}\Klicker\statistik.json"
Type: files; Name: "{userappdata}\Klicker\statistik.json.alt"
Type: files; Name: "{userappdata}\Klicker\erfolge.json"
Type: files; Name: "{userappdata}\Klicker\erfolge.json.alt"
Type: dirifempty; Name: "{userappdata}\Klicker"
