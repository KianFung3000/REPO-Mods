# Changelog

All notable changes to **SquadBoard** *(formerly StepBoard / HostStepCounter)* are documented in this file.

## [2.2.0] - 2026-12-24

### Added
- **Extraction Overcharge (`4. Extraction Overcharge`):** Completing an Extraction Point at **`150%+` of quota** (configurable `110–300%`) triggers a Jackpot Surge: adds **`+20%` bonus cash** on top of the extraction surplus payout (synced natively via `ExtractionPointSurplusRPC`), heals every alive teammate within `15m` by **`+15 HP`** (`PlayerHealth.HealOther`), pops a silent native `BigMessageUI` banner for the host, and posts a quiet Taxman Truck TV summary (zero player robot TTS).

## [2.1.1] - 2026-12-22

### Fixed
- **Harmony Patch Signature on `PhysGrabObjectImpactDetector.Break`:** Removed invalid `_loseValue` parameter from `ImpactDetector_Break_Prefix` so all `SquadBoard` patches attach cleanly on R.E.P.O. v0.5.4 (and unpatch cleanly on exit).

### Changed
- **HUD Performance (`EventType.Repaint`):** Optimized `StepHud.Draw()` to execute only during Unity `Repaint` events (~75% less per-frame `OnGUI` CPU work).

## [2.1.0] - 2026-12-22

### Added
- **4 New Skill Badges:**
  - **Field Medic (`医者仁心`):** Tracks teammates revived + HP shared/healed to teammates (neck-sharing HP + team Health Packs); awarded to the top medic (`1+` revive or `20+ HP` healed).
  - **Loot King (`搬砖劳模`):** Proportionally credits extracted valuable `$` by each player's grab time (`ValuableObject.playerGrabbedTime`); awarded to the top hauler (`$500+`).
  - **Wingman (`最佳拍档`):** Awarded to the player with the most combat assists (`2+` assists).
  - **Immortal (`不死之身`):** Co-op survivor badge awarded for finishing a level with `0` deaths while at least one teammate died.
- **2 New Funny Co-op Shame Badges (Separate from Skill Badges):**
  - **Butterfingers (`败家之手`):** Tracks exact valuable `$` broken/smashed — awarded to **every** player who breaks `$4,200+` (no player limit!), displaying `-$X,XXX` right in the shop report and HUD!
  - **Punching Bag (`人形沙包`):** Tracks total HP damage taken from monsters/hazards (`80+ HP`), working for both host and vanilla friends with zero double-counting.
- **Expanded Yearly Wrapped HTML (`Recap_<YYYY>.html`):** Now displays Squad Loot Hauled, Squad Loot Broken, and per-player Saves/Team Heal, Loot Hauled, Broken `$`, and Damage Taken alongside all 9 Skill Badges and 5 Shame Badges.

## [2.0.0] - 2026-12-22

### Changed
- **Rebranded to `SquadBoard` (`local.squadboard`):** Renamed assembly, plugin display name, HUD header (`SQUAD BOARD` / `小队战绩榜`), and repository (`REPO-SquadBoard`) to reflect the full squad scoreboard & career Wrapped feature set. Automatically reads legacy `StepBoard_History/yearly_<YYYY>.json` files so existing 2026 stats carry over seamlessly!
- Scrubbed remaining leftover "WeChat-style" text from config descriptions and HUD comments.

