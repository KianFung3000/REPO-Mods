# WeaponGrind — User Manual

Welcome to **WeaponGrind** *(formerly HostWeaponXP)*! This guide explains how the mod works in-game, how to configure it, and how it interacts with vanilla teammates and save files.

---

## 1. Multiplayer & Host-Only Behavior

- **Only the host needs to install `WeaponGrind`.**
- Your teammates can play **completely vanilla** (launched straight from Steam with no mods).
- When **either you or a vanilla teammate** shoots or hits a monster with a weapon, the host tracks the hit, applies your upgraded damage/battery/heal bonuses, and awards XP automatically.
- Because `WeaponGrind` does **not** add any custom 3D models or `.repobundle` items, vanilla teammates will never get stuck on loading screens.

---

## 2. How Weapon XP Works

### Per-Weapon-Type Mastery
XP is tracked **per weapon type** across the whole team:
- Every **Shotgun** shares Shotgun XP.
- Every **Sledge Hammer** shares Sledge Hammer XP.
- If a weapon is lost or you buy a second one in the shop, it immediately inherits your team's mastery level for that weapon type.

### Earning XP (Kills & Assists)
When a monster dies to a weapon:
1. **Killer Weapon (100% XP):** The weapon type that dealt the final hit receives full kill XP based on the monster's danger tier:
   - **Difficulty 1 (Small):** `20 XP`
   - **Difficulty 2 (Medium):** `50 XP`
   - **Difficulty 3 (Heavy / Boss):** `100 XP`
2. **Assisting Hits (20% XP):**
   - Every *other* weapon type that damaged that monster earlier in the fight earns `20%` of the kill XP.
   - **Same-Weapon Teamwork Bonus:** If a **different teammate** assists using the **same weapon type** as the killer (e.g., you shoot with a Shotgun and your friend finishes it with a Shotgun), that weapon receives **100% Kill XP + 20% Assist XP = 120% total XP**! (A single player hitting twice with the same weapon does not self-assist.)
3. **Map-Level Bonus:** Kill XP increases by **`+15%` per completed map level** (`1.0×` on Map 1, `1.15×` on Map 2, `1.60×` on Map 5, `2.35×` on Map 10).

### Leveling Curve
Required XP doubles each level (`BaseXP × 2^currentLevel`):
- Lv.0 → Lv.1: `100 XP`
- Lv.1 → Lv.2: `200 XP`
- Lv.2 → Lv.3: `400 XP`
- Lv.3 → Lv.4: `800 XP`
- Lv.4 → Lv.5: `1,600 XP`
- …up to **Max Level 10** (`51,200 XP`).

---

## 3. Level-Up Bonuses

| Stat | Applies To | Default Effect |
| --- | --- | --- |
| **Damage** | Guns & Melee | `+25%` damage per level (Lv.10 = `3.5×`) |
| **Battery Efficiency** | Guns & Melee | `-12%` battery drain per level (capped at `-85%`) |
| **Heal on Kill** | **Melee only** | `+3 HP × level` healed on kill (Lv.10 = `+30 HP`) |
| **Stun Duration** | — | Unchanged (vanilla) |

> **Tip:** By default, Melee Heal on Kill heals the player who got the kill (works for both host and vanilla friends). You can toggle `Melee Heal Whole Team = true` in config if you want melee kills to heal all living teammates.

### Personal Lv.5+ Per-Round Roguelike Evolutions (20 Total)
Once any weapon reaches **Lv.5** (configurable via `Evolution Unlock Level`), **each player** automatically rolls a fresh personal evolution **every level** (no back-to-back repeats, zero chat typing — shown silently as `[Evolution]` on your `F7` HUD; optional chat TTS via `Announce Level Ups In Chat`, muted by default):

#### Guns (7 Normal + 3 Cursed)
| Evolution | Type | Effect |
| --- | :---: | --- |
| **Burst Fire** | Normal | Fires 2 rapid follow-up shots (3-round burst total, `0.42×` per bullet = `1.26×` DPS) |
| **Heavy Sniper** | Normal | `+35%` extra single-shot damage |
| **Shockwave** | Normal | `+15%` extra damage + `2.0×` knockback force |
| **Crit Shot** | Normal | `25%` chance for a `1.75×` critical hit |
| **Eco Core** | Normal | `-65%` extra battery drain reduction |
| **Bounty Hunter** | Normal | `+$1K` bonus team cash on every kill |
| **Siphon Rounds** | Normal | `+8 HP` healed on every kill |
| **Overheated** | **Cursed** | `+50%` damage, `1.75×` battery drain & `-4 HP` recoil per shot |
| **Cursed Trigger** | **Cursed** | `+40%` damage, but `25%` chance to misfire for `1` DMG |
| **Power Drain** | **Cursed** | `+45%` damage, but `2.0×` battery drain |

