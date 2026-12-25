# WeaponGrind *(formerly HostWeaponXP)*

A **100% host-only** weapon XP and leveling mod for **R.E.P.O.** (tested on v0.5.4).

Earn experience by killing and assisting against monsters with guns and melee weapons. Because `WeaponGrind` adds **zero custom 3D assets or `.repobundle` files**, your teammates can play completely **vanilla** (no mods installed) — they will never get stuck on loading and will still benefit from upgraded weapon stats and chat level-up announcements.

---

## Features

- **100% Host-Only & Vanilla-Friend Safe** — Only the host needs the mod installed.
- **Per-Weapon-Type Mastery (Team-Wide)** — All weapons of the same type share XP across the team (e.g., all Shotguns share Shotgun XP, all Sledge Hammers share Sledge Hammer XP).
- **Kill + Assist XP**
  - **Kill XP (100%):** Small enemy = `20 XP`, Medium enemy = `50 XP`, Heavy/Boss enemy = `100 XP`.
  - **Assist XP (20%):** Any other weapon type that damaged the monster before it died — **or a teammate assisting with the same weapon type** (total `120%` XP for that weapon!) — earns `20%` of the kill XP.
  - **Map-Level XP Scaling:** `+15%` bonus XP per completed map level (Map 5 = `1.6×`, Map 10 = `2.35×`).
- **Exponential (`×2`) XP Curve**
  - Lv.0 → 1 = `100`, Lv.1 → 2 = `200`, Lv.2 → 3 = `400`, Lv.3 → 4 = `800`, etc. (Max Lv. `10`, configurable).
- **Automatic Stat Scaling per Level**
  - **Damage:** `+25%` per level (Lv.5 = `2.25×`, Lv.10 = `3.5×`).
  - **Battery Efficiency:** `-12%` battery drain per level, capped at `-85%`.
  - **Melee-Only Heal on Kill:** `+3 HP` per level when getting a kill with a melee weapon (Lv.10 = `+30 HP`).
  - **Stun Duration:** Intentionally left vanilla.
- **Personal Lv.5+ Per-Round Roguelike Evolutions (20 Total — 10 Gun & 10 Melee, including 6 Cursed!)** — Once any weapon reaches **Lv.5** (configurable), each player automatically rolls a fresh personal evolution **every level** (no back-to-back repeats, zero typing, works for vanilla teammates!):
  - **Guns (7 Normal + 3 Cursed):** *Burst Fire* (3-round burst, `1.26×` DPS), *Heavy Sniper* (`+35%` DMG), *Shockwave* (`+15%` DMG & `2.0×` knockback), *Crit Shot* (`25%` chance for `1.75×` crit), *Eco Core* (`-65%` extra battery drain), *Bounty Hunter* (`+$1K` cash per kill), *Siphon Rounds* (`+8 HP` per kill), plus **Cursed** high-risk/high-reward rolls: *Overheated* (`+50%` DMG, `1.75×` drain & `-4 HP/shot`), *Cursed Trigger* (`+40%` DMG, `25%` misfire for `1` DMG), and *Power Drain* (`+45%` DMG, `2×` battery drain).
  - **Melee (7 Normal + 3 Cursed):** *Vampire Blade* (`1.5×` kill heal & `+2 HP/hit`), *Titan Slam* (`+20%` DMG & `2.2×` knockback), *Executioner* (`+40%` DMG vs. `<50%` HP or Boss), *Berserker* (up to `+50%` DMG at low HP), *Crit Cleaver* (`25%` chance for `1.8×` crit), *Team Siphon* (`+10 HP` whole team on kill), *Bounty Cleaver* (`+$1K` cash per melee kill), plus **Cursed** rolls: *Blood Pact* (`+50%` DMG & `-4 HP/hit`), *Brittle Giant* (`+40%` DMG, `2.2×` knockback & `2×` drain), and *Gambler's Edge* (`75%` `+40%` DMG / `25%` half DMG).
  - Cursed evolutions can be toggled on/off anytime via `Include Cursed Evolutions` in `REPOConfig`.
  - **Lv.10 Ascended Dual Evolutions:** Reaching **Lv.10** (configurable) lets each player roll **2 distinct random evolutions at once** — any Normal/Cursed mix (2 Normal, Normal + Cursed, or double Cursed chaos!) — with all hit, battery, and kill effects stacking cleanly!
