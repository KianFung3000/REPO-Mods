# RoundChaos

A **100% host-only** dual-slot random event & world modifier mod for **R.E.P.O.** (tested on v0.5.4).

At the start of every level, the host rolls **2 simultaneous modifiers** — **1 Chaos Event (Slot 1)** and **1 World Modifier (Slot 2)** — announces them in vanilla chat **and right on the Taxman Truck TV screen**, and displays them in a top-center HUD banner. When the **final extraction completes**, a **Final Extraction Panic (Slot 3)** twist automatically kicks in for the sprint back to the truck! Zero custom assets or `.repobundle` files, so your teammates can play completely **vanilla**.

---

## Slot 1 — Chaos Events (12 Total)

| Event | Chinese | Effect (Default Config) |
| --- | --- | --- |
| **Payday Frenzy** | 发薪狂潮 | All valuables are worth `1.5×` more money. |
| **Unbreakable Cargo** | 防摔神货 | Valuables take `0` impact damage. |
| **Headhunter** | 赏金猎手 | Killing monsters pays cash directly (`$1K / $2K / $4K`). |
| **Turbo Battery** | 超级省电 | All weapons & gear drain `50%` less battery. |
| **Vampire Mode** | 吸血狂潮 | Killing any monster heals `+15 HP`. |
| **Double or Nothing** | 豪赌时刻 | Valuables are worth `2.0×`, but take `1.5×` impact damage. |
| **Boss Bounties** | 巨兽通缉 | Monsters have `1.5×` HP, but pay `2×` Headhunter cash. |
| **Feather Cargo** | 轻如鸿毛 | All valuables are `50%` lighter to carry. |
| **Mega Jackpot** | 天降头奖 | One random valuable on the map is worth `5.0×`! |
| **Flawless Bonus** | 完美零伤 | Finish with `0` team deaths for `+$3K` bonus in the shop. |
| **Stun Lock** | 眩晕拉满 | All weapon/impact stuns on monsters last `2.0×` longer. |
| **Yeet Force** | 起飞击退 | Weapons launch monsters with `2.0×` knockback force. |

## Slot 2 — Simultaneous World Modifiers (8 Total)

| Modifier | Chinese | Effect (Default Config) |
| --- | --- | --- |
| **Moon Gravity** | 月球重力 | Reduces physics gravity to `60%` (objects, monsters, and tumbled players float; resets cleanly on level exit). |
| **Heavy Gravity** | 超重星球 | Increases physics gravity to `140%` (dropped objects slam down faster and feel heavy; actively pulled carts & cargo are automatically stabilized at baseline `100%` gravity so sprinting stays smooth; resets cleanly on level exit). |
| **Poltergeist** | 闹鬼大楼 | Every ~20s, nearby intact doors randomly swing/slam OR broken doors spookily snap back onto their hinges and fix themselves! |
| **Loudmouth** | 大嗓门 | Every `90s`, a random player's **own robot yells out loud in TTS** and alerts nearby monsters (`22m` radius) to their position! |
| **Camp Eject** | 弹射起步 | Staying in the same room (including the truck!) for more than `300s` (5 minutes) launches the camper into a ragdoll yeet! |
| **Hot Potato** | 烫手山芋 | *(Co-op 2+ players only)* Every `300s` (5 minutes), a player's **own robot announces a `15s` bomb in live TTS** (`5s` & `3-2-1` countdown!) — touch a teammate to pass it, touch a monster to blast the monster, or get a hilarious **`0 HP` pure ragdoll yeet**! |
| **Healing Pulse** | 生命脉冲 | All living players slowly heal `+2 HP` every `3s`. |
| **Paper Monsters** | 纸糊怪物 | All monsters spawn with `35%` less HP *(never pairs with Boss Bounties)*. |

## Slot 3 — Final Extraction Panic (5 Escape Twists)

Triggers automatically the moment the **last extraction finishes** and everyone sprints back to the truck:

| Escape Twist | Chinese | Effect (Default Config) |
| --- | --- | --- |
| **Adrenaline Escape** | 肾上腺素 | Instant `+25 HP` team heal + every monster killed during the escape pays `+$2K` bonus cash! |
| **Collapse Tremors** | 塌方地震 | Every `5.5s` physical map tremors hop loose valuables, slam doors, jostle monsters, and occasionally stumble standing players (100% visible to vanilla friends!). |
| **Express Escape** | 限时撤离奖 | Get all living players back inside the truck within `45s` for an instant `+$3K` bonus! |
| **Shockwave Break** | 震撼突围 | Extraction blast stuns (`6s`) and launches active monsters across the map for a clean head start! |
| **Zero-G Escape** | 失重撤离 | Flips gravity to `35%` Moon Gravity for a chaotic float-sprint back to the van *(skipped if Moon Gravity is already active)*. |

## Most Wanted Bounty (Per-Level Monster Contract)

Every level, the Taxman quietly puts a **Most Wanted** bounty on **1 monster type actually present in the current map** (shown on the Taxman Truck TV and `F8` host HUD):
- Killing the Most Wanted monster boosts its dropped **Soul Orb (`EnemyValuable`)** to **`2.0×` dollar value** (synced to all vanilla teammates) and grants a **`5s` shatter-protection shield** so high-strength players don't accidentally smash it!
- Completion pops a silent native `BigMessageUI` banner for the host and posts a quiet Truck TV update (zero player robot TTS).

---

## Installation

1. Open **Thunderstore Mod Manager** → **Settings** → **Profile** → **Import local mod**.
2. Select `RoundChaos-1.3.1.zip`.
3. Launch R.E.P.O. via **Start modded**.

## Documentation

- [User Manual](USER_MANUAL.md)
- [Developer Manual](DEVELOPER_MANUAL.md) — Architecture, `build.ps1`, `xUnit` tests, and CI.
- [Changelog](CHANGELOG.md)

## License

PolyForm Noncommercial License 1.0.0 — Copyright (c) 2026 **KianFung3000**. Noncommercial use and sharing permitted with attribution; commercial use prohibited. See [LICENSE](LICENSE).
