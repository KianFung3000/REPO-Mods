# R.E.P.O. Host-Only Mod Suite

A collection of **100% host-only, vanilla-friend compatible** mods for **R.E.P.O.** (tested on v0.5.4) built in C# / Unity / BepInEx by **KianFung3000**.

> **Zero client installs required** — only the host needs these mods installed. Unmodded friends can join directly with zero asset mismatches, zero disconnects, and full physics/gameplay sync.

---

## Mod Catalog

| Mod | Category | Version | Summary |
| :--- | :--- | :---: | :--- |
| **[WeaponGrind](mods/WeaponGrind)** | Combat & Progression | `v2.1.2` | Weapon XP & leveling, 20 roguelike evolutions (incl. Cursed), Lv.10 Ascended dual evolutions, Co-op Synergy, Killstreak Momentum & `F7` HUD |
| **[RoundChaos](mods/RoundChaos)** | Chaos & Events | `v1.3.1` | Triple-slot Chaos Events (12), World Modifiers (8, incl. self-repairing Poltergeist doors & Heavy Gravity cart stabilization), Final Extraction Panic (5), **Most Wanted Bounty** (`2×` Soul Orb + `5s` shield) & Taxman Truck TV announcer |
| **[PrankLoot](mods/PrankLoot)** | Co-op Comedy | `v1.2.0` | Secretly arms 1–2 prank valuables every level (9 pranks: Ambush Bonk, Lead Brick, Runaway Hopper, Beyblade Spin, Delayed Ambush, 10 HP Armed Valuable, **Loot Vortex**, 60s **Mimic Monster** & 5s pit-teleporting **Runaway Cart**!) |
| **[SquadBoard](mods/SquadBoard)** | Squad Stats & Recap | `v2.2.0` | Squad scoreboard, KDA/revive/dead-time tracker, skill & co-op shame badges, rivalry streaks, **Extraction Overcharge** (`150%+` → `+20%` surplus & `+15 HP` heal) & auto-generated Wrapped HTML Yearly Recap |
| **[ShrinkCart](mods/ShrinkCart)** | Cart QoL | `v1.2.0` | Null-safe cart item shrinker (`0.35×` default, `2.5s` bump-safe grace, silent collision protection) + host-only `CartSprintSync` |
| **[SoloSecondWind](mods/SoloSecondWind)** | Survival Clutch | `v2.1.0` | Standalone solo auto-revive countdown (`10s`, full HP, `5s` shield) **+ Co-op Last Man Standing** clutch boost when 1 survivor remains in multiplayer |
| **[HostHUD](mods/HostHUD)** | Unified Host HUD | `v1.0.1` | Unified 6-page host-only dashboard (`F9` toggle, `[` prev, `]` next) displaying live status from all 6 mods in one clean overlay |

---

## Repository Layout

```text
REPO-Mods/
├── mods/
│   ├── WeaponGrind/       # Weapon XP, evolutions & synergy
│   ├── RoundChaos/        # 3-slot chaos events, world modifiers & escape panic
│   ├── PrankLoot/         # 9 prank types (incl. Loot Vortex, 60s Mimic Monster & Runaway Cart)
│   ├── SquadBoard/        # Squad leaderboard, badges & HTML recap
│   ├── ShrinkCart/        # Null-safe cart shrinker & CartSprintSync
│   ├── SoloSecondWind/    # Solo auto-revive + Co-op Last Man Standing clutch
│   └── HostHUD/           # Unified 6-page host-only dashboard (F9 / [ / ])
├── build-all.ps1          # Run all unit tests & build/package all 7 mods
└── .github/workflows/ci.yml
```

## Quick Build & Test

```powershell
# Run all 6 xUnit test suites and build/package all 6 Thunderstore zips
powershell -ExecutionPolicy Bypass -File .\build-all.ps1 -SyncToModZips
```

## Installation (Thunderstore Mod Manager)

1. Build (or download) the desired `<ModName>-<version>.zip`.
2. Open **Thunderstore Mod Manager** → **Settings** → **Profile** → **Import local mod** → select the `.zip`.
3. Launch R.E.P.O. via **Start modded**.

## License

PolyForm Noncommercial License 1.0.0 — Copyright (c) 2026 **KianFung3000**. Noncommercial use and sharing permitted with attribution; commercial use prohibited. See [LICENSE](LICENSE).
