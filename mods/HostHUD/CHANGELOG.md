# Changelog

All notable changes to **HostHUD** are documented in this file.

## [1.0.0] - 2026-12-25

### Added
- Initial release of **HostHUD** — a 100% host-only unified 6-page dashboard overlay for the R.E.P.O. Host-Only Mod Suite.
- **Carousel Navigation:** Press **`B`** to toggle visibility, **`V`** for previous page, and **`N`** for next page (chat/pause-safe, all keys configurable in `REPOConfig`).
- **6 Live Pages:** `Overview`, `RoundChaos & Bounty`, `WeaponGrind`, `SquadBoard`, `PrankLoot & ShrinkCart` (showing full armed prank types + Mimic countdown + Runaway Cart status), and `Survival Clutch` (`SoloSecondWind`).
- **Decoupled Bridge:** Safely reads live state from installed companion mods via cached delegates — disabling any mod never breaks the HUD.
- **English Default + Chinese Support:** Defaults to `English`, with full `Chinese` OS font (`Microsoft YaHei`) support and `Repaint`-only low-overhead rendering.
