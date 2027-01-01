[Setup]
AppId={{A25E3801-A7DD-49DB-B3DC-CA9602C927AF}
AppName=DiskPilot
AppVersion=1.1.0
AppVerName=DiskPilot 1.1.0
AppPublisher=DiskPilot
DefaultDirName={autopf}\DiskPilot
DefaultGroupName=DiskPilot
DisableProgramGroupPage=yes
OutputDir=..\release
OutputBaseFilename=DiskPilot-Setup-1.1.0
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\assets\icon.ico
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName=DiskPilot
UninstallDisplayIcon={app}\DiskPilot.exe
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\bin\Release\net8.0-windows\win-x64\publish\DiskPilot.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\DiskPilot"; Filename: "{app}\DiskPilot.exe"
Name: "{autodesktop}\DiskPilot"; Filename: "{app}\DiskPilot.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\DiskPilot.exe"; Description: "{cm:LaunchProgram,DiskPilot}"; Flags: nowait postinstall skipifsilent


