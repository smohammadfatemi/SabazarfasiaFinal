; Inno Setup installer for Saba Zarf Asia Backup v2.3
#define AppName "Saba Zarf Asia Backup"
#define AppVersion "2.3.0"
#define AppPublisher "Saba Zarf Asia"
#define AppExeName "SabaZarfAsiaBackup.exe"

[Setup]
AppId={{A48E2E6A-4D2B-48B2-9A8A-5A4EBD5A72C1}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\Saba Zarf Asia\Backup
DefaultGroupName={#AppName}
OutputDir=installer
OutputBaseFilename=SabaZarfAsiaBackup-Setup-v2.3
Compression=lzma2
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=admin
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppExeName}
SetupLogging=yes
CloseApplications=yes
RestartApplications=no

[Languages]\nName: "english"; MessagesFile: "compiler:Default.isl"\nName: "persian"; MessagesFile: "Farsi.isl"\n\n[Tasks]
Name: "desktopicon"; Description: "Create desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Launch Saba Zarf Asia Backup"; Flags: postinstall nowait skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"
