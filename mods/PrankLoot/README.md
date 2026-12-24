# PrankLoot

A **100% host-only co-op comedy mod** for **R.E.P.O.** (tested on v0.5.4) — works seamlessly with vanilla teammates!

On every level, `PrankLoot` secretly arms **1–2 random valuables** (capped at half the valuables on the map) with **8 hilarious physical pranks** — plus a **9th cart prank (`Runaway Cart`)**!

---

## 9 Prank Types (All Toggleable in `REPOConfig`)

| Prank | 中文名 | Damage | What Happens |
| :--- | :--- | :---: | :--- |
| **Ambush Bonk** | 贴脸撞飞 | `0 HP` | On first lift, visibly lunges straight into the player, launches them in a **random direction with random force**, and glides innocently back to its original spot! |
| **Lead Brick** | 突然变铅球 | `0 HP` | On first lift, suddenly becomes **10× heavier** for `3s` like a solid lead brick, then snaps back to normal weight. |
| **Runaway Hopper** | 长腿逃跑 | `0 HP` | On first lift, breaks free and **hops frantically away from you around the room for `4s`** (zigzagging, break-protected) before calming down! |
| **Beyblade Spin** | 电钻陀螺 | `0 HP` | On first lift, spins wildly at insane speed like a power drill in your grip for `3s`, then calmly stops. |
| **Delayed Ambush** | 延迟回马枪 | `0 HP` | Acts **100% normal** on first lift so you relax — then **5–8 seconds later** suddenly bonks and launches you, and glides back to its original spot! |
| **Armed Valuable** | 武装宝物 | `10 HP` | On first lift, briefly locks onto you like the **Blind Huntsman**, fires a surprise gunshot (**`10 HP`** damage + knockback + recoil + alerts nearby monsters), and glides back to its original spot! |
| **Mimic Monster** | 宝箱怪 | Real Monster | **True Mimic!** Prefers cheaper valuables (`≤ $3.5K`); on first lift, consumes the fake valuable and transforms it into **1 of 5 terrifying monsters** (**Robe**, **Headman**, **Reaper**, **Huntsman**, or **Laser Clown**) that hunts you for **`60s`** (1 minute) before despawning! |
| **Loot Vortex** | 黑洞磁铁 | `0 HP` | **Mini Black Hole!** On first lift, hovers & spins for `4s`, pulling all nearby loose valuables within `6m` (all break-protected!) into a hilarious floating clump before dropping them safely. |
| **Runaway Cart** | 叛逆推车 | `0 HP` | Once per level (`65%` chance), a cart pulled with cargo suddenly bolts forward for **`5s`** (break-protected)! Actively dodges pits; if it still falls into a pit, teleports the cart + all cargo right in front of an alive teammate in **another room**! |

---

## Installation

1. Open **Thunderstore Mod Manager** → **Settings** → **Profile** → **Import local mod**.
2. Select `PrankLoot-1.2.0.zip`.
3. Launch R.E.P.O. via **Start modded**.

## Documentation

- [User Manual](USER_MANUAL.md)
- [Developer Manual](DEVELOPER_MANUAL.md)
- [Changelog](CHANGELOG.md)

## License

PolyForm Noncommercial License 1.0.0 — Copyright (c) 2026 **KianFung3000**. Noncommercial use and sharing permitted with attribution; commercial use prohibited. See [LICENSE](LICENSE).
