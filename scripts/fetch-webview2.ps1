param(
    [string]$Version = "1.0.2903.40"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$BinDir = Join-Path $RepoRoot "bin"
New-Item -ItemType Directory -Path $BinDir -Force | Out-Null

$TempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("webview2-sdk-" + [Guid]::NewGuid().ToString("N"))
$ZipPath = Join-Path $TempDir "Microsoft.Web.WebView2.zip"
$ExtractDir = Join-Path $TempDir "pkg"
New-Item -ItemType Directory -Path $TempDir -Force | Out-Null

try {
    $Url = "https://www.nuget.org/api/v2/package/Microsoft.Web.WebView2/$Version"
    Write-Host "Downloading Microsoft.Web.WebView2 $Version from NuGet..."
    Invoke-WebRequest -Uri $Url -OutFile $ZipPath -UseBasicParsing

    Expand-Archive -Path $ZipPath -DestinationPath $ExtractDir -Force

    Copy-Item (Join-Path $ExtractDir "lib\net462\Microsoft.Web.WebView2.Core.dll") -Destination $BinDir -Force
    Copy-Item (Join-Path $ExtractDir "lib\net462\Microsoft.Web.WebView2.WinForms.dll") -Destination $BinDir -Force
    Copy-Item (Join-Path $ExtractDir "runtimes\win-x64\native\WebView2Loader.dll") -Destination $BinDir -Force

    Write-Host "Installed WebView2 SDK DLLs into $BinDir"
}
finally {
    if (Test-Path $TempDir) {
        Remove-Item $TempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
