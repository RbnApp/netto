; Setup wizard (Inno Setup 6). Do not compile this file by hand: installer\build.ps1 passes
; the name and version from Directory.Build.props (they are not written here).
#ifndef AppVersion
  #error Run installer\build.ps1; it passes /DAppName, /DAppDescription and /DAppVersion.
#endif
#ifndef SourceDir
  #define SourceDir "..\app\bin\Release\net48"
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif

[Setup]
; AppId must never change, otherwise Windows treats the next setup as another product.
#ifdef TestAppId
; Trial installs only: another product, so the real installation is never touched.
AppId={#TestAppId}
#else
AppId={{9B4C1E52-6D0A-4F4B-9C1F-3A7E5D2B8C41}
#endif
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppName}
VersionInfoVersion={#AppVersion}
VersionInfoDescription={#AppName} - {#AppDescription}
; Per user, no administrator rights.
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
; The program holds this mutex while it is open.
AppMutex={#AppName}_Running
OutputDir={#OutputDir}
OutputBaseFilename={#AppName}-Setup-{#AppVersion}
SetupIconFile=..\brand\netto.ico
UninstallDisplayIcon={app}\{#AppName}.exe
UninstallDisplayName={#AppName}
WizardStyle=modern
WizardImageFile=wizard-large.bmp
WizardSmallImageFile=wizard-small.bmp
Compression=lzma2/max
SolidCompression=yes

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#SourceDir}\*.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\*.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\*.dll"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppName}.exe"; Comment: "{#AppDescription}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppName}.exe"; Comment: "{#AppDescription}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppName}.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

; No [UninstallDelete] on purpose: the ledger in %APPDATA% belongs to the user and is never removed.

[Code]
// In-app update: the program starts this setup with /UPDATE=1 /WAITPID= /APPEXE= /DIR= [/DATADIR=] and closes.
// The setup waits for it, keeps a copy of the old files until the new ones are all in place, puts them back if
// that fails, and starts the program again in either case.
var
  Kept, Installed: Boolean;

function OpenProcess(Access: DWORD; Inherit: BOOL; ProcessId: DWORD): THandle;
  external 'OpenProcess@kernel32.dll stdcall';
function WaitForSingleObject(Handle: THandle; Milliseconds: DWORD): DWORD;
  external 'WaitForSingleObject@kernel32.dll stdcall';
function CloseHandle(Handle: THandle): BOOL;
  external 'CloseHandle@kernel32.dll stdcall';

function IsUpdate(): Boolean;
begin
  Result := ExpandConstant('{param:update|0}') = '1';
end;

procedure WaitForProgram();
var
  Id: Integer;
  Handle: THandle;
begin
  Id := StrToIntDef(ExpandConstant('{param:waitpid|0}'), 0);
  if Id = 0 then exit;
  Handle := OpenProcess($00100000 { SYNCHRONIZE }, False, Id);
  if Handle = 0 then exit; // already gone
  WaitForSingleObject(Handle, 30000);
  CloseHandle(Handle);
end;

function ProgramFolder(): String;
begin
  Result := ExtractFileDir(ExpandConstant('{param:appexe}'));
end;

// Copies the program files (not the uninstaller's) from one folder to another.
function CopyProgram(const FromDir, ToDir: String): Boolean;
var
  Found: TFindRec;
begin
  Result := ForceDirectories(ToDir);
  if Result and FindFirst(FromDir + '\*', Found) then
  try
    repeat
      if (Found.Attributes and FILE_ATTRIBUTE_DIRECTORY = 0) and (Pos('unins', Lowercase(Found.Name)) <> 1) then
        if not FileCopy(FromDir + '\' + Found.Name, ToDir + '\' + Found.Name, False) then
        begin
          Log('Could not copy ' + Found.Name);
          Result := False;
        end;
    until not FindNext(Found);
  finally
    FindClose(Found);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if not IsUpdate() then exit;
  if CurStep = ssInstall then
  begin
    Kept := CopyProgram(ProgramFolder(), ProgramFolder() + '\previous');
    if not Kept then
      RaiseException('The old version could not be kept; nothing was changed.');
  end
  else if CurStep = ssPostInstall then
    Installed := True;
end;

procedure DeinitializeSetup();
var
  Code: Integer;
  Params, DataDir: String;
begin
  if not IsUpdate() or (ExpandConstant('{param:appexe}') = '') then exit;
  // Inno does not bring replaced files back by itself.
  if Kept and not Installed then
    CopyProgram(ProgramFolder() + '\previous', ProgramFolder());
  DelTree(ProgramFolder() + '\previous', True, True, True);

  Params := '';
  DataDir := ExpandConstant('{param:datadir}');
  if DataDir <> '' then Params := '--data "' + DataDir + '"';
  Exec(ExpandConstant('{param:appexe}'), Params, ProgramFolder(), SW_SHOWNORMAL, ewNoWait, Code);
end;

function InitializeSetup(): Boolean;
var
  Release: Cardinal;
begin
  if IsUpdate() then WaitForProgram();
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release)
    and (Release >= 528040);
  if not Result then
    SuppressibleMsgBox('Bu program için Microsoft .NET Framework 4.8 gerekiyor.' + #13#10 +
      'Windows Update ile bilgisayarı güncelleyin ya da Microsoft''un sitesinden ' +
      '.NET Framework 4.8''i kurup bu kurulumu yeniden çalıştırın.', mbCriticalError, MB_OK, IDOK);
end;
