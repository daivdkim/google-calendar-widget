# Version-Up & Release Guide

This document defines the repeatable release process for **Google Calendar Desktop Widget** using [Semantic Versioning (SemVer)](https://semver.org/) and `scripts/package.ps1`.

## 1. Versioning Rules (`MAJOR.MINOR.PATCH`)

| Segment | When to bump | Example |
|---|---|---|
| `MAJOR` | Breaking changes to `config.json`, `data/` layout, or OS requirements | `1.0.0` → `2.0.0` |
| `MINOR` | Backward-compatible new features (e.g. unified OAuth UI, new views) | `1.0.0` → `1.1.0` |
| `PATCH` | Bug fixes, visual polish, performance or doc tweaks | `1.0.0` → `1.0.1` |

The single source of truth for the current version is the root [`VERSION`](../VERSION) file.

## 2. Step-by-Step Version-Up

1. **Bump `VERSION`**:
   Update the single line in `VERSION` to the new `X.Y.Z` value (no `v` prefix).

2. **Update `CHANGELOG.md`**:
   Move entries from `## [Unreleased]` into a new `## [X.Y.Z] - YYYY-MM-DD` section.

3. **Build & package the release archive**:
   Run from PowerShell 5.1+ in the repo root (stop the running widget first if overwriting `bin\GoogleCalendarWidget.exe`):
   ```powershell
   Stop-Process -Name GoogleCalendarWidget -Force -ErrorAction SilentlyContinue
   Start-Sleep -Milliseconds 600
   powershell -ExecutionPolicy Bypass -File scripts\package.ps1
   ```
   `scripts/package.ps1` automatically:
   - Validates `VERSION` matches `X.Y.Z`
   - Syncs `AssemblyVersion`, `AssemblyFileVersion`, and `AssemblyInformationalVersion` in `src/AssemblyInfo.cs`
   - Copies `assets/app.ico` to `bin/app.ico`
   - Runs `build.cmd` (aborts on failure)
   - Packages a clean zip into `dist/GoogleCalendarWidget-vX.Y.Z-win-x64.zip` and prints its SHA-256 checksum

4. **Verify safety before committing/publishing**:
   ```powershell
   git status --short
   Add-Type -AssemblyName System.IO.Compression.FileSystem
   [System.IO.Compression.ZipFile]::OpenRead("dist\GoogleCalendarWidget-vX.Y.Z-win-x64.zip").Entries.FullName
   ```
   Confirm **zero** entries exist for:
   - `data/` (`client_secret.json`, `token.dat`, `ical_url.txt`, `credentials.json`, `token.json`, caches)
   - `userdata/`
   - `bin/config.json`, `bin/widget.log`
   - `HANDOFF.md`

5. **Commit, tag, and publish to GitHub Releases**:
   ```powershell
   git add VERSION CHANGELOG.md src/AssemblyInfo.cs
   git commit -m "chore(release): vX.Y.Z"
   git tag -a vX.Y.Z -m "Release vX.Y.Z"
   git push origin main --tags
   gh release create vX.Y.Z "dist\GoogleCalendarWidget-vX.Y.Z-win-x64.zip" --title "vX.Y.Z" --notes "See CHANGELOG.md for details."
   ```

## 3. Keeping WebView2 Updated

To update the WebView2 SDK DLLs used for local builds and release packaging:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\fetch-webview2.ps1 -Version "<nuget-version>"
```
