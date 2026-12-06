#ifndef AppVersion
  #define AppVersion "0.10.1"
#endif

[Setup]
AppId={{B80D8B77-5F0A-4EEB-93D6-7C9A3677A7B1}
AppName=Nexa Island
AppVersion={#AppVersion}
AppPublisher=Legendary Network
DefaultDirName={localappdata}\Programs\NexaIsland
DefaultGroupName=Nexa Island
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\dist\installer
OutputBaseFilename=NexaIsland-Setup-{#AppVersion}
SetupIconFile=..\NexaIsland\Assets\nexa.ico
UninstallDisplayIcon={app}\NexaIsland.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Tasks]
Name: "autostart"; Description: "Khởi động Nexa Island cùng Windows"; GroupDescription: "Tùy chọn:"; Flags: unchecked
Name: "desktopicon"; Description: "Tạo lối tắt trên màn hình nền"; GroupDescription: "Tùy chọn:"; Flags: unchecked

[Files]
Source: "..\NexaIsland\publish\NexaIsland.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Nexa Island"; Filename: "{app}\NexaIsland.exe"
Name: "{autodesktop}\Nexa Island"; Filename: "{app}\NexaIsland.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "NexaIsland"; ValueData: """{app}\NexaIsland.exe"" --startup"; Tasks: autostart; Flags: uninsdeletevalue

[Run]
Filename: "{app}\NexaIsland.exe"; Description: "Mở Nexa Island"; Flags: postinstall nowait skipifsilent

[Code]
var
  DeleteUserData: Boolean;

function InitializeUninstall(): Boolean;
begin
  DeleteUserData := MsgBox(
    'Bạn có muốn xóa cả dữ liệu và cài đặt tại LocalAppData\NexaIsland không? Chọn No để giữ lại dữ liệu.',
    mbConfirmation, MB_YESNO) = IDYES;
  Result := True;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataPath: String;
begin
  if CurUninstallStep = usUninstall then
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'NexaIsland');

  if (CurUninstallStep = usPostUninstall) and DeleteUserData then
  begin
    DataPath := ExpandConstant('{localappdata}\NexaIsland');
    if DirExists(DataPath) then
      DelTree(DataPath, True, True, True);
  end;
end;