#### Melee (7 Normal + 3 Cursed)
| Evolution | Type | Effect |
| --- | :---: | --- |
| **Vampire Blade** | Normal | `1.5×` melee heal-on-kill + `+2 HP` healed on every hit |
| **Titan Slam** | Normal | `+20%` extra damage + `2.2×` knockback force |
| **Executioner** | Normal | `+40%` bonus damage vs. monsters below `50%` HP or Difficulty 3 (Boss) |
| **Berserker** | Normal | Up to `+50%` bonus damage as your HP drops |
| **Crit Cleaver** | Normal | `25%` chance for a `1.8×` critical strike |
| **Team Siphon** | Normal | Kills heal the whole living team for `+10 HP` |
| **Bounty Cleaver** | Normal | `+$1K` bonus team cash on every melee kill |
| **Blood Pact** | **Cursed** | `+50%` damage, but drains `-4 HP` on every melee hit |
| **Brittle Giant** | **Cursed** | `+40%` damage + `2.2×` knockback, but `2.0×` battery drain |
| **Gambler's Edge** | **Cursed** | `75%` chance for `+40%` damage, `25%` chance for half (`0.5×`) damage |

By default, evolutions re-roll fresh on every new level (`Reroll Evolutions Every Level = true`) and Cursed evolutions are enabled (`Include Cursed Evolutions = true`). Both can be toggled anytime in `REPOConfig`.

### Lv.10 Ascended Dual Evolutions
When a weapon reaches **Lv.10** (configurable via `Ascended Dual Evolution Level`), each player automatically rolls **2 distinct random evolutions simultaneously** every round — with **no restriction** between Normal and Cursed (you can roll Double Normal, Normal + Cursed, or Double Cursed!). All damage, knockback, battery drain, and kill effects stack together cleanly, and Ascended weapons are highlighted with `[ASC]` in purple on your `F7` HUD.

### Co-op Weapon Synergy
When **two different players** damage the same monster using **two different weapon types** within `6` seconds (for example, your friend hits with a Tranq Gun or Sword and you follow up with a Shotgun):
- The follow-up hit triggers a **`+20%` Combo Shatter** damage bonus (full blast covered on multi-pellet weapons, with a `2.5s` per-monster cooldown).
- Announces `[WXP] COMBO! PlayerA (WeaponA) + PlayerB (WeaponB) -> +20% DMG!` in vanilla chat and flashes a cyan banner on your `F7` HUD.
- When that monster dies, both the killer and assisting weapons gain **`+15%` bonus Synergy XP**.

### Killstreak Momentum
Chaining monster kills without dying builds personal **Killstreak Momentum** (resets if you die or when the level ends):
- **3–4 kills (`HOT STREAK`):** `+15%` bonus weapon XP on kills.
- **5–7 kills (`ON FIRE`):** `+25%` bonus weapon XP on kills.
- **8+ kills (`UNSTOPPABLE`):** `+35%` bonus weapon XP on kills.
- Announces milestones in vanilla chat (and when a streak ends on death) and displays your active streak in orange on the `F7` HUD.

---

## 4. Local Host HUD, Level-Up Alerts & Hotkey Progress Report

- **Local Host HUD Overlay (`F7` to toggle):** Displays a live Weapon XP card in the top-left corner during levels and in the shop (automatically hides when ESC / Settings / REPOConfig menus are open; optimized to draw only on `Repaint` events; visible only to you):
  - Highlights your **currently held weapon** with a live XP progress bar and active `+DMG%`, `-Drain%`, and melee `+HP/kill` bonuses.
  - Shows a 3-second golden **`LEVEL UP!`** banner & row glow whenever a weapon levels up.
  - Lists your team's top leveled weapons below with mini XP bars.
  - Press **`F7`** anytime (configurable in `REPOConfig`) to hide/show the HUD.
- **Automatic Announcements:** Whenever any weapon levels up, the host posts a message in vanilla chat so everyone sees it:
  ```text
  [WXP] Shotgun Lv.2! (+50% DMG, -24% Drain)
  ```
- **Hotkey Progress Report (`K` by default):** Press **`K`** anytime (while not typing in chat) to broadcast the team's top 5 leveled weapons and current XP to vanilla chat so both you and your unmodded teammates can see it:
  ```text
  [WXP] Shotgun Lv.2 (140/400) | Sledge Hammer Lv.1 (60/200)
  ```
  - You can rebind **`Report Key`** to any key in **REPOConfig** under **`WeaponGrind → 1. General`** (or set it to `None` to disable it).
  - Includes a `1.5s` cooldown and ignores presses while the chat box is open.

---

## 5. Saving & Rollback (`RetryFromLastSave` Compatible)

Weapon XP files are stored locally on the host in:
```text
BepInEx/config/HostWeaponXP_Saves/<SaveName>.json
```

