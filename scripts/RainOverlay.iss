#define MyAppName "RainOverlay"
#define MyAppVersion GetEnv("RAINOVERLAY_VERSION")
#define SourceDir GetEnv("RAINOVERLAY_SOURCE")
#define RepoDir GetEnv("RAINOVERLAY_ROOT")
#define OutputDir GetEnv("RAINOVERLAY_OUTPUT")
#define MyAppSuffix GetEnv("RAINOVERLAY_SUFFIX")

[Setup]
AppId={{C3F21F1D-90A4-49AE-A2F1-7C6A7A2D8B41}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=RainOverlay
DefaultDirName={localappdata}\Programs\RainOverlay
UsePreviousAppDir=yes
UsePreviousGroup=yes
DefaultGroupName=RainOverlay
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.17763
ArchitecturesAllowed=x86 x64
WizardStyle=modern
SetupIconFile=..\src\RainOverlay.App\Assets\RainOverlay.ico
UninstallDisplayIcon={app}\RainOverlay.exe
OutputDir={#OutputDir}
OutputBaseFilename=RainOverlay-Setup-{#MyAppVersion}{#MyAppSuffix}
Compression=lzma2/ultra64
SolidCompression=yes
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le bureau"; GroupDescription: "Raccourcis supplémentaires :"

[Files]
Source: "{#SourceDir}\RainOverlay.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#RepoDir}\src\RainOverlay.App\Assets\RainOverlay.ico"; DestDir: "{app}"; DestName: "RainOverlay.ico"; Flags: ignoreversion
Source: "{#SourceDir}\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\LICENSE.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\THIRD_PARTY_NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
#if FileExists(SourceDir + "\DOTNET-LICENSE.txt")
Source: "{#SourceDir}\DOTNET-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
#endif
#if FileExists(SourceDir + "\DOTNET-ThirdPartyNotices.txt")
Source: "{#SourceDir}\DOTNET-ThirdPartyNotices.txt"; DestDir: "{app}"; Flags: ignoreversion
#endif

[Icons]
Name: "{group}\RainOverlay"; Filename: "{app}\RainOverlay.exe"; IconFilename: "{app}\RainOverlay.ico"; IconIndex: 0
Name: "{autodesktop}\RainOverlay"; Filename: "{app}\RainOverlay.exe"; IconFilename: "{app}\RainOverlay.ico"; IconIndex: 0; Tasks: desktopicon
Name: "{group}\Uninstall RainOverlay"; Filename: "{uninstallexe}"

[Run]
Filename: "{app}\RainOverlay.exe"; Description: "Lancer RainOverlay"; Flags: nowait runasoriginaluser
