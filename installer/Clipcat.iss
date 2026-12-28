#define MyAppName "Clipcat"
#ifndef MyAppVersion
  #define MyAppVersion "1.0.3"
#endif
#define MyAppPublisher "artllex (modified Clipcat)"
#define MyAppExeName "Clipcat.exe"

#ifndef SourceDir
  #define SourceDir "..\\artifacts\\publish\\win-x64"
#endif

#ifndef OutputDir
  #define OutputDir "..\\artifacts\\installer"
#endif

[Setup]
AppId={{4E7993F1-44B8-4D52-BBB6-FA313A806111}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://github.com/clipcat-app/clipcat-windows
DefaultDirName={autopf}\Clipcat
DefaultGroupName=Clipcat
DisableProgramGroupPage=yes
OutputDir={#OutputDir}
OutputBaseFilename=Clipcat-win-x64-setup-{#MyAppVersion}
Compression=lzma
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
SetupIconFile=..\Assets\clipcat.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
VersionInfoVersion={#MyAppVersion}.0
LicenseFile=..\LICENSE
CloseApplications=yes
CloseApplicationsFilter=Clipcat.exe
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked
Name: "autostart"; Description: "{cm:AutoStartTask}"; GroupDescription: "{cm:StartupGroup}"

[CustomMessages]
english.AutoStartTask=Start Clipcat automatically when I sign in to Windows (in the background)
english.StartupGroup=Windows startup:
polish.AutoStartTask=Uruchamiaj Clipcat automatycznie po zalogowaniu do Windows (w tle)
polish.StartupGroup=Uruchamianie z Windowsem:

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Clipcat"; ValueData: """{app}\{#MyAppExeName}"""; Tasks: autostart; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "Clipcat"; Tasks: not autostart; Flags: deletevalue

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Clipcat"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall Clipcat"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Clipcat"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch Clipcat"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: dirifempty; Name: "{app}"

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if (CurUninstallStep = usPostUninstall) and (not UninstallSilent) then
  begin
    if MsgBox(
      'Do you also want to remove Clipcat app data (settings and pairing) from your profile?',
      mbConfirmation,
      MB_YESNO
    ) = IDYES then
    begin
      DelTree(ExpandConstant('{userappdata}\Clipcat'), True, True, True);
    end;
  end;
end;
