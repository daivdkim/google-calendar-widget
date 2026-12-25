# Changelog

All notable changes to **Google Calendar Desktop Widget** will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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
