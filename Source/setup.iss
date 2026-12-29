[Setup]
AppId=LazyPapyCore-Desktop-x64
AppName=LazyPapy Core
AppVersion=1.3.2
AppPublisher=LazyPapy
AppPublisherURL=https://github.com/Toovim986/LazyPapy
AppSupportURL=https://github.com/Toovim986/LazyPapy/issues
AppUpdatesURL=https://github.com/Toovim986/LazyPapy/releases
DefaultDirName={localappdata}\Programs\LazyPapy Core
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
WizardStyle=modern
SetupIconFile=lazypapy.ico
DisableProgramGroupPage=yes
DisableWelcomePage=no
UsePreviousAppDir=yes
OutputDir=..\..\release
OutputBaseFilename=LazyPapy-Core-1.3.2-Setup-x64
UninstallDisplayIcon={app}\LazyPapyCore.exe
Compression=lzma2/fast
SolidCompression=yes
SetupLogging=no
ChangesAssociations=no
CloseApplications=yes
RestartApplications=no
[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "..\*"; DestDir: "{app}"; Excludes: "dictionary.txt,preferences.txt,profiles.tsv,engine.json,engine.json.tmp,model-index.*,*.gguf,*.part,__pycache__,*.pyc,*.log,*.wav,*.pdb,*.lib,*.exp,unins*,packs\ai\*"; Flags: ignoreversion recursesubdirs
Source: "..\dictionary.txt"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall
[Icons]
Name: "{userprograms}\LazyPapy Core"; Filename: "{app}\LazyPapyCore.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\LazyPapy Core"; Filename: "{app}\LazyPapyCore.exe"; WorkingDir: "{app}"; Tasks: desktopicon
[Run]
Filename: "{app}\LazyPapyCore.exe"; Description: "{cm:LaunchProgram,LazyPapy Core}"; Flags: nowait postinstall skipifsilent
[UninstallDelete]
Type: files; Name: "{app}\model-index.json"
Type: files; Name: "{app}\model-index.tmp"
Type: files; Name: "{app}\engine.json"
Type: files; Name: "{app}\preferences.txt"
[Code]
function InitializeSetup(): Boolean;
begin
  Result := IsDotNetInstalled(net48, 0);
  if not Result then MsgBox('Install Microsoft .NET Framework 4.8 and restart Setup.', mbError, MB_OK);
end;

