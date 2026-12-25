# Changelog

All notable changes to **WeaponGrind** *(formerly HostWeaponXP)* are documented in this file.

## [2.1.2] - 2026-12-25

### Changed
- **Muted Level-Up Chat TTS by Default:** Changed `Announce Level Ups In Chat` default from `true` to **`false`** so neither the host nor any player robot speaks weapon level-ups, evolutions, synergy combos, or killstreaks aloud (still visible silently on the `F7` host HUD and in `BepInEx` logs).

## [2.1.1] - 2026-12-22

### Changed
- **HUD Performance (`EventType.Repaint`):** Optimized `WeaponHud.Draw()` to execute only during Unity `Repaint` events (~75% less per-frame `OnGUI` CPU overhead).

## [2.1.0] - 2026-12-22

### Added
- **Lv.10 Ascended Dual Evolutions:** Weapons reaching **Lv.10** (configurable via `Ascended Dual Evolution Level`) now automatically roll **2 distinct random evolutions at once** per player each round — any Normal/Cursed mix allowed, with all damage, knockback, battery drain, and kill effects stacking cleanly.
- **Co-op Weapon Synergy:** When two different players hit the same monster with different weapon types within `6s`, triggers a **`+20%` Combo Shatter** damage burst (covering full shotgun blasts with a `2.5s` per-enemy cooldown), announces the combo in chat, flashes a cyan HUD banner, and grants **`+15%` bonus kill & assist XP**.
- **Killstreak Momentum:** Chaining kills without dying grants escalating bonus weapon XP (`3+` = `+15%` *HOT STREAK*, `5+` = `+25%` *ON FIRE*, `8+` = `+35%` *UNSTOPPABLE*), announces milestones and streak breaks in chat, and displays your active streak on the `F7` HUD (resets on death or end of level).
- **Enhanced `F7` HUD:** Dedicated evolution/Ascended subtitle line on held weapons (zero text overlap), `[ASC]` badge, active streak header, and cyan Synergy combo flash banner.
- Added `[3c. Synergy & Streaks]` config entries and `Ascended Dual Evolution Level` in `REPOConfig`, plus `xUnit` test coverage for Dual Evolutions, Co-op Synergy, and Killstreak Momentum.

## [2.0.0] - 2026-12-22

### Added
- **20 Balanced Personal Lv.5+ Per-Round Roguelike Weapon Evolutions (100% Host-Only):** Once any weapon reaches Lv.5 (configurable), each player automatically rolls a fresh personal evolution **every level** (no back-to-back repeats, zero typing, works for vanilla teammates, displayed on the `F7` HUD & announced in chat):
  - **Guns (7 Normal + 3 Cursed):** *Burst Fire* (3-round burst, `1.26×` DPS), *Heavy Sniper* (`+35%` DMG), *Shockwave* (`+15%` DMG & `2.0×` knockback), *Crit Shot* (`25%` `1.75×` crit), *Eco Core* (`-65%` extra drain), *Bounty Hunter* (`+$1K`/kill), *Siphon Rounds* (`+8 HP`/kill), plus Cursed rolls: *Overheated* (`+50%` DMG, `1.75×` drain, `-4 HP`/shot), *Cursed Trigger* (`+40%` DMG, `25%` misfire for `1` DMG), and *Power Drain* (`+45%` DMG, `2×` drain).
  - **Melee (7 Normal + 3 Cursed):** *Vampire Blade* (`1.5×` kill heal & `+2 HP`/hit), *Titan Slam* (`+20%` DMG & `2.2×` knockback), *Executioner* (`+40%` DMG vs. `<50%` HP or Boss), *Berserker* (up to `+50%` DMG at low HP), *Crit Cleaver* (`25%` `1.8×` crit), *Team Siphon* (`+10 HP` whole team on kill), *Bounty Cleaver* (`+$1K`/kill), plus Cursed rolls: *Blood Pact* (`+50%` DMG & `-4 HP`/hit), *Brittle Giant* (`+40%` DMG, `2.2×` knockback & `2×` drain), and *Gambler's Edge* (`75%` `+40%` DMG / `25%` `0.5×` DMG).
