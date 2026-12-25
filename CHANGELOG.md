# Changelog

All notable changes to **Google Calendar Desktop Widget** will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Planned
- Unified single OAuth 2.0 credential setup (Calendar API + Tasks API) with first-run onboarding UI.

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
