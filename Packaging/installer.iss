; Inno Setup script for the direct-download installer (NOT the Store package).
; Build: iscc /DAppVersion=1.0.0 /DSourceDir=<publish folder> /DOutDir=<output folder> Packaging\installer.iss
; The app only writes to %LOCALAPPDATA%\OmniAIHub, never to the install folder.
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
AppId={{7B1E6C52-3F0A-4D8E-9A41-5C2D8E0F6A19}
AppName=OmniAI Hub
AppVersion={#AppVersion}
AppVerName=OmniAI Hub {#AppVersion}
AppPublisher=Smartupworld
AppPublisherURL=https://smartupworld.com/omni-ai-hub
AppSupportURL=https://smartupworld.com/omni-ai-hub
DefaultDirName={autopf}\OmniAI Hub
DefaultGroupName=OmniAI Hub
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutDir}
OutputBaseFilename=OmniAIHub-Setup-{#AppVersion}
SetupIconFile=..\Assets\app.ico
UninstallDisplayIcon={app}\OmniAIHub.exe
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
Name: "{autoprograms}\OmniAI Hub"; Filename: "{app}\OmniAIHub.exe"
Name: "{autodesktop}\OmniAI Hub"; Filename: "{app}\OmniAIHub.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\OmniAIHub.exe"; Description: "Start OmniAI Hub"; Flags: nowait postinstall skipifsilent
