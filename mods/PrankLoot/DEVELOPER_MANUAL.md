# PrankLoot — Developer Manual

## Architecture
- **`Plugin.cs`:** BepInEx plugin entry point (`local.prankloot`), Harmony registration, `Update()` tick, and `BepInEx.Configuration` bindings.
- **`PrankManager.cs`:** Host-only state machine (`Armed` → `Lunging` → `Returning` → `Done`) tracking armed valuables by Unity instance ID, with pure unit-testable `ChoosePrankCount(...)` selection rules.
- **`Patches.cs`:**
  - `PhysGrabObjectImpactDetector.Break` (Prefix) — blocks impact damage/value loss while a prank valuable is lunging, returning, or within its brief post-landing grace window.
  - `StatsManager.StuffNeedingResetAtTheEndOfAScene` (Postfix) — clears tracked prank entries on scene transitions.

## Building & Packaging
```powershell
dotnet test tests\PrankLoot.Tests.csproj -c Release
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Configuration Release -SyncToModZips
```
`build.ps1` reads `<Version>` from `PrankLoot.csproj`, compiles `netstandard2.1`, writes `package/manifest.json`, zips `PrankLoot-<version>.zip`, and optionally syncs it to `..\ModZips\`.
