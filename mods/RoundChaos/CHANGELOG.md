# Changelog

All notable changes to **RoundChaos** are documented in this file.

## [1.3.1] - 2026-12-24

### Changed
- **Camp Eject Time Limit (`5 Minutes`):** Raised default `Camp Eject Time Limit (Seconds)` from `30s` to **`300s` (5 minutes)** (range `15–600s`) so looting large rooms normally doesn't trigger early ejections.
- **Hot Potato Cooldown (`5 Minutes`):** Raised default `Hot Potato Cooldown (Seconds)` from `180s` to **`300s` (5 minutes)** (range `15–600s`).
- **Camp Eject Main-State Guard & Quiet Mode:** Camp Eject timer now only ticks during active gameplay (`GameDirector.gameState.Main`, never during level fade-in/intro) and respects `Announce In Chat` so it won't force player robot TTS when chat announcements are disabled.

## [1.3.0] - 2026-12-24

### Added
- **Most Wanted Bounty (`2d. Most Wanted Bounty`):** Every level, the Taxman puts a **Most Wanted** bounty on 1 monster type actually present in the current map (announced quietly on the Truck TV + compact line in the `F8` host HUD). Eliminating it boosts its dropped Soul Orb (`EnemyValuable`) value to **`2.0×`** (synced to vanilla teammates via `DollarValueSetRPC`), grants a **`5s` shatter-protection shield** so high-strength players don't accidentally smash the drop, and pops a native `BigMessageUI` banner for the host + Truck TV completion alert (zero player robot TTS).

## [1.2.5] - 2026-12-24

### Changed
- **Quiet Level-Start Announcements:** Changed `Announce In Chat` default from `true` to **`false`** so the host's robot no longer reads level-start events aloud in TTS (Taxman Truck TV `Announce On Truck Screen` remains `true` by default).
- **Loudmouth Interval:** Raised default `Loudmouth Shout Interval (Seconds)` from `20s` to **`90s`** (range `10–300s`) so shouts feel punchy instead of noisy.
- **Hot Potato Cooldown:** Increased default `Hot Potato Cooldown (Seconds)` from `30s` to **`180s` (3 minutes)** and expanded the configurable range to `15–300s` so it feels like a fun occasional twist instead of constant spam.

## [1.2.4] - 2026-12-23

### Added
- **Poltergeist Self-Repairing Doors:** Every ~20s Poltergeist tick now rolls **50/50** between slamming a nearby intact door OR **spookily snapping a nearby broken door back onto its hinges** (restoring its `HingeJoint`, rest position/rotation, collision layer, and playing the vanilla `CloseImpulseRPC` thud for all vanilla teammates). Skips broken doors currently held by a player.

### Changed
- **Poltergeist Interval:** Raised default `Poltergeist Door Interval (Seconds)` from `8s` to **`20s`** (range `2–60s`) so haunted door events feel spooky instead of overly frequent.

## [1.2.3] - 2026-12-23

### Fixed
- **Heavy Gravity Cart Steering & Sprint Stability:** Added host-only upward gravity compensation (`Stabilize Carts In Heavy Gravity`, default `true`) in `PhysGrabCart.FixedUpdate` for actively pulled carts and their cargo during **Heavy Gravity**. Eliminates extra floor friction and cart snagging while sprinting (so the grab beam stops snapping off the cart onto random nearby items), while preserving full Heavy Gravity physics for jumping, dropped valuables, monsters, and parked carts.

## [1.2.2] - 2026-12-23

### Fixed
- **Taxman Truck TV Announcer Timing:** Queued `PostToTruckScreen` messages until `TruckScreenText` finishes its level-start intro (`started && !isTyping && currentLineIndex >= textLines.Count`), fixing vanilla `MessageSendCustomRPC` silently dropping early announcements while the Taxman was still typing.
- **Level-Start Announcement State Guard:** Waits for `GameDirector.currentState == Main` before counting down `_announceDelay` so neither Taxman TV nor chat announcements are dropped during level fade-in.

### Changed
- **Gravity Modifier Defaults:** Rebalanced **Heavy Gravity** default from `180%` (`1.80×`) to **`140%` (`1.40×`)** and **Moon Gravity** default from `40%` (`0.40×`) to **`60%` (`0.60×`)** for smoother gameplay feel.
- **Taxman TV Formatting:** Added concise rich-text color headers (`#FFCC33` for Chaos, `#FF5555` for Escape Panic) so multi-slot announcements stay crisp and legible inside the 12-line Truck TV buffer.

## [1.2.1] - 2026-12-22

