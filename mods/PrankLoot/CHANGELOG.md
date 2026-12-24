# Changelog

All notable changes to **PrankLoot** are documented in this file.

## [1.2.0] - 2026-12-24

### Added
- **Runaway Cart (`5s` + Pit-Avoidance & Cross-Room Pit Teleport — 9th Prank Type):** Once per level (`65%` default chance, configurable), a cart being pulled with cargo inside suddenly bolts forward at turbo speed for **`5s`** (configurable `2–12s`), break-protecting both the cart and all cargo inside. Actively raycasts ahead to dodge pits and walls; if it *still* drops into a pit, intercepts `DeathPitEffectCreate` / pit fall before destruction and natively teleports the cart + all cargo right in front of an alive teammate in a **different room** (or safely back to the last floor position if solo / everyone is in the same room).

## [1.1.0] - 2026-12-24

### Added
- **Mimic Monster (`60s` Hunt — 7th Prank Type):** True fake-valuable Mimic! Prefers cheaper valuables (`≤ $3,500`, configurable) so giant trophies aren't lost; on first lift, consumes the fake valuable with a poof and spawns a real networked nightmare monster (**Robe**, **Headman**, **Reaper**, **Huntsman**, or **Laser Clown**) right in its place! Actively tracks the victim for **`60s` (1 minute)** (configurable `15–180s`) before cleanly despawning permanently (100% host-only, fully visible and lethal to vanilla teammates).
- **Loot Vortex (`0 HP` — 8th Prank Type):** Mini Black Hole! On first lift, hovers & spins for `4s` pulling all nearby loose valuables within `6m` (all break-protected via `ImpactDisable` & `OverrideImpactAudioDisable`) into a hilarious floating clump before safely letting go.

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
