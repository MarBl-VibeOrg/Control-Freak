#define Version "1.1.0"
#define ExeName "Control Freak.exe"
#ifdef SmokeTest
  #define ShortcutRoot "{app}\test-links"
  #define StartPath ShortcutRoot + "\Start Menu"
  #define DesktopPath ShortcutRoot + "\Desktop"
  #define StartupPath ShortcutRoot + "\Startup"
#else
  #define StartPath "{userprograms}"
  #define DesktopPath "{userdesktop}"
  #define StartupPath "{userstartup}"
#endif

[Setup]
#ifdef SmokeTest
AppId=MarBl.ControlFreak.SmokeTest
CreateUninstallRegKey=no
DefaultDirName={localappdata}\ControlFreakSmokeTest
OutputBaseFilename=SmokeTest
#else
AppId=MarBl.ControlFreak
DefaultDirName={localappdata}\Programs\Control Freak
OutputBaseFilename=Control-Freak-Setup-{#Version}
AppMutex=Local\ControlFreak_53C4A3
#endif
AppName=Control Freak
AppVersion={#Version}
VersionInfoVersion={#Version}.0
AppPublisher=MarBl-VibeOrg
AppPublisherURL=https://github.com/MarBl-VibeOrg/Control-Freak
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.22000
WizardStyle=modern
SetupIconFile=ControlFreak.ico
UninstallDisplayIcon={app}\{#ExeName}
DisableProgramGroupPage=yes
DisableDirPage=yes
UsePreviousTasks=no
OutputDir=bin
Compression=lzma2
SolidCompression=yes
RestartApplications=no
CloseApplications=no

[Tasks]
Name: "startmenu"; Description: "Create a Start menu shortcut"
Name: "startup"; Description: "Launch Control Freak when I sign in to Windows"
Name: "desktop"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "bin\{#ExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{#StartPath}\Control Freak"; Filename: "{app}\{#ExeName}"; Tasks: startmenu
Name: "{#DesktopPath}\Control Freak"; Filename: "{app}\{#ExeName}"; Tasks: desktop

[Run]
Filename: "{app}\{#ExeName}"; Description: "Launch Control Freak"; Flags: nowait postinstall skipifsilent

[Code]
function LinkPath(Kind: String): String;
begin
  if Kind = 'startup' then Result := ExpandConstant('{#StartupPath}')
  else if Kind = 'desktop' then Result := ExpandConstant('{#DesktopPath}')
  else Result := ExpandConstant('{#StartPath}');
  Result := AddBackslash(Result) + 'Control Freak.lnk';
end;

function PointsHere(Path: String): Boolean;
var Shell, Link: Variant;
begin
  Result := False;
  if not FileExists(Path) then Exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Link := Shell.CreateShortcut(Path);
    Result := CompareText(Link.TargetPath, ExpandConstant('{app}\{#ExeName}')) = 0;
  except
    Log('Could not read shortcut ' + Path);
  end;
end;

procedure RestoreTask(Kind: String);
begin
  if PointsHere(LinkPath(Kind)) then WizardSelectTasks(Kind)
  else WizardSelectTasks('!' + Kind);
end;

var TasksRestored: Boolean;

procedure CurPageChanged(CurPageID: Integer);
var I: Integer;
begin
  if (CurPageID <> wpSelectTasks) or TasksRestored then Exit;
  TasksRestored := True;
  for I := 1 to ParamCount do
    if (Pos('/TASKS=', Uppercase(ParamStr(I))) = 1) or
       (Pos('/MERGETASKS=', Uppercase(ParamStr(I))) = 1) then Exit;
  if FileExists(ExpandConstant('{app}\{#ExeName}')) then begin
    RestoreTask('startup');
    RestoreTask('desktop');
    RestoreTask('startmenu');
  end;
end;

procedure RemoveOwnedLink(Kind: String);
var Path: String;
begin
  Path := LinkPath(Kind);
  if PointsHere(Path) then DeleteFile(Path);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var Path: String;
begin
  if CurStep <> ssPostInstall then Exit;
  if not WizardIsTaskSelected('startmenu') then RemoveOwnedLink('startmenu');
  if not WizardIsTaskSelected('desktop') then RemoveOwnedLink('desktop');
  if WizardIsTaskSelected('startup') then begin
    Path := LinkPath('startup');
    ForceDirectories(ExtractFileDir(Path));
    CreateShellLink(Path, 'Control Freak', ExpandConstant('{app}\{#ExeName}'), '',
      ExpandConstant('{app}'), '', 0, SW_SHOWNORMAL);
  end else RemoveOwnedLink('startup');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then RemoveOwnedLink('startup');
end;