### Changed
- **HUD Performance (`EventType.Repaint`):** Optimized `EventHud.Draw()` to execute only during Unity `Repaint` events (~75% less per-frame `OnGUI` CPU overhead).

## [1.2.0] - 2026-12-22

### Added
- **Final Extraction Panic (Slot 3 — 5 Newbie-Friendly Escape Twists):** Automatically activates when the final extraction point completes (`RoundDirector.allExtractionPointsCompleted`):
  - **Adrenaline Escape (`肾上腺素`):** Instant `+25 HP` team heal + `+$2K` cash per monster kill during the escape.
  - **Collapse Tremors (`塌方地震`):** Physical map tremors every `5.5s` hop nearby loose valuables, slam doors, jostle monsters, and lightly stumble standing players (100% synced to vanilla friends).
  - **Express Escape (`限时撤离奖`):** Reach the truck with all living teammates within `45s` for a `+$3K` bonus!
  - **Shockwave Break (`震撼突围`):** Final extraction blast stuns (`6s`) and launches active monsters across the map for a clean head start.
  - **Zero-G Escape (`失重撤离`):** Drops gravity to `35%` for the float-sprint back to the truck *(automatically avoids pairing when Moon Gravity is already active)*.
- **Hot Potato (`烫手山芋`) *(Slot 2 World Modifier, Co-op 2+ Players Only)*:** Every `30s` a player's **own robot speaks a `15s` bomb countdown out loud in live TTS** (`5s` and `3-2-1` warnings) — touch a teammate to pass it, touch a monster to blast & stun the monster, or get launched by a hilarious **`0 HP` pure ragdoll yeet**!
- **Taxman Truck Screen Announcer:** Automatically posts active Slot 1 + Slot 2 (and Escape Panic) announcements right onto the Truck TV screen as the Taxman (`Announce On Truck Screen`, default `true`).
- **Enhanced `F8` HUD:** Displays Slot 3 Escape Panic banners with live *Express Escape* countdowns & *Adrenaline* earnings, plus live *Hot Potato* holder & timer display.

### Changed
- **Loudmouth (`大嗓门`) TTS Upgrade:** Now triggers the **targeted player's own robot TTS voice** via `ChatMessageSendRPC` instead of broadcasting from the host's robot.

## [1.1.0] - 2026-12-22

### Added
- **Heavy Gravity (`超重星球`)** *(Slot 2 World Modifier)*: Cranks world physics gravity up to `180%` (configurable) and resets cleanly on level exit.
- **Poltergeist (`闹鬼大楼`)** *(Slot 2 World Modifier)*: Randomly swings and slams unbroken doors within `22m` of living players every ~8 seconds (configurable) using networked door impulses so vanilla friends see and hear them too.
- **Loudmouth (`大嗓门`)** *(Slot 2 World Modifier)*: Every `20s` (configurable), a random living player outside the truck shouts a funny line in chat and triggers `EnemyDirector.SetInvestigate` (`22m`) so nearby monsters investigate their position.
- **Camp Eject / Ragdoll Yeet (`弹射起步`)** *(Slot 2 World Modifier)*: Staying in the same room (including inside the truck!) for over `30s` (configurable) launches the camper into a ragdoll yeet with a chat callout!
- **Engineering & CI:** Added `build.ps1`, `.gitattributes`, `.editorconfig`, `DEVELOPER_MANUAL.md`, `xUnit` tests (`tests/RoundChaos.Tests.csproj`), and GitHub Actions CI.

## [1.0.0] - 2026-12-22

### Added
- Initial release of **RoundChaos** (100% host-only, vanilla-friend compatible).
- **2 Simultaneous Modifier Slots** rolled every level (no back-to-back repeats):
  - **Slot 1 (12 Chaos Events):** *Payday Frenzy*, *Unbreakable Cargo*, *Headhunter*, *Turbo Battery*, *Vampire Mode*, *Double or Nothing*, *Boss Bounties*, *Feather Cargo*, *Mega Jackpot*, *Flawless Bonus*, *Stun Lock*, and *Yeet Force*.
  - **Slot 2 (3 World Modifiers):** *Moon Gravity*, *Healing Pulse*, and *Paper Monsters* (auto-avoids pairing *Paper Monsters* with *Boss Bounties*).
- Vanilla chat announcements at level start and on *Flawless Bonus* payout.
- Local top-center host HUD banner (`F8` to toggle) with Chinese OS font (`Microsoft YaHei`), pause/menu auto-hide, and configurable offset & scale.
- Full `REPOConfig` support for individual toggles, tuning values, and English/Chinese language selection.