- **When it saves:** Only when R.E.P.O. saves the run (between levels / shop).
- **If the whole team wipes:**
  - With **`RetryFromLastSave`**, reloading the save restores your weapon levels from the start of that level — keeping all progress from earlier levels while rolling back XP earned during the failed attempt.
  - Starting a brand-new run starts fresh at Lv.0.

---

## 6. Configuration (`REPOConfig` or `.cfg` file)

You can edit all settings in-game using **REPOConfig** under **`WeaponGrind`**, or manually edit `BepInEx/config/local.weapongrind.cfg`:

### `[1. General]`
- `Enabled` (`true`) — Master on/off switch.
- `Max Level` (`10`) — Maximum weapon level (`0` = unlimited).
- `Announce Level Ups In Chat` (`true`) — Broadcast level-ups in vanilla chat.
- `Report Key` (`K`) — Host hotkey to broadcast current weapon levels & XP to team chat (`None` to disable).
- `Show Local HUD` (`true`) — Show/hide the live top-left Weapon XP overlay on your screen.
- `Toggle HUD Key` (`F7`) — Hotkey to toggle the local HUD overlay on/off (`None` to disable).

### `[2. XP & Leveling]`
- `Base XP (Lv 0 to 1)` (`100`) — XP needed for Level 1.
- `XP Multiplier Per Level` (`2.0`) — Multiplier per level (`2.0` = doubles each level).
- `Map Level XP Bonus` (`0.15`) — Extra XP multiplier per completed map level.
- `Small Enemy Kill XP` (`20`) / `Medium Enemy Kill XP` (`50`) / `Heavy Enemy Kill XP` (`100`).
- `Assist XP Percent` (`0.20`) — Fraction of kill XP given to assisting weapon types.

### `[3. Weapon Stats]`
- `Damage Bonus Per Level` (`0.25`) — `+25%` per level.
- `Battery Drain Reduction Per Level` (`0.12`) — `-12%` per level.
- `Max Battery Drain Reduction` (`0.85`) — Maximum reduction cap (`-85%`).
- `Melee Heal On Kill Per Level` (`3`) — HP healed per level on melee kill (`0` = disabled).
- `Melee Heal Whole Team` (`false`) — Heal all living teammates instead of only the killer.

### `[3b. Evolutions]`
- `Enable Lv.5 Evolutions` (`true`) — Enable/disable automatic personal roguelike evolutions.
- `Evolution Unlock Level` (`5`) — Weapon level required to roll personal evolutions.
- `Ascended Dual Evolution Level` (`10`) — Weapon level required to roll 2 distinct random evolutions simultaneously (any Normal/Cursed mix).
- `Reroll Evolutions Every Level` (`true`) — Re-roll a fresh evolution every level (no back-to-back repeats) instead of locking it for the whole run.
- `Include Cursed Evolutions` (`true`) — Include high-risk/high-reward Cursed evolutions (negative trade-offs like HP drain, double battery drain, or misfires) in the per-round roll pool.

### `[3c. Synergy & Streaks]`
- `Enable Co-op Weapon Synergy` (`true`) — Enable Combo Shatter bonus hits when two players hit the same monster with different weapons.
- `Synergy Damage Bonus` (`0.20`) — Bonus damage multiplier on a Co-op Synergy combo hit (`+20%`).
- `Synergy Window Seconds` (`6.0`) — Time window (seconds) for a teammate's hit to combo with yours.
- `Synergy Bonus XP Percent` (`0.15`) — Extra kill & assist XP when a monster dies after a Co-op Synergy combo (`+15%`).
- `Enable Killstreak Momentum` (`true`) — Enable bonus XP & milestone callouts for chaining kills without dying.
- `Killstreak Start Threshold` (`3`) — Kills without dying needed to start Killstreak Momentum.

### `[4. HUD]`
- `HUD Offset X` (`0`) / `HUD Offset Y` (`0`) — Pixel offset from the top-left corner.
- `HUD Scale` (`1.0`) — Scale multiplier for the local HUD (`0.6` – `2.0`).

---

## 7. Troubleshooting

- **Hotkey report (`K`) doesn't trigger:** Make sure you are the **host** (or playing singleplayer), the chat input box is closed, and `Report Key` in `REPOConfig` is not set to `None` or conflicting with another mod's keybind.
- **Old config values after updating:** Delete `BepInEx/config/local.weapongrind.cfg` and relaunch to regenerate the latest defaults.
- **Checking logs:** Open `BepInEx/LogOutput.log` and search for `WeaponGrind` — every kill, assist, save, and load is logged there.
- **For Developers:** See [DEVELOPER_MANUAL.md](DEVELOPER_MANUAL.md) for architecture, build scripts, and unit tests.
