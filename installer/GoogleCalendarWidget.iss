#ifndef MyAppVersion
  #define MyAppVersion "1.2.3"
#endif
#ifndef StageDir
  #define StageDir "..\dist\stage"
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif
#ifndef RepoRoot
  #define RepoRoot ".."
#endif

[Setup]
AppId={{6E2CAF33-A372-44BB-B6D2-9D0DDF33DFC9}
AppName=Google Calendar Desktop Widget
AppVersion={#MyAppVersion}
AppVerName=Google Calendar Desktop Widget {#MyAppVersion}
AppPublisher=daivdkim
AppPublisherURL=https://github.com/daivdkim/google-calendar-widget
AppSupportURL=https://github.com/daivdkim/google-calendar-widget/issues
AppUpdatesURL=https://github.com/daivdkim/google-calendar-widget/releases
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\GoogleCalendarWidget
DisableDirPage=yes
UsePreviousAppDir=no
DefaultGroupName=Google Calendar Desktop Widget
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
AppMutex=Local\GoogleCalendarWidgetSingle
CloseApplications=no
OutputDir={#OutputDir}
OutputBaseFilename=GoogleCalendarWidget-v{#MyAppVersion}-setup
SetupIconFile={#RepoRoot}\assets\app.ico
UninstallDisplayIcon={app}\bin\GoogleCalendarWidget.exe
UninstallDisplayName=Google Calendar Desktop Widget
LicenseFile={#RepoRoot}\LICENSE
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
WizardSmallImageFile={#RepoRoot}\installer\wizard-small.bmp
WizardImageFile={#RepoRoot}\installer\wizard-banner.bmp
WizardImageStretch=yes
ShowLanguageDialog=auto

[Languages]
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
korean.DesktopShortcut=바탕화면에 바로가기 만들기
english.DesktopShortcut=Create a desktop shortcut
korean.LaunchProgram=설치 완료 후 Google Calendar Desktop Widget 실행
english.LaunchProgram=Launch Google Calendar Desktop Widget
korean.WebView2Missing=이 앱은 Microsoft Edge WebView2 런타임이 필요합니다.%n%n공식 다운로드 페이지를 여시겠습니까?%n(설치는 계속 진행할 수 있습니다.)
english.WebView2Missing=Microsoft Edge WebView2 Runtime is required to run this app.%n%nOpen the official Microsoft download page now?%n(You can still continue installation.)
korean.UpdateAutoStart=Windows 시작 시 자동 실행 항목이 다른 폴더의 실행 파일을 가리키고 있습니다.%n%n현재:%n%1%n%n새로 설치한 위치로 변경하시겠습니까?%n%2
english.UpdateAutoStart=The Windows startup entry currently points to a different executable:%n%nCurrent:%n%1%n%nUpdate it to the newly installed location?%n%2
korean.DeleteUserDataConfirm=로그인 정보와 설정(data\, userdata\, bin\config.json, 로그)도 함께 삭제하시겠습니까?%n%n'아니요'를 선택하면 남겨 둡니다 (기본값).
english.DeleteUserDataConfirm=Also delete your saved login credentials and settings (data\, userdata\, bin\config.json, logs)?%n%nSelect 'No' to keep them (default).

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopShortcut}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#StageDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Google Calendar Desktop Widget"; Filename: "{app}\bin\GoogleCalendarWidget.exe"; WorkingDir: "{app}\bin"; IconFilename: "{app}\assets\app.ico"
Name: "{autodesktop}\Google Calendar Widget"; Filename: "{app}\bin\GoogleCalendarWidget.exe"; WorkingDir: "{app}\bin"; IconFilename: "{app}\assets\app.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\bin\GoogleCalendarWidget.exe"; WorkingDir: "{app}\bin"; Description: "{cm:LaunchProgram}"; Flags: nowait postinstall skipifsilent

[Code]
const
  WV2_CLIENT_KEY = 'Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  WV2_WOW_KEY    = 'SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  RUN_KEY        = 'Software\Microsoft\Windows\CurrentVersion\Run';
  RUN_VAL_NAME   = 'GoogleCalendarWidget';
  WV2_URL        = 'https://developer.microsoft.com/en-us/microsoft-edge/webview2/';

function IsValidWebView2Version(const Ver: String): Boolean;
begin
  Result := (Ver <> '') and (Ver <> '0.0.0.0');
end;

function IsWebView2Installed(): Boolean;
var
  Ver: String;
begin
  Result := False;
  if RegQueryStringValue(HKLM, WV2_WOW_KEY, 'pv', Ver) and IsValidWebView2Version(Ver) then
  begin
    Result := True;
    Exit;
  end;
  if RegQueryStringValue(HKLM, 'SOFTWARE\' + WV2_CLIENT_KEY, 'pv', Ver) and IsValidWebView2Version(Ver) then
  begin
    Result := True;
    Exit;
  end;
  if RegQueryStringValue(HKCU, 'Software\' + WV2_CLIENT_KEY, 'pv', Ver) and IsValidWebView2Version(Ver) then
  begin
    Result := True;
    Exit;
  end;
end;

function InitializeSetup(): Boolean;
var
  ErrCode: Integer;
begin
  Result := True;
  if not IsWebView2Installed() then
  begin
    if SuppressibleMsgBox(CustomMessage('WebView2Missing'), mbInformation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES then
    begin
      ShellExec('open', WV2_URL, '', '', SW_SHOWNORMAL, ewNoWait, ErrCode);
    end;
  end;
end;

function NormalizeExePath(const Raw: String): String;
var
  S: String;
begin
  S := Trim(Raw);
  if (Length(S) >= 2) and (S[1] = '"') and (S[Length(S)] = '"') then
  begin
    S := Copy(S, 2, Length(S) - 2);
  end;
  Result := Trim(S);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ExistingRaw, ExistingExe, NewExe, PromptMsg: String;
begin
  if CurStep = ssPostInstall then
  begin
    if RegQueryStringValue(HKCU, RUN_KEY, RUN_VAL_NAME, ExistingRaw) then
    begin
      ExistingExe := NormalizeExePath(ExistingRaw);
      NewExe := ExpandConstant('{app}\bin\GoogleCalendarWidget.exe');
      if (ExistingExe <> '') and (CompareText(ExistingExe, NewExe) <> 0) then
      begin
        PromptMsg := FmtMessage(CustomMessage('UpdateAutoStart'), [ExistingExe, NewExe]);
        if SuppressibleMsgBox(PromptMsg, mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES then
        begin
          RegWriteStringValue(HKCU, RUN_KEY, RUN_VAL_NAME, '"' + NewExe + '"');
        end;
      end;
    end;
  end;
end;

function HasUserData(): Boolean;
begin
  Result :=
    DirExists(ExpandConstant('{app}\data')) or
    DirExists(ExpandConstant('{app}\userdata')) or
    FileExists(ExpandConstant('{app}\bin\config.json')) or
    FileExists(ExpandConstant('{app}\bin\widget.log'));
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ExistingRaw, ExistingExe, AppExe: String;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    if RegQueryStringValue(HKCU, RUN_KEY, RUN_VAL_NAME, ExistingRaw) then
    begin
      ExistingExe := NormalizeExePath(ExistingRaw);
      AppExe := ExpandConstant('{app}\bin\GoogleCalendarWidget.exe');
      if (ExistingExe <> '') and (CompareText(ExistingExe, AppExe) = 0) then
      begin
        RegDeleteValue(HKCU, RUN_KEY, RUN_VAL_NAME);
      end;
    end;

    if HasUserData() then
    begin
      if SuppressibleMsgBox(CustomMessage('DeleteUserDataConfirm'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES then
      begin
        if DirExists(ExpandConstant('{app}\data')) then
          DelTree(ExpandConstant('{app}\data'), True, True, True);
        if DirExists(ExpandConstant('{app}\userdata')) then
          DelTree(ExpandConstant('{app}\userdata'), True, True, True);
        if FileExists(ExpandConstant('{app}\bin\config.json')) then
          DeleteFile(ExpandConstant('{app}\bin\config.json'));
        if FileExists(ExpandConstant('{app}\bin\widget.log')) then
          DeleteFile(ExpandConstant('{app}\bin\widget.log'));
        RemoveDir(ExpandConstant('{app}\bin'));
        RemoveDir(ExpandConstant('{app}'));
      end;
    end;
  end;
end;
