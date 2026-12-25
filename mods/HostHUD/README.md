# HostHUD

A **100% host-only unified 6-page dashboard HUD** for the **R.E.P.O. Host-Only Mod Suite** (tested on v0.5.4) — invisible to vanilla teammates, zero client installs required.

Instead of cluttering your screen with separate mod panels, `HostHUD` combines live status from **RoundChaos**, **WeaponGrind**, **SquadBoard**, **PrankLoot** (with full armed prank types!), **ShrinkCart**, and **SoloSecondWind** into one sleek tabbed overlay.

---

## Controls (Configurable in `REPOConfig`)

- **`F9`** — Toggle `HostHUD` ON / OFF
- **`[`** (`LeftBracket`) — Previous Page (`◀`)
- **`]`** (`RightBracket`) — Next Page (`▶`)

*(Automatically ignores hotkeys while typing in chat or inside pause menus, and renders only on Unity `Repaint` events for near-zero CPU overhead.)*

## 6 Pages

| Page | Title | Contents |
| :---: | :--- | :--- |
| **1/6** | **Overview** | Compact at-a-glance summary of all 6 mods on one card |
| **2/6** | **RoundChaos & Bounty** | Active Slot 1 (Chaos), Slot 2 (World + live timers), Slot 3 (Escape Panic) & **Most Wanted Bounty** |
| **3/6** | **WeaponGrind** | Held weapon XP, damage/drain/heal stats, Lv.5/Lv.10 Evolutions, Killstreak & Top Weapons |
| **4/6** | **SquadBoard** | Live squad Steps, K/D/A, Loot Hauled/Broken, MVP streak & **Extraction Overcharge** count |
| **5/6** | **PrankLoot & ShrinkCart** | Full list of armed prank valuable types & status, active **Mimic Monster 60s** timer, **Runaway Cart** state + `ShrinkCart` scale & shrunken count |
| **6/6** | **Survival Clutch** | `SoloSecondWind` Solo Auto-Revive status or Co-op **Last Man Standing** clutch buffs |

## Installation

1. Open **Thunderstore Mod Manager** → **Settings** → **Profile** → **Import local mod**.
2. Select `HostHUD-1.0.1.zip`.
3. Launch R.E.P.O. via **Start modded**.

## Documentation

- [User Manual](USER_MANUAL.md)
- [Changelog](CHANGELOG.md)

## License

PolyForm Noncommercial License 1.0.0 — Copyright (c) 2026 **KianFung3000**. See [LICENSE](LICENSE).
