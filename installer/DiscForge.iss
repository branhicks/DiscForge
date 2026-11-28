#ifndef AppVersion
  #define AppVersion "0.2.0"
#endif
[Setup]
LicenseFile=..\legal\USER-AGREEMENT.txt
AppId=DiscForge.OpticalMediaStudio
AppName=DiscForge
AppVersion={#AppVersion}
AppPublisher=DiscForge
AppPublisherURL=https://github.com/branhicks/DiscForge
DefaultDirName={localappdata}\Programs\DiscForge
DefaultGroupName=DiscForge
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=DiscForge-v{#AppVersion}-Setup
SetupIconFile=..\src\DiscForge\DiscForge.ico
UninstallDisplayIcon={app}\DiscForge.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\DiscForge"; Filename: "{app}\DiscForge.exe"
Name: "{autodesktop}\DiscForge"; Filename: "{app}\DiscForge.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\DiscForge.exe"; Description: "Launch DiscForge"; Flags: nowait postinstall skipifsilent
