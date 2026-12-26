$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$appExe = Join-Path $scriptDir "publish\Main Pad.exe"
$installerDir = Join-Path $scriptDir "MyConsolePad.Installer"
$assetsDir = Join-Path $installerDir "Assets"
$payloadZip = Join-Path $assetsDir "payload.zip"
$publishDir = Join-Path $scriptDir "publish"

if (-not (Test-Path $appExe)) {
    throw "Main Pad.exe belum ada di $appExe. Publish MyConsolePad.Windows terlebih dahulu."
}

New-Item -ItemType Directory -Force -Path $assetsDir | Out-Null
if (Test-Path $payloadZip) {
    Remove-Item $payloadZip -Force
}

Compress-Archive -Path $appExe -DestinationPath $payloadZip -CompressionLevel Optimal

dotnet publish (Join-Path $installerDir "MyConsolePad.Installer.csproj") `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $publishDir

$versionMatch = Select-String -Path (Join-Path $installerDir "InstallerEngine.cs") -Pattern 'AppVersion\s*=\s*"([^"]+)"'
$appVersion = if ($versionMatch) { $versionMatch.Matches[0].Groups[1].Value } else { "1.1.0" }
$baseSetup = Join-Path $publishDir "MainPadSetup.exe"
$versionedSetup = Join-Path $publishDir "MainPadSetup-$appVersion.exe"
Copy-Item -Force $baseSetup $versionedSetup

Write-Output "Installer siap: $versionedSetup"
