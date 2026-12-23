#ifndef AppVersion
  #error AppVersion must be passed on the ISCC command line
#endif
#ifndef PublishDir
  #error PublishDir must be passed on the ISCC command line
#endif
#ifndef OutputPath
  #error OutputPath must be passed on the ISCC command line
#endif

#ifndef SetupArchitectures
  #define SetupArchitectures "x64compatible"
#endif
#ifndef SetupSuffix
  #define SetupSuffix ""
#endif

[Setup]
AppId={{7589DCE7-82AE-4EA3-98EC-2F1BA4F57AA6}
AppName=KHCA 2026
AppVerName=KHCA 2026 {#DisplayVersion}
AppVersion={#AppVersion}
AppPublisher=KHCA 2026 프로젝트
DefaultDirName={localappdata}\Programs\KHCA 2026
DefaultGroupName=KHCA 2026
DisableDirPage=no
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed={#SetupArchitectures}
MinVersion=10.0
AppMutex=Local\KHCA.2026.Setup
CloseApplications=yes
RestartApplications=no
ChangesAssociations=yes
UninstallDisplayIcon={app}\KHCA-2026.exe
SetupIconFile=..\dotnet\Desktop2026\khca-2026.ico
VersionInfoVersion={#BinaryVersion}
VersionInfoTextVersion={#AppVersion}
VersionInfoProductTextVersion={#AppVersion}
OutputDir={#OutputPath}
OutputBaseFilename=KHCA-2026-Setup-{#AppVersion}{#SetupSuffix}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[Tasks]
Name: "desktopicon"; Description: "바탕화면에 바로가기 만들기"
Name: "startmenuicon"; Description: "시작 메뉴에 바로가기 만들기"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userdesktop}\KHCA 2026"; Filename: "{app}\KHCA-2026.exe"; Tasks: desktopicon
Name: "{userprograms}\KHCA 2026"; Filename: "{app}\KHCA-2026.exe"; Tasks: startmenuicon

[Run]
Filename: "{app}\KHCA-2026.exe"; Description: "KHCA 2026 실행"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Registry]
Root: HKCU; Subkey: "Software\Classes\KHCA.2026.Project"; ValueType: string; ValueData: "KHCA 2026 분석 프로젝트"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\KHCA.2026.Project\DefaultIcon"; ValueType: string; ValueData: """{app}\KHCA-2026.exe"",0"
Root: HKCU; Subkey: "Software\Classes\KHCA.2026.Project\shell\open\command"; ValueType: string; ValueData: """{app}\KHCA-2026.exe"" ""%1"""
Root: HKCU; Subkey: "Software\Classes\KHCA.2026.Exchange"; ValueType: string; ValueData: "KHCS 분석 파일"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\KHCA.2026.Exchange\DefaultIcon"; ValueType: string; ValueData: """{app}\KHCA-2026.exe"",0"
Root: HKCU; Subkey: "Software\Classes\KHCA.2026.Exchange\shell\open\command"; ValueType: string; ValueData: """{app}\KHCA-2026.exe"" ""%1"""
Root: HKCU; Subkey: "Software\Classes\.khca26"; ValueType: string; ValueData: "KHCA.2026.Project"; Check: MaySetDefault('.khca26')
Root: HKCU; Subkey: "Software\Classes\.khcm26"; ValueType: string; ValueData: "KHCA.2026.Project"; Check: MaySetDefault('.khcm26')
Root: HKCU; Subkey: "Software\Classes\.khcs"; ValueType: string; ValueData: "KHCA.2026.Exchange"; Check: MaySetDefault('.khcs')
Root: HKCU; Subkey: "Software\Classes\.khca26\OpenWithProgids"; ValueType: string; ValueName: "KHCA.2026.Project"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\.khcm26\OpenWithProgids"; ValueType: string; ValueName: "KHCA.2026.Project"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\.khcs\OpenWithProgids"; ValueType: string; ValueName: "KHCA.2026.Exchange"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\KHCA\2026\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "KHCA 2026"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\KHCA\2026\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "2026 도로용량편람 분석 프로젝트 열기"
Root: HKCU; Subkey: "Software\KHCA\2026\Capabilities\FileAssociations"; ValueType: string; ValueName: ".khca26"; ValueData: "KHCA.2026.Project"
Root: HKCU; Subkey: "Software\KHCA\2026\Capabilities\FileAssociations"; ValueType: string; ValueName: ".khcm26"; ValueData: "KHCA.2026.Project"
Root: HKCU; Subkey: "Software\KHCA\2026\Capabilities\FileAssociations"; ValueType: string; ValueName: ".khcs"; ValueData: "KHCA.2026.Exchange"
Root: HKCU; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "KHCA 2026"; ValueData: "Software\KHCA\2026\Capabilities"; Flags: uninsdeletevalue

[Code]
function MaySetDefault(const Ext: String): Boolean;
var Current: String;
begin
  Result := not RegQueryStringValue(HKCR, Ext, '', Current) or (Current = '');
end;

procedure RemoveDefault(const Ext, ProgID: String);
var Key, Current: String;
begin
  Key := 'Software\Classes\' + Ext;
  if RegQueryStringValue(HKCU, Key, '', Current) and (Current = ProgID) then
    RegDeleteValue(HKCU, Key, '');
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if Step = usUninstall then begin
    RemoveDefault('.khca26', 'KHCA.2026.Project');
    RemoveDefault('.khcm26', 'KHCA.2026.Project');
    RemoveDefault('.khcs', 'KHCA.2026.Exchange');
  end;
end;

procedure CurStepChanged(Step: TSetupStep);
begin
  if Step = ssPostInstall then begin
    if not WizardIsTaskSelected('desktopicon') then
      DeleteFile(ExpandConstant('{userdesktop}\KHCA 2026.lnk'));
    if not WizardIsTaskSelected('startmenuicon') then
      DeleteFile(ExpandConstant('{userprograms}\KHCA 2026.lnk'));
  end;
end;
