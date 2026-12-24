param(
  [string]$Configuration = "Release",
  [switch]$SyncToModZips
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$csprojPath = Join-Path $root "HostStepCounter.csproj"

# Read version directly from .csproj (Single Source of Truth)
[xml]$projXml = Get-Content $csprojPath
$version = ($projXml.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1).Trim()
$asmName = ($projXml.Project.PropertyGroup.AssemblyName | Where-Object { $_ } | Select-Object -First 1).Trim()
if (-not $version) { throw "Could not read <Version> from $csprojPath" }

Write-Host "Building $asmName v$version ($Configuration)..." -ForegroundColor Cyan
dotnet build $csprojPath -c $Configuration
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$dllPath = Join-Path $root "bin\$Configuration\netstandard2.1\$asmName.dll"
if (-not (Test-Path $dllPath)) { throw "Built DLL not found: $dllPath" }

$pkg = Join-Path $root "package"
$pluginsDir = Join-Path $pkg "plugins"
if (Test-Path $pluginsDir) { Remove-Item $pluginsDir -Recurse -Force }
New-Item -ItemType Directory -Path $pluginsDir -Force | Out-Null
Copy-Item $dllPath (Join-Path $pkg "plugins\$asmName.dll") -Force
Copy-Item (Join-Path $root "README.md") (Join-Path $pkg "README.md") -Force
Copy-Item (Join-Path $root "CHANGELOG.md") (Join-Path $pkg "CHANGELOG.md") -Force
Copy-Item (Join-Path $root "LICENSE") (Join-Path $pkg "LICENSE") -Force
if (Test-Path (Join-Path $root "icon.png")) { Copy-Item (Join-Path $root "icon.png") (Join-Path $pkg "icon.png") -Force }

$manifest = @{
  author = "KianFung3000"
  name = "SquadBoard"
  version_number = $version
  website_url = "https://github.com/KianFung3000/REPO-Mods/tree/main/mods/SquadBoard"
  description = "Host-only squad scoreboard & career tracker for R.E.P.O. (Steps, KDA, Run/Hide/Dead time, Revives & Teammate Saves) with auto-generated Wrapped HTML Yearly Recap in Documents, MVP/HARD CARRY Rivalry Streaks, Co-op Shame Badges, and live F6 HUD. Works with vanilla teammates."
  dependencies = @("BepInEx-BepInExPack-5.4.2305")
} | ConvertTo-Json -Depth 3
Set-Content -Path (Join-Path $pkg "manifest.json") -Value $manifest -Encoding UTF8

$zipPath = Join-Path $root "$asmName-$version.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path "$pkg\*" -DestinationPath $zipPath -Force
Write-Host "Packaged: $zipPath" -ForegroundColor Green

if ($SyncToModZips) {
  $modZips = Join-Path (Split-Path (Split-Path (Split-Path $root -Parent) -Parent) -Parent) "ModZips"
  if (Test-Path $modZips) {
    Remove-Item (Join-Path $modZips "$asmName-*.zip") -ErrorAction SilentlyContinue
    Remove-Item (Join-Path $modZips "StepBoard-*.zip") -ErrorAction SilentlyContinue
    Copy-Item $zipPath $modZips -Force
    Write-Host "Synced to: $modZips" -ForegroundColor Green
  }
}
