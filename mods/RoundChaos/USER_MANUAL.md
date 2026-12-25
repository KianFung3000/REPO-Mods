# RoundChaos — User Manual

## 1. Host-Only & Vanilla Compatibility
- **Only the host needs `RoundChaos` installed.**
- Vanilla teammates will never get stuck on loading and will experience all event effects plus see the round announcement in normal in-game chat.

## 2. How Triple-Slot Modifiers & Announcers Work
- **Start of every level:** The host rolls **2 simultaneous modifiers**:
  1. **Slot 1 (Chaos Event):** 1 of 12 loot & combat events.
  2. **Slot 2 (World Modifier):** 1 of 8 environment modifiers (*Moon Gravity*, *Heavy Gravity*, *Poltergeist*, *Loudmouth*, *Camp Eject*, *Hot Potato* [co-op 2+ only], *Healing Pulse*, or *Paper Monsters*; *Paper Monsters* never pairs with *Boss Bounties*).
- **Taxman Truck Screen & Live Robot TTS Announcer:**
  - At level start (once the Taxman finishes typing his opening message), active modifiers are printed directly on the Truck TV screen with a notification chime (and optionally in vanilla chat) so vanilla friends can read them before leaving the truck. *(Note: the Taxman TV in vanilla R.E.P.O. displays text + chime sound only — spoken TTS voices come from players' robots.)*
  - During **Hot Potato** and **Loudmouth**, the targeted player's **own robot speaks out loud using R.E.P.O.'s built-in TTS voice** — including live `15s` / `5s` / `3-2-1` countdown alerts and pass callouts!
- **Final Extraction Panic (Slot 3):** The moment the **last extraction finishes**, 1 of 5 newbie-friendly escape twists activates automatically (*Adrenaline Escape*, *Collapse Tremors*, *Express Escape*, *Shockwave Break*, or *Zero-G Escape* — never pairing *Zero-G Escape* on top of *Moon Gravity*).
- **Local Host Banner (`F8`):** Top-center color-coded banner stacking all active slots + live timers (*Hot Potato* holder/seconds, *Express Escape* countdown, *Flawless Bonus* status, and bounty totals), with Chinese OS font (`Microsoft YaHei`), `Repaint`-only low-overhead rendering, and automatic pause/menu hiding.
- **End of level:** All effects (including Moon/Heavy/Zero-G Gravity) reset automatically upon entering the shop or lobby. If *Flawless Bonus* was active with 0 deaths, the bonus cash pays out automatically in the shop!

## 3. Configuration (`REPOConfig` or `local.roundchaos.cfg`)
- **`1. General`:** `Enabled`, `Language` (`English`/`Chinese`), `Announce In Chat`, `Announce On Truck Screen`, `Show Local HUD`, `Toggle HUD Key` (`F8`).
- **`2. Chaos Events`:** Individual on/off switch for all 12 Slot 1 events.
- **`2b. World Modifiers (Slot 2)`:** Master toggle for Slot 2 + individual toggles for *Moon Gravity*, *Heavy Gravity*, *Poltergeist* (every ~20s either slams a nearby intact door OR spookily repairs a broken door back onto its hinges), *Loudmouth*, *Camp Eject (Ragdoll Yeet)*, *Hot Potato (Co-op TTS)*, *Healing Pulse*, and *Paper Monsters*.
- **`2c. Extraction Panic (Slot 3)`:** Master toggle + individual switches for *Adrenaline Escape*, *Collapse Tremors*, *Express Escape*, *Shockwave Break*, and *Zero-G Escape*.
- **`2d. Most Wanted Bounty`:** Enable/disable the per-level **Most Wanted** monster contract, customize `Soul Orb Value Multiplier` (`2.0×` default, `1.25–5.0×`) and `Soul Orb Shatter Shield (Seconds)` (`5s` default, `1–15s`).
- **`3. Tuning`:** Customize every multiplier (including `60%` Moon Gravity and `140%` Heavy Gravity defaults), `Stabilize Carts In Heavy Gravity` (enabled by default so actively pulled carts & cargo stay smooth while sprinting), HP heal, Loudmouth interval (`90s` default, `10–300s` range), Camp Eject time limit (`300s` / 5 min default, `15–600s` range), Hot Potato cooldown (`300s` / 5 min default, `15–600s` range) & fuse, Express Escape timer/bonus, Tremor interval, Shockwave stun duration, and `$K` cash bounty.
- **`4. HUD`:** `HUD Offset X`, `HUD Offset Y`, `HUD Scale`.

*(For developers: see [DEVELOPER_MANUAL.md](DEVELOPER_MANUAL.md) for architecture, `build.ps1`, and unit tests.)*
