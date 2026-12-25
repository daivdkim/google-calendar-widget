param(
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$VersionFile = Join-Path $RepoRoot "VERSION"
$AssemblyInfo = Join-Path $RepoRoot "src\AssemblyInfo.cs"
$BuildCmd = Join-Path $RepoRoot "build.cmd"
$DistDir = Join-Path $RepoRoot "dist"

if (-not (Test-Path $VersionFile)) {
    throw "VERSION file not found: $VersionFile"
}
$Version = (Get-Content $VersionFile -Raw -Encoding UTF8).Trim()
if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Invalid SemVer in VERSION file: '$Version' (expected X.Y.Z)"
}
$FourPart = "$Version.0"

Write-Host "Packaging GoogleCalendarWidget v$Version..."

# Sync AssemblyInfo.cs versions with VERSION
$asmText = Get-Content $AssemblyInfo -Raw -Encoding UTF8
$asmText = [Regex]::Replace($asmText, 'AssemblyVersion\("[^"]+"\)', "AssemblyVersion(`"$FourPart`")")
$asmText = [Regex]::Replace($asmText, 'AssemblyFileVersion\("[^"]+"\)', "AssemblyFileVersion(`"$FourPart`")")
$asmText = [Regex]::Replace($asmText, 'AssemblyInformationalVersion\("[^"]+"\)', "AssemblyInformationalVersion(`"$Version`")")
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText($AssemblyInfo, $asmText, $utf8NoBom)

# Ensure bin\app.ico matches assets\app.ico
$BinDir = Join-Path $RepoRoot "bin"
New-Item -ItemType Directory -Path $BinDir -Force | Out-Null
Copy-Item (Join-Path $RepoRoot "assets\app.ico") -Destination (Join-Path $BinDir "app.ico") -Force

# Build release executable
if (-not $SkipBuild) {
    cmd /c "`"$BuildCmd`""
    if ($LASTEXITCODE -ne 0) {
        throw "build.cmd failed with exit code $LASTEXITCODE"
    }
}

# Stage clean release payload (never includes data\, userdata\, config.json, widget.log, HANDOFF.md)
New-Item -ItemType Directory -Path $DistDir -Force | Out-Null
$ZipName = "GoogleCalendarWidget-v$Version-win-x64.zip"
$ZipPath = Join-Path $DistDir $ZipName
$StageRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("gcal-pkg-" + [Guid]::NewGuid().ToString("N"))
$StageApp = Join-Path $StageRoot "GoogleCalendarWidget"
New-Item -ItemType Directory -Path (Join-Path $StageApp "bin") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $StageApp "assets") -Force | Out-Null

try {
    $BinFiles = @(
        "GoogleCalendarWidget.exe",
        "app.ico",
        "Microsoft.Web.WebView2.Core.dll",
        "Microsoft.Web.WebView2.WinForms.dll",
        "WebView2Loader.dll"
    )
    foreach ($f in $BinFiles) {
        $src = Join-Path $BinDir $f
        if (-not (Test-Path $src)) {
            throw "Required release file missing: $src"
        }
        Copy-Item $src -Destination (Join-Path $StageApp "bin\$f") -Force
    }

    Copy-Item (Join-Path $RepoRoot "www") -Destination (Join-Path $StageApp "www") -Recurse -Force
    Copy-Item (Join-Path $RepoRoot "assets\app.ico") -Destination (Join-Path $StageApp "assets\app.ico") -Force
    $appIconPng = Join-Path $RepoRoot "assets\app-icon.png"
    if (Test-Path $appIconPng) {
        Copy-Item $appIconPng -Destination (Join-Path $StageApp "assets\app-icon.png") -Force
    }

    foreach ($doc in @("launch.cmd", "README.md", "README.ko.md", "LICENSE", "CHANGELOG.md")) {
        $docPath = Join-Path $RepoRoot $doc
        if (Test-Path $docPath) {
            Copy-Item $docPath -Destination (Join-Path $StageApp $doc) -Force
        }
    }

    if (Test-Path $ZipPath) {
        Remove-Item $ZipPath -Force
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($StageRoot, $ZipPath, [System.IO.Compression.CompressionLevel]::Optimal, $false)

    $sizeKB = [Math]::Round((Get-Item $ZipPath).Length / 1KB, 1)
    $sha256 = (Get-FileHash -Path $ZipPath -Algorithm SHA256).Hash
    Write-Host "CREATED: $ZipPath ($sizeKB KB)"
    Write-Host "SHA256:  $sha256"
}
finally {
    if (Test-Path $StageRoot) {
        Remove-Item $StageRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
}
