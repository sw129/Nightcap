; Nightcap installer (Inno Setup 6).
; Build with tools/build-installer.ps1, which publishes the exe first and passes AppVersion / SourceDir.
; Per-user install: no admin rights, goes to %LocalAppData%\Programs\Nightcap.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif
; 1 = exe is self-contained, no runtime check needed
#ifndef SelfContained
  #define SelfContained "0"
#endif

#define AppName "Nightcap"
#define AppExe  "Nightcap.exe"

[Setup]
AppId={{6F1C2B7E-4D3A-4E8B-9C5F-2A7D1E0B8C43}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppName}
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir={#OutputDir}
#if SelfContained == "1"
OutputBaseFilename=Nightcap-{#AppVersion}-win-x64-setup
#else
OutputBaseFilename=Nightcap-{#AppVersion}-win-x64-framework-dependent-setup
#endif
SetupIconFile=..\app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Same mutex as Program.cs: setup/uninstall asks to close a running Nightcap
AppMutex=Local\Nightcap.SingleInstance
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
ru.AutostartTask=Запускать вместе с Windows (свёрнутым в трей)
en.AutostartTask=Start with Windows (minimized to tray)
ru.RuntimeMissing=Для работы Nightcap нужен .NET 10 Desktop Runtime (x64), но он не найден.%n%nОткрыть страницу загрузки? Установку Nightcap можно продолжить и поставить runtime позже.
en.RuntimeMissing=Nightcap needs the .NET 10 Desktop Runtime (x64), which was not found.%n%nOpen the download page? You can continue installing Nightcap and install the runtime later.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "{cm:AutostartTask}"

[Files]
Source: "{#SourceDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; Same value the app writes itself (Platform/Autostart.cs), so the in-app toggle stays in sync
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Nightcap"; ValueData: """{app}\{#AppExe}"" --tray"; Tasks: autostart

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

function DesktopRuntimeInstalled(): Boolean;
var
  FindRec: TFindRec;
begin
  Result := False;
  if FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.*'), FindRec) then
  try
    repeat
      if FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY <> 0 then
      begin
        Result := True;
        Exit;
      end;
    until not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ErrorCode: Integer;
begin
  if (CurStep = ssPostInstall) and ('{#SelfContained}' <> '1') and not WizardSilent() and not DesktopRuntimeInstalled() then
    if MsgBox(CustomMessage('RuntimeMissing'), mbConfirmation, MB_YESNO) = IDYES then
      ShellExec('open', 'https://dotnet.microsoft.com/download/dotnet/10.0', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  // The app may have enabled autostart itself, so always remove the entry
  if CurUninstallStep = usUninstall then
    RegDeleteValue(HKEY_CURRENT_USER, RunKey, 'Nightcap');
end;
