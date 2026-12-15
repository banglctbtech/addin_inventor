; Kickstart Inventor Tools — Inno Setup 6.3+
; Compiled by scripts/Build-Installer.ps1 (ISCC). Do not compile without a staged bundle.
;
; Command-line defines (passed by the build script):
;   /DStagingDir=<abs path to KickstartInventor.bundle>
;   /DOutputDir=<abs path to dist>

#ifndef MyAppName
  #define MyAppName "Kickstart Inventor Tools"
#endif
#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#ifndef MyAppPublisher
  #define MyAppPublisher "Kickstart"
#endif
#ifndef StagingDir
  #define StagingDir "..\dist\stage\KickstartInventor.bundle"
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif
#ifndef SkipDotNetCheck
  #define SkipDotNetCheck "0"
#endif

[Setup]
AppId={{B7E4C2A1-8F3D-4E91-9A2B-5C6D7E8F9A0B}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppCopyright=Copyright (C) {#MyAppPublisher}
DefaultDirName={commonappdata}\Autodesk\ApplicationPlugins\KickstartInventor.bundle
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir={#OutputDir}
OutputBaseFilename=InventorAddin-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={sys}\shell32.dll,4
UsePreviousAppDir=yes
AllowCancelDuringInstall=yes
CloseApplications=no
RestartIfNeededByRun=no
LanguageDetectionMethod=uilanguage
ShowLanguageDialog=no
; Always overwrite previous bundle files.
SetupLogging=yes

[Languages]
Name: "vietnamese"; MessagesFile: "compiler:Languages\Vietnamese.isl"

[CustomMessages]
vietnamese.InventorMissing=Không tìm thấy Autodesk Inventor 2026 trên máy này.%n%nAdd-in chỉ hoạt động với Inventor 2026. Bạn vẫn có thể cài đặt, nhưng hãy cài Inventor 2026 trước khi sử dụng.
vietnamese.InventorRunning=Inventor đang chạy. Hãy đóng Autodesk Inventor rồi bấm OK để tiếp tục (hoặc Cancel để thoát).
vietnamese.DotNetMissing=Không tìm thấy .NET 8 Desktop Runtime (x64).%n%nAdd-in cần runtime này để Inventor tải được. Bạn có muốn mở trang tải .NET 8 không?
vietnamese.FinishedHint=Cài đặt xong. Hãy khởi động lại Autodesk Inventor 2026 và mở tab ribbon Kickstart.

[Files]
; Staged ApplicationPlugins bundle: PackageContents.xml at bundle root, binaries in Contents\.
Source: "{#StagingDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[UninstallDelete]
; Remove leftover config/logs so uninstall is complete.
Type: filesandordirs; Name: "{app}"

[Code]
function Inventor2026InstallDir: String;
begin
  Result := ExpandConstant('{commonpf64}\Autodesk\Inventor 2026');
end;

function Inventor2026Found: Boolean;
var
  Installed: String;
begin
  Result := DirExists(Inventor2026InstallDir);
  if not Result then
    Result := FileExists(Inventor2026InstallDir + '\Bin\Inventor.exe');
  if not Result then
    Result := RegQueryStringValue(HKLM64,
      'SOFTWARE\Autodesk\Inventor\RegistryVersion 30.0',
      'InventorLocation', Installed) and DirExists(Installed);
  if not Result then
    Result := RegKeyExists(HKLM64, 'SOFTWARE\Autodesk\Inventor\RegistryVersion 30.0');
end;

function InventorProcessRunning: Boolean;
var
  Locator: Variant;
  Service: Variant;
  Processes: Variant;
begin
  Result := False;
  try
    Locator := CreateOleObject('WBEMScripting.SWbemLocator');
    Service := Locator.ConnectServer('', 'root\CIMV2', '', '');
    Processes := Service.ExecQuery('SELECT Name FROM Win32_Process WHERE Name="Inventor.exe"');
    Result := (not VarIsNull(Processes)) and (Processes.Count > 0);
  except
    Result := FindWindowByWindowName('Autodesk Inventor Professional 2026') <> 0;
  end;
end;

function DotNet8DesktopInstalled: Boolean;
var
  Versions: TArrayOfString;
  I: Integer;
  SharedDir: String;
  FindRec: TFindRec;
begin
  Result := False;
  if RegGetSubkeyNames(HKLM64,
      'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App',
      Versions) then
  begin
    for I := 0 to GetArrayLength(Versions) - 1 do
    begin
      if Copy(Versions[I], 1, 2) = '8.' then
      begin
        Result := True;
        Exit;
      end;
    end;
  end;

  SharedDir := ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App');
  if DirExists(SharedDir) and FindFirst(SharedDir + '\8.*', FindRec) then
  begin
    try
      Result := True;
    finally
      FindClose(FindRec);
    end;
  end;
end;

function InitializeSetup(): Boolean;
var
  ErrorCode: Integer;
  SkipNet: Boolean;
begin
  Result := True;
  SkipNet := ('{#SkipDotNetCheck}' = '1');

  if InventorProcessRunning then
  begin
    if MsgBox(CustomMessage('InventorRunning'), mbConfirmation, MB_OKCANCEL) = IDCANCEL then
    begin
      Result := False;
      Exit;
    end;
  end;

  if not Inventor2026Found then
    MsgBox(CustomMessage('InventorMissing'), mbError, MB_OK);

  if (not SkipNet) and (not DotNet8DesktopInstalled) then
  begin
    if MsgBox(CustomMessage('DotNetMissing'), mbConfirmation, MB_YESNO) = IDYES then
      ShellExec('open',
        'https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe',
        '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssDone then
    MsgBox(CustomMessage('FinishedHint'), mbInformation, MB_OK);
end;
