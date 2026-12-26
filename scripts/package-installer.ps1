param(
    [switch]$SkipBuild,
    [string]$IsccPath = ""
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$VersionFile = Join-Path $RepoRoot "VERSION"
$AssemblyInfo = Join-Path $RepoRoot "src\AssemblyInfo.cs"
$BuildCmd = Join-Path $RepoRoot "build.cmd"
$IssPath = Join-Path $RepoRoot "installer\GoogleCalendarWidget.iss"
$DistDir = Join-Path $RepoRoot "dist"

if (-not (Test-Path $VersionFile)) {
    throw "VERSION file not found: $VersionFile"
}
$Version = (Get-Content $VersionFile -Raw -Encoding UTF8).Trim()
if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Invalid SemVer in VERSION file: '$Version' (expected X.Y.Z)"
}
if (-not (Test-Path $IssPath)) {
    throw "Inno Setup script not found: $IssPath"
}

# Locate ISCC.exe
$ResolvedIscc = ""
if ($IsccPath -and (Test-Path $IsccPath)) {
    $ResolvedIscc = $IsccPath
} else {
    $cmdFound = Get-Command iscc.exe -ErrorAction SilentlyContinue
    if ($cmdFound -and $cmdFound.Source) {
        $ResolvedIscc = $cmdFound.Source
    } else {
        $candidates = @(
            "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
            "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
            "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
        )
        foreach ($c in $candidates) {
            if ($c -and (Test-Path $c)) {
                $ResolvedIscc = $c
                break
            }
        }
    }
}
if (-not $ResolvedIscc) {
    throw "ISCC.exe (Inno Setup 6) not found. Please install Inno Setup 6 or pass -IsccPath."
}

$FourPart = "$Version.0"
Write-Host "Packaging GoogleCalendarWidget installer v$Version..."
Write-Host "Using ISCC: $ResolvedIscc"

# Sync AssemblyInfo.cs versions with VERSION and build unless skipped
$BinDir = Join-Path $RepoRoot "bin"
if (-not $SkipBuild) {
    $asmText = Get-Content $AssemblyInfo -Raw -Encoding UTF8
    $asmText = [Regex]::Replace($asmText, 'AssemblyVersion\("[^"]+"\)', "AssemblyVersion(`"$FourPart`")")
    $asmText = [Regex]::Replace($asmText, 'AssemblyFileVersion\("[^"]+"\)', "AssemblyFileVersion(`"$FourPart`")")
    $asmText = [Regex]::Replace($asmText, 'AssemblyInformationalVersion\("[^"]+"\)', "AssemblyInformationalVersion(`"$Version`")")
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($AssemblyInfo, $asmText, $utf8NoBom)

    New-Item -ItemType Directory -Path $BinDir -Force | Out-Null
    Copy-Item (Join-Path $RepoRoot "assets\app.ico") -Destination (Join-Path $BinDir "app.ico") -Force

    cmd /c "`"$BuildCmd`""
    if ($LASTEXITCODE -ne 0) {
        throw "build.cmd failed with exit code $LASTEXITCODE"
    }
}

# Stage the EXACT same clean payload as scripts/package.ps1
# (never includes data\, userdata\, config.json, *.log, HANDOFF.md, OAuth JSON, or tokens)
New-Item -ItemType Directory -Path $DistDir -Force | Out-Null
$SetupName = "GoogleCalendarWidget-v$Version-setup.exe"
$SetupPath = Join-Path $DistDir $SetupName
$StageRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("gcal-setup-" + [Guid]::NewGuid().ToString("N"))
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

    # Privacy/safety verification on staged files
    $stagedFiles = Get-ChildItem -Path $StageApp -Recurse -File | Sort-Object FullName
    $forbidden = @()
    foreach ($sf in $stagedFiles) {
        $rel = $sf.FullName.Substring($StageApp.Length + 1).Replace('\', '/')
        if ($rel -match '(^|/)(data|userdata)(/|$)|(^|/)(config\.json|HANDOFF\.md|oauth_client\.json|credentials\.json|token\.json)$|client_secret.*\.json$|\.(log|dat)$') {
            $forbidden += $rel
        }
    }
    if ($forbidden.Count -gt 0) {
        throw ("Forbidden file(s) detected in installer stage: " + ($forbidden -join ", "))
    }

    Write-Host "INCLUDED FILES ($($stagedFiles.Count)):"
    foreach ($sf in $stagedFiles) {
        $rel = $sf.FullName.Substring($StageApp.Length + 1)
        Write-Host ("  {0,-48} {1,9} B" -f $rel, $sf.Length)
    }

    if (Test-Path $SetupPath) {
        Remove-Item $SetupPath -Force
    }

    $isccArgs = @(
        "/Q",
        "/DMyAppVersion=$Version",
        "/DStageDir=$StageApp",
        "/DOutputDir=$DistDir",
        "/DRepoRoot=$RepoRoot",
        $IssPath
    )
    & $ResolvedIscc @isccArgs
    if ($LASTEXITCODE -ne 0) {
        throw "ISCC.exe failed with exit code $LASTEXITCODE"
    }
    if (-not (Test-Path $SetupPath)) {
        throw "Expected installer output not found: $SetupPath"
    }

    $sizeBytes = (Get-Item $SetupPath).Length
    $sizeKB = [Math]::Round($sizeBytes / 1KB, 1)
    $sha256 = (Get-FileHash -Path $SetupPath -Algorithm SHA256).Hash
    Write-Host "CREATED: $SetupPath ($sizeKB KB, $sizeBytes bytes)"
    Write-Host "SHA256:  $sha256"
}
finally {
    if (Test-Path $StageRoot) {
        Remove-Item $StageRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
}
