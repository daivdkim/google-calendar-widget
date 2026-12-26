@echo off
setlocal
set "ROOT=%~dp0"
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if not exist "%ROOT%bin" mkdir "%ROOT%bin"
if not exist "%ROOT%bin\Microsoft.Web.WebView2.Core.dll" (
  echo [ERROR] Missing WebView2 SDK DLLs in bin\.
  echo Run: powershell -ExecutionPolicy Bypass -File "%ROOT%scripts\fetch-webview2.ps1"
  exit /b 1
)
if not exist "%ROOT%bin\app.ico" copy /Y "%ROOT%assets\app.ico" "%ROOT%bin\app.ico" >nul

"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /win32icon:"%ROOT%assets\app.ico" /out:"%ROOT%bin\GoogleCalendarWidget.exe" ^
  /r:System.Windows.Forms.dll ^
  /r:System.Drawing.dll ^
  /r:System.Web.Extensions.dll ^
  /r:System.Security.dll ^
  /r:"%ROOT%bin\Microsoft.Web.WebView2.Core.dll" ^
  /r:"%ROOT%bin\Microsoft.Web.WebView2.WinForms.dll" ^
  "%ROOT%src\AssemblyInfo.cs" ^
  "%ROOT%src\GoogleAuthService.cs" ^
  "%ROOT%src\UpdateChecker.cs" ^
  "%ROOT%src\Program.cs" ^
  "%ROOT%src\SnapWidgetForm.cs" ^
  "%ROOT%src\TasksService.cs" ^
  "%ROOT%src\CalendarForm.cs"
exit /b %ERRORLEVEL%
