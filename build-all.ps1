param(
  [string]$Configuration = "Release",
  [switch]$SyncToModZips,
  [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$modsDir = Join-Path $root "mods"

$mods = @(
  @{ Name = "WeaponGrind";    TestProj = "tests\WeaponGrind.Tests.csproj" },
  @{ Name = "RoundChaos";     TestProj = "tests\RoundChaos.Tests.csproj" },
  @{ Name = "SquadBoard";     TestProj = "tests\StepBoard.Tests.csproj" },
  @{ Name = "SoloSecondWind"; TestProj = "tests\SoloSecondWind.Tests.csproj" },
  @{ Name = "ShrinkCart";     TestProj = "tests\ShrinkCart.Tests.csproj" },
  @{ Name = "PrankLoot";      TestProj = "tests\PrankLoot.Tests.csproj" },
  @{ Name = "HostHUD";        TestProj = "tests\HostHUD.Tests.csproj" }
)

if (-not $SkipTests) {
  Write-Host "=== Running all 7 xUnit test suites ===" -ForegroundColor Cyan
  foreach ($m in $mods) {
    $tp = Join-Path (Join-Path $modsDir $m.Name) $m.TestProj
    Write-Host "Testing $($m.Name)..." -ForegroundColor Yellow
    dotnet test $tp -c $Configuration --nologo
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
  }
}

Write-Host "`n=== Building & packaging all 7 R.E.P.O. mods ===" -ForegroundColor Cyan
foreach ($m in $mods) {
  $modPath = Join-Path $modsDir $m.Name
  $buildScript = Join-Path $modPath "build.ps1"
  Write-Host "`n--- $($m.Name) ---" -ForegroundColor Green
  if ($SyncToModZips) {
    powershell -ExecutionPolicy Bypass -File $buildScript -Configuration $Configuration -SyncToModZips
  } else {
    powershell -ExecutionPolicy Bypass -File $buildScript -Configuration $Configuration
  }
  if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

Write-Host "`nAll 7 R.E.P.O. mods tested and built cleanly!" -ForegroundColor Green
