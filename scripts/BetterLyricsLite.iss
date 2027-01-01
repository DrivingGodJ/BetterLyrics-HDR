#ifndef AppVersion
  #define AppVersion "1.0.14.0"
#endif
#ifndef SourceDir
  #error "SourceDir must be defined."
#endif
#ifndef OutputDir
  #error "OutputDir must be defined."
#endif
#ifndef OutputBaseFilename
  #define OutputBaseFilename "BetterLyrics-Lite-" + AppVersion + "-x64-Setup"
#endif
#ifndef LicenseFile
  #define LicenseFile "..\LICENSE"
#endif
#ifndef IconFile
  #define IconFile SourceDir + "\Logo.ico"
#endif
#ifndef MigrateScript
  #define MigrateScript "Migrate-LegacyMsix.ps1"
#endif

[Setup]
AppId={{B9F27C8E-4A31-4D9E-8F14-7D2C5C9A8E14}
AppName=BetterLyrics Lite
AppVersion={#AppVersion}
AppVerName=BetterLyrics Lite {#AppVersion}
AppPublisher=DrivingGodJ
AppPublisherURL=https://github.com/DrivingGodJ/BetterLyrics-HDR
AppSupportURL=https://github.com/DrivingGodJ/BetterLyrics-HDR/releases
DefaultDirName={autopf}\BetterLyrics Lite
DefaultGroupName=BetterLyrics Lite
DisableProgramGroupPage=yes
LicenseFile={#LicenseFile}
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename={#OutputBaseFilename}
SetupIconFile={#IconFile}
UninstallDisplayIcon={app}\Logo.ico
UninstallDisplayName=BetterLyrics Lite
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=force
CloseApplicationsFilter=BetterLyrics.WinUI3.exe
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "removelegacymsix"; Description: "Migrate data and remove legacy MSIX version of BetterLyrics Lite"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#MigrateScript}"; DestDir: "{tmp}"; Flags: deleteafterinstall

[Icons]
Name: "{autoprograms}\BetterLyrics Lite"; Filename: "{app}\BetterLyrics.WinUI3.exe"; IconFilename: "{app}\Logo.ico"
Name: "{autodesktop}\BetterLyrics Lite"; Filename: "{app}\BetterLyrics.WinUI3.exe"; IconFilename: "{app}\Logo.ico"; Tasks: desktopicon

[Registry]
Root: HKA; Subkey: "Software\Classes\betterlyricslite"; ValueType: string; ValueName: ""; ValueData: "URL:BetterLyrics Lite Protocol"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\betterlyricslite"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\betterlyricslite\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\BetterLyrics.WinUI3.exe"" ""%1"""

[Run]
Filename: "{app}\BetterLyrics.WinUI3.exe"; Description: "{cm:LaunchProgram,BetterLyrics Lite}"; Flags: nowait postinstall skipifsilent

[Code]
procedure StopRunningApp();
var
  ResultCode: Integer;
begin
  Exec('taskkill.exe', '/F /T /IM BetterLyrics.WinUI3.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Sleep(500);
end;

procedure RemoveLegacyMsixSafely();
var
  ResultCode: Integer;
  ScriptPath: String;
begin
  ScriptPath := ExpandConstant('{tmp}\Migrate-LegacyMsix.ps1');
  if FileExists(ScriptPath) then
  begin
    Exec('powershell.exe',
      '-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "' + ScriptPath + '"',
      '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopRunningApp();
  Result := '';
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssPostInstall) and WizardIsTaskSelected('removelegacymsix') then
  begin
    RemoveLegacyMsixSafely();
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    StopRunningApp();
  end
  else if CurUninstallStep = usPostUninstall then
  begin
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'BetterLyricsLite');
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run', 'BetterLyricsLite');
  end;
end;
