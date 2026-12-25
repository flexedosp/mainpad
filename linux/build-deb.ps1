$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $scriptDir
$binaryPath = Join-Path $scriptDir "publish\mainpad-linux"
$iconPath = Join-Path $repoRoot "assets\myconsolepad_icon.png"
$pkgDir = Join-Path $scriptDir "packaging\deb"
$outDeb = Join-Path $scriptDir "publish\mainpad_1.0.1_amd64.deb"

if (-not (Test-Path $binaryPath)) {
    throw "Binary linux tidak ditemukan di $binaryPath. Jalankan dotnet publish terlebih dahulu."
}

dotnet run --project (Join-Path $scriptDir "DebPacker\DebPacker.csproj") -- $outDeb $pkgDir $binaryPath $iconPath