- **Co-op Weapon Synergy** — When two different players hit the same monster with different weapon types within `6s` (e.g., Gun + Melee or Tranq + Shotgun), trigger a **`+20%` Combo Shatter** damage burst, a live chat & HUD callout, and **`+15%` bonus kill & assist XP** when the monster goes down!
- **Killstreak Momentum** — Chaining kills without dying grants escalating bonus weapon XP (**3+ kills:** `+15%` *HOT STREAK*, **5+ kills:** `+25%` *ON FIRE*, **8+ kills:** `+35%` *UNSTOPPABLE*) plus chat milestone callouts and an active streak banner on the `F7` HUD (resets on death or end of level).
- **Save-Synced Progression (Compatible with `RetryFromLastSave`)** — Progress is linked to your R.E.P.O. save file and written when the game saves between levels, so failed attempts roll back cleanly if your team wipes.
- **Local Host HUD Overlay (`F7` to toggle)** — Shows a live gold Weapon XP card in the top-left corner of your screen with your currently held weapon's XP progress bar, active stat bonuses, a 3-second **`LEVEL UP!`** flash banner, automatic pause-menu hiding, `Repaint`-only low-overhead rendering, and configurable X/Y offset & scale (purely local, invisible to vanilla friends).
- **Hotkey Progress Report & Quiet Level-Ups** — Level-up chat TTS is **muted by default** (`Announce Level Ups In Chat = false`) so no player's robot speaks level-ups aloud (visible silently on the `F7` HUD); the host can still press **`K`** (configurable in `REPOConfig`) to post current weapon levels & XP anytime.
- **Full `REPOConfig` Support** — Every XP value, multiplier, cap, and stat bonus can be adjusted in-game.

---

## XP & Scaling Table (Default Config)

| Level | XP Required | Damage Multiplier | Battery Drain Reduction | Melee Heal / Kill |
| :---: | :---: | :---: | :---: | :---: |
| 1 | 100 | 1.25× (+25%) | -12% | +3 HP |
| 2 | 200 | 1.50× (+50%) | -24% | +6 HP |
| 3 | 400 | 1.75× (+75%) | -36% | +9 HP |
| 4 | 800 | 2.00× (+100%) | -48% | +12 HP |
| 5 | 1,600 | 2.25× (+125%) | -60% | +15 HP |
| 6 | 3,200 | 2.50× (+150%) | -72% | +18 HP |
| 7 | 6,400 | 2.75× (+175%) | -84% | +21 HP |
| 8 | 12,800 | 3.00× (+200%) | -85% (cap) | +24 HP |
| 9 | 25,600 | 3.25× (+225%) | -85% (cap) | +27 HP |
| 10 | 51,200 | 3.50× (+250%) | -85% (cap) | +30 HP |

---

## Installation

### Option 1 — Thunderstore Mod Manager (Recommended)
1. Download the latest `WeaponGrind-<version>.zip` from Releases (or build it locally).
2. Open **Thunderstore Mod Manager** → **Settings** → **Profile** → **Import local mod**.
3. Select the `.zip` file and launch R.E.P.O. via **Start modded**.

### Option 2 — Manual Install
1. Install **BepInExPack** (`5.4.2305` or newer).
2. Copy `WeaponGrind.dll` into `BepInEx/plugins/WeaponGrind/`.
3. Launch the game.

---

## Building from Source

Requires **.NET SDK** (tested with .NET 10 SDK targeting `netstandard2.1`) and a local R.E.P.O. + BepInEx installation:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1
```

You can override the default game/BepInEx paths via MSBuild properties:

```powershell
dotnet build HostWeaponXP.csproj -c Release `
  -p:GameManagedDir="C:\Program Files (x86)\Steam\steamapps\common\REPO\REPO_Data\Managed" `
  -p:BepInExCoreDir="C:\Path\To\BepInEx\core"
```

---

## Documentation

- [User Manual](USER_MANUAL.md) — Detailed guide to XP mechanics, chat commands, config options, and troubleshooting.
- [Developer Manual](DEVELOPER_MANUAL.md) — Architecture, Harmony patch targets, and build/packaging guide.
- [Changelog](CHANGELOG.md) — Version history and release notes.

## License

PolyForm Noncommercial License 1.0.0 — Copyright (c) 2026 **KianFung3000**. Noncommercial use and sharing permitted with attribution; commercial use prohibited. See [LICENSE](LICENSE).
