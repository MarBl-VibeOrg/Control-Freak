#define ExeName "Control Freak.exe"
#ifndef Payload
  #define Payload SourcePath + "bin\" + ExeName
#endif
#define FileVersion GetVersionNumbersString(Payload)
#define Version RemoveFileExt(FileVersion)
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
; Replace legacy [Icons] deletion records from 1.1.0.
UninstallLogMode=overwrite
AppName=Control Freak
AppVersion={#Version}
VersionInfoVersion={#FileVersion}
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
Source: "LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "{#Payload}"; DestDir: "{app}"; Flags: ignoreversion

[Run]
Filename: "{app}\{#ExeName}"; Description: "Launch Control Freak"; Flags: nowait postinstall skipifsilent

[Code]
// With a fresh uninstall log the application must always be recorded,
// even when reinstalling identical bits. Reject a downgrade first.
function PrepareToInstall(var NeedsRestart: Boolean): String;
var Existing, Candidate: Int64;
begin
  Result := '';
  if not StrToVersion('{#FileVersion}', Candidate) then begin
    Result := 'Invalid package version.';
    Exit;
  end;
  if GetPackedVersion(ExpandConstant('{app}\{#ExeName}'), Existing) then
    if ComparePackedVersion(Existing, Candidate) > 0 then
      Result := 'A newer version of Control Freak is already installed.';
end;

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
  if not FileExists(ExpandConstant('{app}\{#ExeName}')) and not FileExists(LinkPath(Kind)) then Exit;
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
  RestoreTask('startup');
  RestoreTask('desktop');
  RestoreTask('startmenu');
end;

procedure RemoveOwnedLink(Kind: String);
var Path: String;
begin
  Path := LinkPath(Kind);
  if PointsHere(Path) then begin
    if not DeleteFile(Path) then begin
      Log('Could not remove shortcut: ' + Path);
      SuppressibleMsgBox('Windows could not remove this shortcut. Please check it after setup: ' +
        Path, mbInformation, MB_OK, IDOK);
    end;
  end;
end;

procedure ApplyShortcut(Kind: String);
var Path: String;
begin
  Path := LinkPath(Kind);
  if not WizardIsTaskSelected(Kind) then begin
    RemoveOwnedLink(Kind);
    Exit;
  end;
  if FileExists(Path) then begin
    if PointsHere(Path) then Exit;
    if WizardSilent then Exit;
    if MsgBox('Replace the existing shortcut at ' + Path + '?', mbConfirmation,
      MB_YESNO or MB_DEFBUTTON2) <> IDYES then Exit;
  end;
  ForceDirectories(ExtractFileDir(Path));
  CreateShellLink(Path, 'Control Freak', ExpandConstant('{app}\{#ExeName}'), '',
    ExpandConstant('{app}'), '', 0, SW_SHOWNORMAL);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep <> ssPostInstall then Exit;
  ApplyShortcut('startmenu');
  ApplyShortcut('desktop');
  ApplyShortcut('startup');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep <> usUninstall then Exit;
  RemoveOwnedLink('startup');
  RemoveOwnedLink('startmenu');
  RemoveOwnedLink('desktop');
end;
