# Changelog

All notable changes to **PrankLoot** are documented in this file.

## [1.0.0] - 2026-12-23

### Added
- Initial release of **PrankLoot** (100% host-only co-op comedy mod, works seamlessly with vanilla teammates).
- Secretly arms **1–2 random valuables** per level (capped at `valuableCount / 2`), all **break-protected** during their prank so your haul never loses value.
- **6 Random Prank Types** (all individually toggleable in `[2. Prank Types]`):
  - **Ambush Bonk (`0 HP`):** Visibly lunges straight into the player on first lift, launches them in a fully random direction with random force, and glides innocently back to its original spot.
  - **Lead Brick (`0 HP`):** Suddenly turns `10×` heavier for `3s` on first lift, then snaps back to normal weight.
  - **Runaway Hopper (`0 HP`):** Breaks free on first lift and hops frantically away in panicky `±45°` zigzags for `4s` before calming down.
  - **Beyblade Spin (`0 HP`):** Spins wildly like a power drill in your grip for `3s`, then calmly stops.
  - **Delayed Ambush (`0 HP`):** Acts 100% normal on first lift, then `5–8s` later suddenly bonks & launches you and glides back to its original spot.
  - **Armed Valuable (`10 HP`):** Briefly locks onto the player like the Blind Huntsman, fires a surprise **`10 HP`** gunshot (synced via `PlayerHealth.HurtOther` + knockback + gunshot recoil + `EnemyDirector.SetInvestigate` monster noise alert), then glides back to its original spot.
- Full `REPOConfig` tuning, `xUnit` tests, `build.ps1`, custom `256×256` icon, and documentation.
