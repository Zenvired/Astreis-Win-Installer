#ifndef AppVersion
  #define AppVersion "0.1.0-beta.1"
#endif
#ifndef AppPublishDir
  #error Pass AppPublishDir to the Inno Setup compiler.
#endif

[Setup]
AppId={{4D709700-3164-4E7F-9FEC-EA305A131FE6}
AppName=Astreis
AppVersion={#AppVersion}
AppPublisher=Zenvired
AppPublisherURL=https://github.com/Zenvired/Astreis-Win-Installer
AppUpdatesURL=https://github.com/Zenvired/Astreis-Win-Installer/releases
DefaultDirName={autopf}\Astreis
UsePreviousAppDir=no
DefaultGroupName=Astreis
DisableDirPage=yes
DisableProgramGroupPage=yes
SetupIconFile=Setup\Assets\Astreis.ico
UninstallDisplayIcon={app}\Astreis.UI.exe
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
CloseApplications=no
RestartApplications=no
Compression=lzma2/max
SolidCompression=yes
OutputBaseFilename=Astreis.Install

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "{#AppPublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb,*.dbg,*.map"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{commonprograms}\Astreis"; Filename: "{app}\Astreis.UI.exe"; WorkingDir: "{app}"
Name: "{commondesktop}\Astreis"; Filename: "{app}\Astreis.UI.exe"; WorkingDir: "{app}"; Tasks: desktopicon
