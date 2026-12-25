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
- Microsoft Edge WebView2 Runtime (preinstalled on Windows 11 and most Windows 10 PCs)
- .NET Framework 4.x (built into Windows)

Download the latest release archive from [GitHub Releases](https://github.com/daivdkim/google-calendar-widget/releases), extract it to a permanent folder, and run `launch.cmd` (or `bin\GoogleCalendarWidget.exe`).

```shell
# Extract GoogleCalendarWidget-v1.0.0-win-x64.zip to a folder of your choice, then:
launch.cmd
```

On launch, a tray icon appears in the Windows notification area and the widget opens on your desktop. Because release builds are not code-signed, Windows SmartScreen may show a warning on first launch — click **More info → Run anyway** if you trust the downloaded release.

To start automatically with Windows, create a shortcut to `bin\GoogleCalendarWidget.exe` inside:
`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`

### Initial Configuration

All credentials and tokens stay strictly on your local disk under `data\` (which is excluded from Git and release zips). Create the following directory structure inside the app folder:

```text
GoogleCalendarWidget/
└── data/
    ├── calendar/
    │   ├── client_secret.json   # Google Cloud OAuth 2.0 Desktop client JSON (Calendar API)
    │   ├── token.dat            # Existing DPAPI-encrypted refresh token payload
    │   └── ical_url.txt         # Secret address in iCal format from Google Calendar settings
    └── tasks/
        ├── credentials.json     # Google Cloud OAuth 2.0 Desktop client JSON (Tasks API)
        └── token.json           # OAuth token JSON with access_token / refresh_token
```

1. In [Google Cloud Console](https://console.cloud.google.com/), create a project and enable **Google Calendar API** and **Google Tasks API**.
2. Configure the OAuth consent screen (External, add your Google account as a test user).
3. Create **Desktop app** OAuth 2.0 client credentials and save the downloaded JSON as `data\calendar\client_secret.json` and `data\tasks\credentials.json`.
4. In Google Calendar web settings → select your calendar → **Integrate calendar**, copy the **Secret address in iCal format**, and save it as a single line in `data\calendar\ical_url.txt`.

> **Note:** `v1.0.0` does not yet include an interactive first-run OAuth browser sign-in wizard; a unified single-OAuth onboarding flow is planned for a future minor release (see [CHANGELOG.md](CHANGELOG.md)).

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

This compiles `src\AssemblyInfo.cs`, `src\Program.cs`, `src\SnapWidgetForm.cs`, `src\TasksService.cs`, and `src\CalendarForm.cs` into `bin\GoogleCalendarWidget.exe`. Because it targets `csc.exe` 4.0, keep all C# source files compatible with **C# 5 syntax** (avoid `?.`, string interpolation `$""`, and expression-bodied members).

Changes under `www\` (HTML/CSS/JS/SVG) do not require a rebuild — restart `GoogleCalendarWidget.exe` to apply them.

### Deploying / Publishing

Version management uses [`VERSION`](VERSION) (SemVer `X.Y.Z`) as the single source of truth alongside [`CHANGELOG.md`](CHANGELOG.md).

```powershell
# 1. Bump VERSION (e.g. 1.0.1 or 1.1.0) and update CHANGELOG.md
# 2. Stop the running widget, sync AssemblyInfo.cs, build, and create the release zip:
Stop-Process -Name GoogleCalendarWidget -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 600
powershell -ExecutionPolicy Bypass -File scripts\package.ps1

# 3. Commit, tag, and publish the GitHub Release:
git add VERSION CHANGELOG.md src/AssemblyInfo.cs
git commit -m "chore(release): v1.0.1"
git tag -a v1.0.1 -m "Release v1.0.1"
git push origin main --tags
gh release create v1.0.1 dist\GoogleCalendarWidget-v1.0.1-win-x64.zip --title "v1.0.1" --notes "See CHANGELOG.md for details."
```

`scripts\package.ps1` updates `src\AssemblyInfo.cs`, compiles `bin\GoogleCalendarWidget.exe`, builds a clean `dist\GoogleCalendarWidget-v<VERSION>-win-x64.zip` excluding all personal files (`data\`, `userdata\`, `config.json`, `widget.log`, `HANDOFF.md`), and prints its SHA-256 hash. See [docs/RELEASE.md](docs/RELEASE.md) for the full checklist.

## Features

- **Real-time two-way sync**: events and tasks created or checked off on your desktop automatically sync via your Google account with Google Calendar & Tasks on web and mobile (Android / iOS)
- **Unified Calendar & Tasks view** with two modes: tab switcher (**A**) and collapsible side panel (**B**)
- **Zero-flicker expand/collapse animation** using a constant-size transparent backing window + `SetWindowRgn` click-through clipping
- **Magnetic snapping** to screen work-area edges and compatible sibling desktop widgets
- **Inline creation & quick task management**: add events/tasks from any date, toggle completion with undo snackbar, delete tasks
- **Bilingual UI**: instant **English / Korean** switching with locale-appropriate public holiday feeds
- **Google Contacts birthdays**: displayed automatically (read-only)
- **System tray controls**: show/hide, switch layout mode, toggle always-on-top, change language, exit
- **Privacy-first**: zero telemetry, zero external backend servers — communicates only with Google APIs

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

#### `calendar.x`, `calendar.y`, `calendar.w`, `calendar.h`
Type: `Number`  
Default: `1380`, `0`, `540`, `422`

Saved window position and base size in screen pixels.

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
    "x": 1380,
    "y": 0,
    "w": 540,
    "h": 422,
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