- Added **`Enable Lv.5 Evolutions`**, **`Evolution Unlock Level`**, **`Reroll Evolutions Every Level`** (`true`), and **`Include Cursed Evolutions`** (`true`) in `REPOConfig` (`3b. Evolutions`).
- Added `xUnit` test coverage for personal evolution unlock, per-player persistence, and Normal vs. Cursed evolution pool sizing.

## [1.6.0] - 2026-12-22

### Changed
- **Rebranded to `WeaponGrind`:** Renamed assembly, plugin display name, GUID (`local.weapongrind`), and repository (`REPO-WeaponGrind`) to match the arcade mod suite (`RoundChaos`, `WeaponGrind`, `StepBoard`, `SoloSecondWind`). Existing save files in `HostWeaponXP_Saves/` remain compatible.
- **Engineering & CI:** Added `build.ps1`, `.gitattributes`, `.editorconfig`, `DEVELOPER_MANUAL.md`, `xUnit` tests (`tests/WeaponGrind.Tests.csproj`), and GitHub Actions CI.

## [1.5.0] - 2026-12-21

### Added
- **Level-Up HUD Flash:** Displays a 3-second golden `LEVEL UP!` banner and highlights the leveled weapon row on your local HUD whenever any weapon levels up.
- Added **`HUD Offset X`**, **`HUD Offset Y`**, and **`HUD Scale`** settings in `REPOConfig` (`4. HUD`).

### Fixed
- **Pause / Menu Auto-Hide:** Automatically hides the local HUD whenever ESC, Settings, or `REPOConfig` menus are open.

## [1.4.0] - 2026-12-21

### Added
- **Local Host HUD Overlay:** Added a live top-left Weapon XP overlay card rendered locally on the host's screen showing your currently held weapon's XP progress bar, active stat bonuses, and top team weapons (zero network impact on vanilla friends).
- Added **`Show Local HUD`** (`true`) and **`Toggle HUD Key`** (`F7`) settings in `REPOConfig`.

## [1.3.0] - 2026-12-21

### Added
- **Same-Weapon Teamwork Assist Bonus:** When a teammate assists on a kill using the **same weapon type** as the killer, that weapon now earns **100% Kill XP + 20% Assist XP (120% total)**! Single players hitting the same enemy multiple times still do not self-assist.

## [1.2.0] - 2026-12-21

### Added
- **Hotkey Progress Report:** Added a configurable **`Report Key`** hotkey (default **`K`**, editable in `REPOConfig`) for the host to report current weapon levels & XP to team chat with a single keypress (ignores presses while typing in chat, 1.5s cooldown).

### Removed
- Removed the `!wxp` / `/wxp` chat typing command in favor of the one-key report hotkey.

## [1.1.0] - 2026-12-21

### Changed
- **XP Curve:** Switched from linear (`NextLevel * 1000`) to exponential (`BaseXP * XPMultiplier^Level`, defaulting to `100, 200, 400, 800, 1600, ...`) for faster early-game leveling and meaningful late-game milestones.
- **Damage Scaling:** Increased default damage bonus from `+15%` to `+25%` per level (Lv.10 = `3.5×` damage).
- **Battery Efficiency:** Increased default battery drain reduction from `-8%` to `-12%` per level and raised the cap from `-70%` to `-85%`.

### Added
- **Map-Level XP Bonus:** Added `Map Level XP Bonus` config (`+15%` XP per completed map level by default) so higher weapon levels remain reachable in longer runs.
- Added `Base XP (Lv 0 to 1)` and `XP Multiplier Per Level` config entries in `REPOConfig`.
- Added full project documentation (`README.md`, `USER_MANUAL.md`, `CHANGELOG.md`, `LICENSE`).

## [1.0.0] - 2026-12-21

### Added
- Initial release of **HostWeaponXP** (100% host-only, zero `.repobundle` assets, vanilla-friend compatible).
- Team-wide per-weapon-type XP tracking for guns and melee weapons.
- Kill XP scaled by enemy difficulty (`Small = 20`, `Medium = 50`, `Heavy = 100`) plus `20%` assist XP for other weapon types that damaged the enemy.
- Host-authoritative damage scaling, gun & melee battery drain refunds, and melee-only heal on kill (`+3 HP` per level).
- Save-synced persistence (`BepInEx/config/HostWeaponXP_Saves/`) tied to R.E.P.O.'s save lifecycle (compatible with `RetryFromLastSave`).
- Vanilla chat level-up announcements and `!wxp` chat command.
