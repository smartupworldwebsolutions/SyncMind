; Inno Setup script for the direct-download installer (NOT the Store package).
; Build: iscc /DAppVersion=1.0.0 /DSourceDir=<publish folder> /DOutDir=<output folder> Packaging\installer.iss
; The app only writes to %LOCALAPPDATA%\SyncMind, never to the install folder.
#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\dist\installer-publish"
#endif
#ifndef OutDir
  #define OutDir "..\dist\installer"
#endif

[Setup]
AppId={{63841A62-F130-4ED7-84F3-8467935695AA}
AppName=SyncMind
AppVersion={#AppVersion}
AppVerName=SyncMind {#AppVersion}
AppPublisher=Smartupworld
AppPublisherURL=https://smartupworld.com/syncmind
AppSupportURL=https://smartupworld.com/syncmind
DefaultDirName={autopf}\SyncMind
DefaultGroupName=SyncMind
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutDir}
OutputBaseFilename=SyncMind-Setup-{#AppVersion}
SetupIconFile=..\Assets\app.ico
UninstallDisplayIcon={app}\SyncMind.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{autoprograms}\SyncMind"; Filename: "{app}\SyncMind.exe"
Name: "{autodesktop}\SyncMind"; Filename: "{app}\SyncMind.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\SyncMind.exe"; Description: "Start SyncMind"; Flags: nowait postinstall skipifsilent
