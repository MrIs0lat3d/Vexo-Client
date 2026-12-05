#define AppName "Vexo Client"
#define AppVersion "0.7.0"
[Setup]
AppId={{1D6A31C9-59A9-45C2-9A2D-C23099C77DA7}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=FluffySharky
AppPublisherURL=https://github.com/MrIs0lat3d/Vexo-Client
DefaultDirName={localappdata}\Programs\Vexo Client
DefaultGroupName=Vexo Client
OutputDir=..\dist
OutputBaseFilename=Vexo-Client-Setup-{#AppVersion}
SetupIconFile=..\launcher\Assets\vexo.ico
UninstallDisplayIcon={app}\Vexo Client.exe
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
LicenseFile=..\LICENSE
CloseApplications=yes
RestartApplications=no
[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: checkedonce
[Files]
Source: "..\dist\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\Vexo Client"; Filename: "{app}\Vexo Client.exe"
Name: "{autodesktop}\Vexo Client"; Filename: "{app}\Vexo Client.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\Vexo Client.exe"; Description: "Launch Vexo Client"; Flags: nowait postinstall skipifsilent
