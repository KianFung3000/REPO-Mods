# SquadBoard *(formerly StepBoard / HostStepCounter)*

A **100% host-only** squad scoreboard, KDA/revive tracker, badge & rivalry engine, and Yearly Wrapped HTML generator for **R.E.P.O.** (tested on v0.5.4).

Tracks every player's **Steps walked**, **KDA (Kills / Deaths / Assists)**, **Run / Hide / Dead time**, and **Revives & Teammate Saves** during each level, posts a ranked scoreboard with skill badges, co-op shame badges, and rivalry streaks to vanilla chat, and automatically exports a dark-mode **Wrapped Yearly Recap HTML page** straight into your `Documents\REPO_SquadBoard\` folder. Zero custom assets or `.repobundle` files, so your teammates can play completely **vanilla**.

---

## Features

- **100% Host-Only & Vanilla-Friend Safe** — Only the host needs the mod installed.
- **Comprehensive Squad Tracking:**
  - **Steps & Distance:** Horizontal distance walked (`1m = 1.35 steps` default, ignoring teleports/spawns) + **Best Single-Level Steps**.
  - **KDA (Kills / Deaths / Assists):** Tracks monster kills, player deaths (including after revives), and assists from any weapon or thrown object.
  - **Run / Hide / Dead Time:** Tracks sprint time, crouch/crawl hide time, and total time spent dead.
  - **Revives & Team Healing:** Counts total times revived, **Teammates Revived**, and **HP healed to teammates** (neck HP sharing + team Health Packs).
  - **Loot Hauled, Loot Broken & Damage Taken:** Tracks proportional `$` value delivered to extraction points, exact `$` lost when someone drops/smashes valuables, and total HP damage taken from monsters.
- **9 Skill Badges, `[HARD CARRY]` Sweep, Rivalry Streaks & 5 Co-op Shame Badges:**
  - **Skill Badges (stack 1–2, or 3+ → `[HARD CARRY]` / `[绝世大腿]`):** *Step King* (`步数冠军`), *MVP* (`杀神`), *Sprinter* (`飞毛腿`), *Hide Master* (`伏地魔`), *Field Medic* (`医者仁心`), *Loot King* (`搬砖劳模`), *Wingman* (`最佳拍档`), and *Immortal* (`不死之身`).
  - **Rivalry & MVP Streaks:** Tracks consecutive MVP / `HARD CARRY` wins across levels and announces hot streaks & streak-breaking rivalries in chat and on the `F6` HUD!
  - **Optional Funny Shame Badges *(Co-op 2+ Players Only)*:** *Cardio Fraud* (`躺平冠军`), *Pro Spectator* (`专业观战`), *Pacifist* (`和平大使`), *Butterfingers* (`败家之手 -$X,XXX`), and *Punching Bag* (`人形沙包`) — displayed separately in coral/parentheses so they never inflate `★` totals or affect `HARD CARRY`.
- **Auto-Generated Wrapped Yearly Recap (`Documents\REPO_SquadBoard\Recap_<YYYY>.html`):**
  - Logs cumulative yearly stats (steps, best single-level steps, KDA, dead time, times revived, teammates revived, best MVP streak, and all skill + shame badges) to `BepInEx/config/SquadBoard_History/yearly_<YYYY>.json` (auto-reads legacy `StepBoard_History` data so no stats are lost!).
  - Automatically generates a dark-mode **Wrapped HTML Recap page** after every completed level and mirrors it straight into **`Documents\REPO_SquadBoard\Recap_<YYYY>.html`** so you can double-click and view it in your browser anytime!
- **Extraction Overcharge (Greed Jackpot):** Completing an Extraction Point at **`150%+` of quota** triggers an Overcharge surge: **`+20%` extra surplus payout** (synced natively to vanilla teammates) + **`+15 HP` heal** for every alive teammate within `15m`, announced quietly via host `BigMessageUI` + Taxman Truck TV (zero robot TTS).
- **Local Host HUD Overlay (`F6` to toggle):** Live top-right `SQUAD BOARD` / `小队战绩榜` card with Chinese OS font (`Microsoft YaHei`), active streak header, coral shame badge lines, automatic pause-menu hiding, and configurable X/Y offset & scale.
- **Auto-Report in Shop & Live Report Hotkey (`J`):** Posts the ranked scoreboard, rivalry callout, and Run Badge Recap automatically upon entering the shop (or anytime on keypress `J`).
- **English & Chinese Support:** Switch between `English` and `Chinese` right inside `REPOConfig`.

---

## Installation

### Option 1 — Thunderstore Mod Manager (Recommended)
1. Open **Thunderstore Mod Manager** → **Settings** → **Profile** → **Import local mod**.
2. Select `SquadBoard-2.2.0.zip` *(remove any older `StepBoard` copy to avoid duplicates)*.
3. Launch R.E.P.O. via **Start modded**.

### Option 2 — Manual Install
1. Install **BepInExPack** (`5.4.2305` or newer).
2. Copy `SquadBoard.dll` into `BepInEx/plugins/SquadBoard/`.

---

## Documentation

- [User Manual](USER_MANUAL.md)
- [Developer Manual](DEVELOPER_MANUAL.md) — Architecture, `build.ps1`, `xUnit` tests, and CI.
- [Changelog](CHANGELOG.md)

## License

PolyForm Noncommercial License 1.0.0 — Copyright (c) 2026 **KianFung3000**. Noncommercial use and sharing permitted with attribution; commercial use prohibited. See [LICENSE](LICENSE).
