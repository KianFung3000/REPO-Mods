# Changelog

All notable changes to **SoloSecondWind** are documented in this file.

## [2.0.1] - 2026-12-22

### Fixed
- **Level-Loading False Trigger:** Guarded `SoloReviveManager.Tick()` with `SemiFunc.LevelGenDone()` so loading-screen `isDisabled` states before spawning into the truck never start a false revive countdown.

### Changed
- **HUD Performance (`EventType.Repaint`):** Optimized `ReviveHud.Draw()` to draw only on Unity `Repaint` events.

## [2.0.0] - 2026-12-22

### Changed
- **100% Standalone Rewrite (No `ReviveCountdown` Dependency!):** Completely removed the `ReviveCountdown` soft-dependency and built standalone solo auto-revive directly into `SoloSecondWind` — you can now safely uninstall `ReviveCountdown` from Thunderstore!

### Added
- **Built-In Unlimited Solo Auto-Revive (`10s` default):** Cleanly pauses R.E.P.O.'s solo Game Over (`RunManager.Update` scoped prefix/postfix) and revives you whenever `PlayerCount <= 1` (works in singleplayer AND solo inside a multiplayer lobby; shuts off automatically when friends join).
- **Floor-Only Grounded Revive:** Waits until your death head lands on solid floor (never revives mid-air while falling into or flying out of a pit; shows `Waiting to land on floor...` on HUD until grounded).
- **Full Max HP + 5s Spawn Protection:** Restores **100% Max HP** on revive and grants **`5s` invincibility & enemy stealth** (configurable in `REPOConfig`).
- **Center-Screen Countdown HUD (`ReviveHud`):** Emerald progress bar showing remaining countdown seconds and a brief `SECOND WIND ACTIVATED!` post-revive toast (auto-hides in pause/settings menus).
- Added `xUnit` automated test suite (`tests/SoloSecondWind.Tests.csproj`) and integrated `dotnet test` into GitHub Actions CI.

## [1.0.0] - 2026-12-22

### Added
- Initial release of **SoloSecondWind** (100% host-only).
- Automatically enables `ReviveCountdown` when `PlayerCount <= 1` (including solo on a multiplayer lobby) and disables it when `2+` players are in the room.
- Added `Enabled` toggle in `REPOConfig`.