### Added
- **Auto-Generated Wrapped HTML Yearly Recap (`Documents\REPO_SquadBoard\Recap_<YYYY>.html`):** Automatically exports a sleek dark-mode Wrapped HTML summary after every completed level — featuring squad distance (km & marathon comparison), best single-level steps, K/D/A, dead time, times revived, teammates revived, best MVP streak, and skill + shame badge pills (English & Chinese) — and mirrors a copy right into your Windows `Documents\REPO_SquadBoard\` folder (`Mirror Recap To Documents`, default `true`).
- **Expanded Lifetime & Level Stats:** Now tracks **Time Spent Dead**, **Best Single-Level Steps**, **Total Times Revived**, and **Teammates Revived** (credited via death-head grabber tracking on extraction revives).
- **Rivalry & MVP / `HARD CARRY` Streaks:** Tracks consecutive MVP / `HARD CARRY` wins across levels, announces active `2+` streaks and streak-breaking rivalries in chat, displays the active streak in the `F6` HUD header, and records each player's **Best Streak** in yearly history.
- **Optional Co-op Funny Shame Badges (`Show Shame Badges = true`):** Separate from skill badges (never affect `★` totals or `HARD CARRY`), awarded in 2+ player lobbies: *Cardio Fraud* (`躺平冠军`), *Pro Spectator* (`专业观战`), and *Pacifist* (`和平大使`).
- Added unit test coverage for Shame Badges, Rivalry Streaks, and Best Single-Level Steps tracking.

## [1.4.1] - 2026-12-22

### Changed
- Cleaned up mod description, README, and Chinese HUD header (`步数榜 & KDA`) to remove "WeChat Steps" wording.
- Added `build.ps1`, `.gitattributes`, `.editorconfig`, `DEVELOPER_MANUAL.md`, `xUnit` tests (`tests/StepBoard.Tests.csproj`), and GitHub Actions CI.

## [1.4.0] - 2026-12-22

### Added
- **Multi-Badge Stacking & `[HARD CARRY]` Sweep:** Players earning 2 titles now display both stacked (`[Step King] [MVP]`), and sweeping 3+ categories in a level awards **`[HARD CARRY]` / `[绝世大腿]`**.
- **Run Badge Counter & Shop Recap:** Tracks total badges earned across the run (shown as `★N` on the `F6` HUD and in chat) and posts a `[Recap]` / `[称号总结]` breakdown of every player's earned titles.
- **Yearly History Logging:** Automatically records cumulative yearly steps, KDA, run/hide time, and badge counts in `BepInEx/config/StepBoard_History/yearly_<YYYY>.json` to power future Yearly Recaps.

## [1.3.0] - 2026-12-22

### Changed
- **Rebranded to `StepBoard`:** Renamed assembly, plugin display name, GUID (`local.stepboard`), and repository (`REPO-StepBoard`) to match the arcade mod suite (`RoundChaos`, `WeaponGrind`, `StepBoard`, `SoloSecondWind`).

## [1.2.0] - 2026-12-21

### Fixed
- **Chinese Font Rendering:** Loads a dynamic CJK OS font (`Microsoft YaHei` / fallback) when `Language = Chinese` so Chinese HUD labels and titles render crisply instead of boxes.
- **Pause / Menu Auto-Hide:** Automatically hides the local HUD whenever ESC, Settings, or `REPOConfig` menus are open.

### Added
- Added **`HUD Offset X`**, **`HUD Offset Y`**, and **`HUD Scale`** settings in `REPOConfig` (`3. HUD`).

## [1.1.0] - 2026-12-21

### Added
- **Local Host HUD Overlay:** Added a live top-right Steps & KDA overlay card rendered locally on the host's screen (zero network impact on vanilla friends).
- Added **`Show Local HUD`** (`true`) and **`Toggle HUD Key`** (`F6`) settings in `REPOConfig`.

## [1.0.0] - 2026-12-21

### Added
- Initial release of **HostStepCounter** (100% host-only, vanilla-friend compatible).
- Tracks **Steps** (horizontal distance), **KDA (Kills / Deaths / Assists)**, **Run Time**, and **Hide/Crouch Time** for all players during levels.
- Automatic end-of-level leaderboard broadcast in the shop + configurable live report hotkey (default `J`).
- Fun titles (`Step King` / `步数冠军`, `MVP` / `杀神`, `Sprinter` / `飞毛腿`, `Hide Master` / `伏地魔`).
- English & Chinese language toggle, `Show KDA` toggle, and full `REPOConfig` support.
