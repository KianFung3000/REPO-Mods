# Changelog

All notable changes to **ShrinkCart** are documented in this file.

## [1.2.0] - 2026-12-24

### Improved
- **More Compact Default Scale:** Lowered `Cart Scale Multiplier` default from `0.55×` to **`0.35×`** (range `0.15×–0.85×`) so items shrink much smaller inside carts.
- **Bump-Safe Grace Window (`2.5s`):** Added configurable `Out-Of-Cart Grace (Seconds)` (default **`2.5s`**, up from `0.45s`) so items briefly nudged over the cart rim stay shrunk instead of immediately ballooning back up.
- **Silent & Chip-Free Cart Shrinking:** Added `Silence Cart Collision Sounds` (default `true`) using R.E.P.O.'s native `PhysGrabObjectImpactDetector.OverrideImpactAudioDisable` and `ImpactDisable` while shrunk/resizing — eliminating phantom banging/clinking sounds and resize-jitter damage.
- **Hotbar Equip Guard:** Immediately releases scale tracking if an item is being equipped/unequipped (`ItemEquippable`) so pocketed guns/tools never fight hotbar animations.

## [1.1.0] - 2026-12-23

### Added
- **Cart Sprint Sync (Host-Only):** Added a zero-allocation `PhysGrabCart.CartSteer` postfix that dynamically raises R.E.P.O.'s hardcoded vanilla `5.0 m/s` cart speed cap while a sprinting player (host or vanilla friend) pulls the cart, matching their actual sprint speed (default `1.08×` catch-up headroom, `14.0 m/s` safety cap). Preserves vertical velocity, never interferes with blocked/slow carts, and works seamlessly alongside `Vippy-CartFix`.
- Added `[3. Cart Sprint Sync]` configuration options (`Enable Cart Sprint Sync`, `Sprint Catch-Up Multiplier`, `Max Cart Sprint Speed`).

## [1.0.0] - 2026-12-22

### Added
- Initial release of **ShrinkCart** (100% host-only, null-safe, zero `.repobundle`).
- Smoothly shrinks valuables and utility items inside Normal Carts & Pocket Carts (`0.55×` default, configurable `0.25×–0.90×`) and restores exact original scale when removed.
- Automatically excludes monsters/enemies, players, death heads, carts, lasers, and cannons, with optional `REPOConfig` filters for non-valuables, all weapons, pocket carts, and restore-while-held.
- Built with Unity destroyed-object pruning and multi-cart `0.45s` grace tracking so broken/extracted items never cause `NullReferenceException` FPS drops.
- Full documentation, PolyForm Noncommercial 1.0.0 license (`KianFung3000`), custom `256×256` icon, `build.ps1`, `xUnit` tests, and GitHub Actions CI.
