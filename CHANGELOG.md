# Changelog

All notable changes to **Google Calendar Desktop Widget** will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.3.0] - 2026-12-26

### Added
- **Update notifications** (`UpdateChecker.cs`): quietly checks `releases/latest` on GitHub once on startup and once every 24 hours (no telemetry, silent offline fallback).
- **Header update pill & Update Available modal**: shows a compact `↑ vX.Y.Z` pill in the header when a newer version is available, opening a GM3 Light modal with version diff, parsed release notes, **Open Release Page ↗**, **Skip this version** (`skippedUpdateVersion` persisted in `config.json`), and **Later**.
- **Manual update check menu items**: added **Check for Updates / 업데이트 확인** to both the in-widget **`⋮`** menu and the system tray menu (shows an "up to date" snackbar when already current).
- **Windows Installer (`setup.exe`)**: added Inno Setup 6 installer (`installer/GoogleCalendarWidget.iss`, `scripts/package-installer.ps1`) with custom GM3 Light wizard branding, Korean/English UI, per-user install under `%LOCALAPPDATA%\Programs\GoogleCalendarWidget`, safe in-place upgrades preserving user data, and uninstall keep-data default.

## [1.2.3] - 2026-12-26

### Fixed
- **Clean first-run logs**: silenced harmless pre-login `error` entries in `widget.log` (`ical_url_missing`, `bday_fetch: token.dat 없음`, `op=refresh credentials.json 없음`) when no Google account has been connected yet.

## [1.2.2] - 2026-12-26

### Added
- **Inline step-by-step OAuth setup guide**: expanded the **`키 파일 발급 방법 보기` / `How to get your OAuth JSON`** accordion in the Google Account Setup modal with concise per-step instructions alongside each Google Cloud Console link (new project, enable both APIs, External → Publish app to avoid 7-day expiry, Desktop app JSON, unverified warning note, and link to the full README guide). All rows fit cleanly at both `540×435` and `468×468` with no scrolling.

## [1.2.1] - 2026-12-26

### Fixed
- **Adaptive initial window positioning**: removed the hardcoded `(1380, 0)` startup coordinate so first-run launches now position the widget (and its Google Account Setup modal) inside `Screen.PrimaryScreen.WorkingArea` at the top-right corner (`540×435`, scaled down if needed) on `1366×768`, `1440×900`, `1536×864`, and all other laptop displays.
- **Off-screen recovery & display-change clamping**: startup, `ApplyBounds`, and `SystemEvents.DisplaySettingsChanged` now clamp off-screen or partially clipped saved coordinates back inside the active monitor's work area (handling smaller screens and unplugged external monitors while keeping valid multi-monitor placements intact).

## [1.2.0] - 2026-12-26

### Added
- **Dedicated weekday header bar** (`#calWeekdays`) positioned above the monthly grid with Sunday red (`#D93025`) and Saturday blue (`#1A73E8`) styling, keeping 5-row and 6-row months cleanly aligned.
- **3-mode calendar grid setting** (`calendar.gridMode`): choose between `auto` (5–6 rows, default), `only` (current month dates only), and `fixed6` (fixed 6 weeks) from both the in-widget `⋮` menu and the system tray menu.
- **Left and bottom-left live resize grips** (`HTLEFT`, `HTBOTTOMLEFT`) with right-edge-anchored magnetic snapping.

### Changed
- **Unified 6-row typography**: 6-row months now keep the same readable font and pill sizes as 5-row months (`12px` dates, `11px` event pills).
- **Simplified position menu**: removed hardcoded coordinate options from the in-widget `⋮` menu while keeping **Square Size (468×468)**. The system tray's **Default Position & Size** now adapts to the top-right corner of the active monitor's work area (`540×435`).

### Fixed
- **Live window resize clipping and reflow**: cached `SetWindowRgn` updates now run on every resize frame alongside a JavaScript `resize` handler so edges and rows never slice during drag resizing.
- **ClearType text sharpness at arbitrary widths**: GPU layer promotion (`transform: translateZ(0)`) is now applied only during expand/collapse animations (`.widget-shell.animating`), restoring crisp native Windows ClearType rendering at rest.

## [1.1.0] - 2026-12-25

### Added
- **Unified OAuth 2.0 single sign-in** (`GoogleAuthService.cs`): connect both Google Calendar and Google Tasks with one OAuth client JSON, PKCE (`S256`), and a `127.0.0.1` loopback `TcpListener` (no admin rights or URLACL required).
- **Direct Google Calendar REST API sync**: fetches primary calendar events directly when unified OAuth is connected (no private `ical_url.txt` required), while preserving legacy fallback.
- **In-widget Google Account Setup modal** (`⋮ → Google Account Setup...` and system tray menu): auto-opens on first run when unconfigured, centered fixed-height GM3 Light card with smooth CSS accordion and 1-click Google Cloud Console links.
- **Start with Windows toggle** in both the system tray menu and in-widget `⋮` menu (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, automatically cleans up any legacy Startup shortcut).

### Security
- **Windows DPAPI (`CurrentUser`) encryption for all OAuth tokens**: unified `data\oauth_token.dat` and legacy `data\tasks\token.dat` are encrypted at rest. Any pre-existing plaintext `data\tasks\token.json` is automatically migrated and removed on startup.

### Documentation
- Updated `README.md` and `README.ko.md` with step-by-step Google Cloud deep links, **In production (`Publish app`)** instructions to prevent Google's 7-day Testing token expiry, DPAPI encryption details, and the built-in **Start with Windows** toggle.

## [1.0.0] - 2026-12-25

### Added
- Unified Windows desktop widget combining **Google Calendar** and **Google Tasks** in a single WinForms + Edge WebView2 window.
- Two layout modes (`A`: tab switcher, `B`: collapsible side panel) with zero-flicker GPU-composited expand/collapse animation.
- Transparent backing window clipped with `SetWindowRgn` for click-through outside the visible widget card.
- Magnetic edge snapping to screen work area edges and compatible sibling desktop widgets.
- Bilingual UI (**English** / **Korean**) with runtime switching and locale-aware holiday feeds.
- Quick inline event/task creation, task completion with undo snackbar, task deletion, and Google Contacts birthday display (read-only).
- System tray icon and context menu for visibility, layout mode, always-on-top, language, and exit controls.
- Open-source asset set: bundled Apache 2.0 Roboto (`400`/`500`) webfont and original GM3-inspired SVG icons.
- SemVer release pipeline (`VERSION`, `src/AssemblyInfo.cs`, `scripts/fetch-webview2.ps1`, `scripts/package.ps1`, `docs/RELEASE.md`).
