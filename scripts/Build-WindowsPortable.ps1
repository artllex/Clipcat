param([ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version = '1.0.3')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $projectRoot "artifacts\publish\$Version\win-x64"
$portableDir = Join-Path $projectRoot 'artifacts\portable'
New-Item -ItemType Directory -Path $publishDir, $portableDir -Force | Out-Null
dotnet publish (Join-Path $projectRoot 'Clipcat.csproj') -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None -p:DebugSymbols=false "-p:Version=$Version" "-p:FileVersion=$Version.0" -o $publishDir
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }
Copy-Item -LiteralPath (Join-Path $projectRoot 'LICENSE'), (Join-Path $projectRoot 'README.md') -Destination $publishDir -Force
$zip = Join-Path $portableDir "Clipcat-win-x64-portable-$Version.zip"
Compress-Archive -LiteralPath (Join-Path $publishDir 'Clipcat.exe'), (Join-Path $publishDir 'LICENSE'), (Join-Path $publishDir 'README.md') -DestinationPath $zip -Force
Write-Output "Portable package: $zip"
