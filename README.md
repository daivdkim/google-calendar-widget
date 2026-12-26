<p align="center">
  <img src="assets/app-icon.png" width="72" height="72" alt="Google Calendar Desktop Widget icon" />
</p>

# Google Calendar Desktop Widget
> Lightweight Windows desktop widget for Google Calendar & Tasks, built with WinForms and Edge WebView2.

**English** | [한국어](README.ko.md)

A fast, minimal desktop widget that brings **Google Calendar** and **Google Tasks** directly to your Windows desktop with a Material 3 (GM3 Light) design, click-through transparent backing, smooth panel animations, and magnetic window snapping. Everything runs locally on your machine with no telemetry or intermediary servers.

<p align="center">
  <img src="docs/preview.png" alt="Google Calendar Desktop Widget preview (Calendar and Tasks side-by-side)" width="840" />
</p>

## Installing / Getting started

**Requirements**
- Windows 10 or Windows 11 (x64)
- [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) (preinstalled on Windows 11 and most Windows 10 PCs)
- .NET Framework 4.x (built into Windows)

Download the latest release from [GitHub Releases](https://github.com/daivdkim/google-calendar-widget/releases):

#### Option 1 — Windows Installer (`setup.exe`, Recommended)
Run `GoogleCalendarWidget-v1.3.0-setup.exe`. It installs per-user under `%LOCALAPPDATA%\Programs\GoogleCalendarWidget` (no administrator rights required), creates a Start Menu shortcut (plus an optional Desktop shortcut), and supports seamless in-place updates that preserve `bin\config.json`, `data\`, and `userdata\`. When uninstalling, you can choose whether to keep or remove your saved login and settings (defaults to **Keep**).

#### Option 2 — Portable ZIP (`win-x64.zip`)
Extract `GoogleCalendarWidget-v1.3.0-win-x64.zip` to a permanent folder and run `launch.cmd` (or `bin\GoogleCalendarWidget.exe`).

```shell
# Extract GoogleCalendarWidget-v1.3.0-win-x64.zip to a folder of your choice, then:
launch.cmd
```

- **Updating the ZIP version:** Close the running widget first, then extract the new version **over the same folder** so your `data\`, `userdata\`, and `bin\config.json` are preserved.
- **Migrating from ZIP to `setup.exe`:** Install `setup.exe`, close the widget if it launched, then copy `data\` and `bin\config.json` from your old ZIP folder into `%LOCALAPPDATA%\Programs\GoogleCalendarWidget\` (keep `userdata\` optional — it's only WebView2 cache).

On launch, a tray icon appears in the Windows notification area and the widget opens on your desktop. Because release builds and the installer are not code-signed, Windows SmartScreen may show a warning on first run — click **More info → Run anyway** if you trust the downloaded release.

To start automatically with Windows, toggle **Start with Windows** from either the in-widget **`⋮`** menu or the system tray icon menu.

### Initial Configuration

All credentials and tokens stay strictly on your local disk under `data\` (excluded from Git and release zips). Every stored OAuth token is encrypted with **Windows DPAPI (`CurrentUser`)** so no plaintext token file is left on disk:

```text
GoogleCalendarWidget/
└── data/
    ├── oauth_client.json        # Unified OAuth 2.0 Desktop client JSON (Calendar + Tasks)
    └── oauth_token.dat          # DPAPI-encrypted refresh/access token (auto-created on sign-in)
```

> Legacy per-service paths (`data\calendar\token.dat`, `data\tasks\token.dat`) are still supported as a fallback; any old plaintext `data\tasks\token.json` is automatically migrated to DPAPI-encrypted `data\tasks\token.dat` and removed.

#### Step 1 — Create a Google Cloud Project
- Open **[Create a new project](https://console.cloud.google.com/projectcreate)** in Google Cloud Console, name it (e.g. `calendar-widget`), and click **Create**.

#### Step 2 — Enable Required APIs
Make sure your new project is selected at the top bar, then enable both APIs:
- **[Google Calendar API](https://console.cloud.google.com/apis/library/calendar-json.googleapis.com)** → click **Enable**
- **[Google Tasks API](https://console.cloud.google.com/apis/library/tasks.googleapis.com)** → click **Enable**

#### Step 3 — Configure OAuth Consent Screen & Switch to Production (Important!)
- Open **[OAuth consent screen](https://console.cloud.google.com/apis/credentials/consent)**.
- Choose **External**, fill in an app name and your email address, and save.
- **Change Publishing status to `In production` (click `Publish app`).**
  - **Why:** Leaving it in **Testing** causes Google to expire your login **every 7 days**.
  - For personal use, you do **not** need to submit for Google app verification — when signing in with your own Google account, click **Advanced → Go to `<your app>` (unsafe)** once.

#### Step 4 — Create Desktop OAuth Credentials
- Open **[Create OAuth client ID](https://console.cloud.google.com/apis/credentials/oauthclient)** (or **[Credentials](https://console.cloud.google.com/apis/credentials)** → **+ Create Credentials → OAuth client ID**).
- Select Application type: **Desktop app**, click **Create**, and download the JSON file.

#### Step 5 — Sign In Inside the Widget
- Launch the widget and open **`⋮` → Google Account Setup...** (auto-opens on first run).
- Select the downloaded JSON file, then click **Sign in with Google** to complete the single unified login (Calendar, Tasks, and Birthdays sync automatically — no `ical_url.txt` required).

> **Security:** Never share your OAuth JSON files, encrypted `*.dat` tokens, or private iCal URL publicly.

## Developing

Clone the repository and download the official Microsoft WebView2 SDK DLLs from NuGet (binary SDK files are intentionally not committed to Git):

```powershell
git clone https://github.com/daivdkim/google-calendar-widget.git
cd google-calendar-widget
powershell -ExecutionPolicy Bypass -File scripts\fetch-webview2.ps1
```

This downloads the `Microsoft.Web.WebView2` NuGet package to a temporary folder, copies `Microsoft.Web.WebView2.Core.dll`, `Microsoft.Web.WebView2.WinForms.dll`, and `WebView2Loader.dll` into `bin\`, and cleans up the temp directory.

### Building

No Visual Studio solution is required — the widget compiles directly with the built-in 64-bit .NET Framework 4.0 `csc.exe` compiler:

```cmd
build.cmd
```

This compiles `src\AssemblyInfo.cs`, `src\GoogleAuthService.cs`, `src\UpdateChecker.cs`, `src\Program.cs`, `src\SnapWidgetForm.cs`, `src\TasksService.cs`, and `src\CalendarForm.cs` into `bin\GoogleCalendarWidget.exe`. Because it targets `csc.exe` 4.0, keep all C# source files compatible with **C# 5 syntax** (avoid `?.`, string interpolation `$""`, and expression-bodied members).

Changes under `www\` (HTML/CSS/JS/SVG) do not require a rebuild — restart `GoogleCalendarWidget.exe` to apply them.

### Deploying / Publishing

Version management uses [`VERSION`](VERSION) (SemVer `X.Y.Z`) as the single source of truth alongside [`CHANGELOG.md`](CHANGELOG.md).

```powershell
# 1. Bump VERSION (e.g. 1.2.1 or 1.3.0) and update CHANGELOG.md
# 2. Stop the running widget, sync AssemblyInfo.cs, build, and create both release artifacts:
Stop-Process -Name GoogleCalendarWidget -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 600
powershell -ExecutionPolicy Bypass -File scripts\package.ps1
powershell -ExecutionPolicy Bypass -File scripts\package-installer.ps1 -SkipBuild

# 3. Commit, tag, and publish the GitHub Release:
git add VERSION CHANGELOG.md src/AssemblyInfo.cs
git commit -m "chore(release): v1.2.1"
git tag -a v1.2.1 -m "Release v1.2.1"
git push origin main --tags
gh release create v1.2.1 dist\GoogleCalendarWidget-v1.2.1-setup.exe dist\GoogleCalendarWidget-v1.2.1-win-x64.zip --title "v1.2.1" --notes "See CHANGELOG.md for details."
```

`scripts\package.ps1` updates `src\AssemblyInfo.cs`, compiles `bin\GoogleCalendarWidget.exe`, builds a clean `dist\GoogleCalendarWidget-v<VERSION>-win-x64.zip` excluding all personal files (`data\`, `userdata\`, `config.json`, `widget.log`, `HANDOFF.md`), and prints its SHA-256 hash. `scripts\package-installer.ps1` packages the exact same clean payload into `dist\GoogleCalendarWidget-v<VERSION>-setup.exe` using Inno Setup 6 (`ISCC.exe`). See [docs/RELEASE.md](docs/RELEASE.md) for the full checklist.

## Features

- **Real-time two-way sync**: events and tasks created or checked off on your desktop automatically sync via your Google account with Google Calendar & Tasks on web and mobile (Android / iOS)
- **Unified Calendar & Tasks view** with two modes: tab switcher (**A**) and collapsible side panel (**B**)
- **Dedicated weekday header bar & 3-mode calendar grid**: switch between **Auto (5–6 rows)**, **Current Month Only**, and **Fixed 6 Weeks** with unified 6-row typography (`12px` dates, `11px` event pills)
- **Multi-direction live window resize & magnetic snapping**: drag left, bottom-left, right, bottom-right, or bottom edges, snap cleanly to screen work-area edges and sibling widgets, use the **Square Size (`468×468`)** preset, or reset to the active monitor's top-right corner
- **Zero-flicker animations & crisp ClearType text**: constant-size transparent backing window + `SetWindowRgn` click-through clipping with animation-only GPU layer promotion
- **Inline creation & quick task management**: add events/tasks from any date, toggle completion with undo snackbar, delete tasks
- **Unified OAuth 2.0 single sign-in & DPAPI encryption**: in-widget setup modal, loopback `127.0.0.1` PKCE login, and Windows DPAPI (`CurrentUser`) token encryption — zero telemetry, strictly local
- **Bilingual UI**: instant **English / Korean** switching with locale-appropriate public holiday feeds
- **Google Contacts birthdays**: displayed automatically (read-only)
- **Update notifications**: checks GitHub Releases once daily (no telemetry), showing a subtle header pill (`↑ vX.Y.Z`), bilingual Update Available modal with release notes & skip option, and manual **Check for Updates** in both `⋮` and tray menus
- **System tray & menu controls**: show/hide, layout mode, calendar grid mode, always-on-top, **Start with Windows**, language, position reset, Google Account Setup, check for updates, exit

## Configuration

Runtime settings are saved automatically in `bin\config.json` (created on first run, ignored by Git).

#### `lang`
Type: `String` (`"ko"` | `"en"`)  
Default: `"ko"`

Controls the UI language and holiday calendar feed. Can also be switched at runtime from the system tray menu or the widget's `⋮` menu.

#### `calendar.layoutMode`
Type: `String` (`"A"` | `"B"`)  
Default: `"A"`

`"A"` switches between Calendar and Tasks inside a single card. `"B"` adds a collapsible side panel to view Calendar and Tasks side-by-side.

#### `calendar.activeTab`
Type: `String` (`"calendar"` | `"tasks"`)  
Default: `"calendar"`

The active view shown when `layoutMode` is `"A"`.

#### `calendar.sideOpen`
Type: `Boolean`  
Default: `true`

Whether the Tasks side panel is expanded when `layoutMode` is `"B"`.

#### `calendar.sidePanelWidth`
Type: `Number` (clamped to `240`–`420`)  
Default: `280`

Width in pixels of the collapsible Tasks side panel.

#### `calendar.gridMode`
Type: `String` (`"auto"` | `"only"` | `"fixed6"`)  
Default: `"auto"`

Controls which rows are shown in the monthly calendar grid: `"auto"` (5–6 rows as needed), `"only"` (current month only, blank out-of-month cells), or `"fixed6"` (always 6 weeks). Can be switched at runtime from the widget's `⋮` menu or the system tray menu.

#### `calendar.x`, `calendar.y`, `calendar.w`, `calendar.h`
Type: `Number`  
Default: Auto-positioned at top-right of primary screen, `540×435`

Saved window position and base size in screen pixels. Automatically clamped inside the visible work area if a saved position becomes off-screen after changing resolution or unplugging a monitor.

#### `calendar.topMost` / `calendar.visible`
Type: `Boolean`  
Default: `false` / `true`

Controls always-on-top behavior and initial visibility.

Example `bin\config.json`:

```json
{
  "lang": "en",
  "calendar": {
    "layoutMode": "A",
    "activeTab": "calendar",
    "sideOpen": true,
    "sidePanelWidth": 280,
    "gridMode": "auto",
    "topMost": false,
    "visible": true
  }
}
```

## Contributing

If you'd like to contribute, please fork the repository and use a feature branch. Pull requests are warmly welcome!

- Keep C# code compatible with **C# 5** (`csc.exe` 4.0).
- Never commit files under `data/`, `userdata/`, `bin/*.log`, or `bin/config.json`.
- Design tokens are documented in [docs/design_system.md](docs/design_system.md) and defined in [www/shared/tokens.css](www/shared/tokens.css).
- Release workflow is documented in [docs/RELEASE.md](docs/RELEASE.md).

## Links

- Repository: https://github.com/daivdkim/google-calendar-widget
- Releases: https://github.com/daivdkim/google-calendar-widget/releases
- Issue tracker: https://github.com/daivdkim/google-calendar-widget/issues
  - Please do not post API keys, OAuth JSON files, or personal calendar feeds in public issues.
- Changelog: [CHANGELOG.md](CHANGELOG.md)
- Release Guide: [docs/RELEASE.md](docs/RELEASE.md)
- Design System: [docs/design_system.md](docs/design_system.md)

## Licensing

The code in this project is licensed under the [MIT License](LICENSE).

**Third-party attributions**
- **Roboto** webfont (`www/calendar/assets/fonts/Roboto-*.woff2`) — Apache License 2.0
- **Microsoft Edge WebView2 SDK** (fetched via `scripts/fetch-webview2.ps1`) — Microsoft Software License Terms

**Disclaimer**  
This is an unofficial personal open-source project and is not affiliated with, endorsed by, or sponsored by Google LLC. Google Calendar and Google Tasks are trademarks of Google LLC.
