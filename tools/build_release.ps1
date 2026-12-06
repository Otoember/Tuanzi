[CmdletBinding()]
param(
    [string]$Dotnet = 'dotnet',
    [string]$Wix,
    [string]$ReleaseDirectory = 'output/Tuanzi',
    [string]$InstallerDirectory = 'output/Tuanzi-installer',
    [switch]$PortableOnly
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (!$Wix) { $Wix = Join-Path $root 'output/release-tools/wix/wix.exe' }
$release = [IO.Path]::GetFullPath($ReleaseDirectory, $root)
$installer = [IO.Path]::GetFullPath($InstallerDirectory, $root)
$artifacts = Join-Path $root 'output/release-build'
$project = Join-Path $root 'src/Tuanzi/Tuanzi.csproj'

& $Dotnet publish $project -c Release -r win-x64 --self-contained true --artifacts-path $artifacts `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o $release
if ($LASTEXITCODE -ne 0) { throw "Publish failed ($LASTEXITCODE)." }

$runtime = Join-Path $artifacts 'obj/Tuanzi/project.assets.json'
$assets = Get-Content -LiteralPath $runtime -Raw | ConvertFrom-Json -AsHashtable
$frameworks = $assets.project.frameworks.Values | Select-Object -First 1
$pack = $frameworks.downloadDependencies | Where-Object name -eq 'Microsoft.NETCore.App.Runtime.win-x64'
if (!$pack -or $pack.version -notmatch '^\[([0-9.]+),') { throw 'Could not identify the resolved runtime license.' }
$packRelative = 'microsoft.netcore.app.runtime.win-x64/' + $Matches[1]
$packDir = $assets.packageFolders.Keys | ForEach-Object { Join-Path $_ $packRelative } |
    Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (!$packDir) { throw 'Runtime pack folder not found.' }
$license = Join-Path $packDir 'LICENSE.TXT'
$notices = Join-Path $packDir 'THIRD-PARTY-NOTICES.TXT'
Copy-Item -LiteralPath $license -Destination (Join-Path $release 'LICENSE-DOTNET.txt') -Force
Copy-Item -LiteralPath $notices -Destination (Join-Path $release 'ThirdPartyNotices.txt') -Force
Copy-Item -LiteralPath (Join-Path $root 'docs/windows-guide.md') -Destination (Join-Path $release '使用说明.md') -Force
if ($PortableOnly) { return }
New-Item -ItemType Directory -Force $installer | Out-Null
& $Wix build (Join-Path $root 'packaging/Tuanzi.wxs') -d "ReleaseDir=$release" -arch x64 -pdbtype none `
    -o (Join-Path $installer 'Tuanzi-Setup-x64.msi')
if ($LASTEXITCODE -ne 0) { throw "Packaging failed ($LASTEXITCODE)." }
