# ShrinkCart

A **100% host-only, null-safe, crash-free** cart item shrinker for **R.E.P.O.** (tested on v0.5.4) — built as a clean replacement for `ShrinkerCartPlus` with **zero per-frame `NullReferenceException` spam**.

Items placed inside any cart smoothly shrink down (`0.35×` by default, configurable `0.15×–0.85×`) so far more valuables fit cleanly without colliding or popping out, stay shrunk for `2.5s` if accidentally nudged out of the cart, suppress phantom cart collision/clinking sounds, and smoothly restore to their exact original scale when removed.

---

## Features

- **100% Host-Only & Vanilla-Friend Safe:** Zero `.repobundle` assets or custom RPCs. Because the host controls cart collision physics, both you and your vanilla friends can pack far more valuables tightly into every cart cleanly. *(Host sees items visually shrink; vanilla clients see full-sized meshes while still getting the shrunk host physics capacity.)*
- **Zero `NullReferenceException` Lag:** Tracks items by integer instance ID and prunes destroyed/extracted Unity objects before accessing `.transform` or `.name` — broken or extracted valuables never trigger per-frame error spam.
- **Multi-Cart & Bump-Safe Grace (`2.5s`):** Uses a configurable `2.5s` grace window (`Out-Of-Cart Grace`) so accidental bumps or momentary slips out of the cart don't make items immediately balloon back up, and multiple carts never fight or flicker.
- **Silent & Chip-Free Shrinking:** Automatically suppresses phantom collision/clinking sounds (`OverrideImpactAudioDisable`) on shrunk cart items and protects against collider-resize impact damage (`ImpactDisable`) while scaling.
- **Smart Safety Exclusions:** Automatically skips **monsters/enemies**, **players**, **death heads**, **carts**, **lasers**, and **cannons** (with optional toggles in `REPOConfig` for non-valuables, weapons, and pocket carts).
- **Cart Sprint Sync (Host-Only):** Dynamically raises R.E.P.O.'s hardcoded `5.0 m/s` cart steering speed cap when a sprinting player (host or vanilla friend) pulls a cart — keeping the cart glued to your hand even with high Sprint Speed upgrades, while staying 100% compatible with `Vippy-CartFix`.
- **Smooth Scaling & Clean Restore:** Exponentially lerps scale in/out (`Transition Speed`, or `0` for instant) and restores every tracked item cleanly if the mod is disabled or when leaving a level.

---

## Installation

1. Uninstall or disable `Rise-ShrinkerCartPlus` to avoid conflicts.
2. Open **Thunderstore Mod Manager** → **Settings** → **Profile** → **Import local mod** → select `ShrinkCart-1.2.0.zip`.
3. Launch R.E.P.O. via **Start modded**.

## Documentation

- [User Manual](USER_MANUAL.md)
- [Developer Manual](DEVELOPER_MANUAL.md)
- [Changelog](CHANGELOG.md)

## License

PolyForm Noncommercial License 1.0.0 — Copyright (c) 2026 **KianFung3000**. Noncommercial use and sharing permitted with attribution; commercial use prohibited. See [LICENSE](LICENSE).
