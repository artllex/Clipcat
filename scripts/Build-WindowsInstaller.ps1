param([ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version = '1.0.1')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $projectRoot "artifacts\publish\$Version\win-x64"
$installerDir = Join-Path $projectRoot 'artifacts\installer'
$isccCandidates = @(
    $env:ISCC_PATH,
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup\ISCC.exe'),
    'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
    'C:\Program Files\Inno Setup 6\ISCC.exe'
)
$iscc = $isccCandidates | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
if (-not $iscc) {
    $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($command) { $iscc = $command.Source }
}
if (-not $iscc) { throw 'Install Inno Setup 6 or set ISCC_PATH to ISCC.exe.' }
& (Join-Path $PSScriptRoot 'Build-WindowsPortable.ps1') -Version $Version
New-Item -ItemType Directory -Path $installerDir -Force | Out-Null
& $iscc "/DMyAppVersion=$Version" "/DSourceDir=$publishDir" "/DOutputDir=$installerDir" (Join-Path $projectRoot 'installer\Clipcat.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup compilation failed' }
Write-Output "Installer: $(Join-Path $installerDir "Clipcat-win-x64-setup-$Version.exe")"
