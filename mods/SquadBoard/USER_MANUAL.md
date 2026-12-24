# SquadBoard — User Manual

## 1. Host-Only & Vanilla Compatibility
- **Only the host needs `SquadBoard` installed.**
- Vanilla friends do not need any mods and will still appear on the scoreboard, earn skill & shame badges, trigger rivalry streaks, and appear in your Yearly Wrapped Recap.
- Upgrading from `StepBoard`? `SquadBoard` automatically checks `BepInEx/config/StepBoard_History/` if no `SquadBoard_History` file exists yet, so your previous 2026 stats carry over seamlessly!

## 2. What Gets Tracked
Tracking runs automatically during exploration levels (`RunIsLevel`) for every player:
- **Steps & Best Single-Level:** Horizontal distance moved (X/Z plane, ignoring vertical falls and >4m teleport snaps) × `Steps Per Meter` (default `1.35`).
- **KDA (Kills / Deaths / Assists):**
  - **Kills:** Credited to the last player who damaged a monster before it dies.
  - **Deaths:** Incremented each time a player dies during a level (counts again after revives).
  - **Assists:** Credited to every other player who damaged a monster before a teammate finished it.
- **Run / Hide / Dead Time:** Seconds spent sprinting, crouching/crawling, and lying dead.
- **Times Revived, Teammate Saves & Team Healing (`Field Medic` / `医者仁心`):** Tracks revives, teammates rescued to an extraction point, and HP donated/healed to teammates (neck-grab HP sharing + Health Packs used while teammates are injured).
- **Loot Hauled (`Loot King` / `搬砖劳模`) & Loot Broken (`Butterfingers` / `败家之手`):** Credits extracted valuable `$` proportionally by each player's grab time and tracks exact `$` destroyed whenever a player drops/smashes a valuable.
- **Damage Taken (`Punching Bag` / `人形沙包`):** Tracks total HP damage taken from monsters & hazards for both host and vanilla teammates.
- **All Skill Badges (1–2 stack, 3+ → `[HARD CARRY]` / `[绝世大腿]`):**
  - *Step King* (`步数冠军`), *MVP* (`杀神`), *Sprinter* (`飞毛腿`, `10s+`), *Hide Master* (`伏地魔`, `10s+`), *Field Medic* (`医者仁心`, `1+` revive or `20+ HP` healed), *Loot King* (`搬砖劳模`, `$500+` hauled), *Wingman* (`最佳拍档`, `2+` assists), *Immortal* (`不死之身`, `0` deaths in co-op when a teammate died).
- **Rivalry Streaks:** Tracks consecutive levels winning `MVP` or `HARD CARRY`, announcing `2+` hot streaks and streak-breaking rivalries in chat and in the `F6` HUD header.
- **Optional Funny Shame Badges *(Co-op 2+ Players Only)*:** Separate from skill badges (never count toward `★` totals or `HARD CARRY`):
  - **Cardio Fraud (`躺平冠军`):** Lowest steps walked (`< 50%` of the Step King when Step King walked `100+` steps).
  - **Pro Spectator (`专业观战`):** Most time spent dead (`20s+`).
  - **Pacifist (`和平大使`):** `0` kills & `0` assists when teammates killed monsters.
  - **Butterfingers (`败家之手`):** Awarded to **every** player who breaks/smashes `$4,200+` worth of valuables (no player limit — prints each player's exact `-$X,XXX` lost!).
  - **Punching Bag (`人形沙包`):** Most HP damage taken (`80+ HP` taken).

## 3. Viewing the Scoreboard & Yearly Wrapped Recap
- **Local Host HUD Overlay (`F6` to toggle):** Shows a live `SQUAD BOARD` / `小队战绩榜` card in the top-right corner during levels and in the shop (auto-hides in pause/settings menus; optimized to draw only on `Repaint` events).
- **Automatic Shop Broadcast:** ~3.5 seconds after entering the shop following a level, posts the ranked scoreboard, rivalry callout, and Run Badge Recap to vanilla chat.
- **Manual Live Report (`J` by default):** Press **`J`** anytime (while chat is closed) to post the live scoreboard immediately.
- **Wrapped Yearly Recap HTML:** Automatically regenerated after every completed level and saved to:
  ```text
  Documents\REPO_SquadBoard\Recap_<YYYY>.html
  ```
  *(Plus a backup inside `BepInEx/config/SquadBoard_History/Recap_<YYYY>.html`.)* Just double-click `Recap_<YYYY>.html` to open your dark-mode Yearly Wrapped in Chrome/Edge and screenshot/share with your squad!

## 4. Configuration (`REPOConfig` or `local.squadboard.cfg`)
- **Enabled** (`true`) — Master on/off switch.
- **Language** (`English` / `Chinese`) — Output language for chat, HUD, titles, and HTML Recap.
- **Report Key** (`J`) — Hotkey for live scoreboard broadcast (`None` to disable).
- **Show Local HUD** (`true`) / **Toggle HUD Key** (`F6`).
- **Auto Report In Shop** (`true`) — Automatically post results upon entering the shop.
- **Reset Stats Each Level** (`true`) — Reset counters each level (`false` = accumulate across the run).
- **Show KDA** (`true`), **Show Fun Titles** (`true`), **Show Shame Badges** (`true`), **Show Rivalry Streaks** (`true`), **Show Badge Recap** (`true`).
- **Save Yearly History** (`true`) — Save cumulative stats to `BepInEx/config/SquadBoard_History/yearly_<YYYY>.json`.
- **Generate Yearly Recap HTML** (`true`) — Auto-generate `Recap_<YYYY>.html` after every completed level.
- **Mirror Recap To Documents** (`true`) — Also mirror `Recap_<YYYY>.html` to `Documents\REPO_SquadBoard\` for easy access.
- **Steps Per Meter** (`1.35`) / **Sprint Speed Threshold** (`3.8`).
- **`4. Extraction Overcharge`:** `Enable Extraction Overcharge` (`true`), `Overcharge Quota Threshold (%)` (`150%`), `Extra Surplus Bonus (%)` (`20%`), `Nearby Teammate Heal (HP)` (`15`), `Heal Radius (Meters)` (`15m`), `Announce On Truck Screen` (`true`).
- **HUD Offset X / Y** (`0` / `0`) & **HUD Scale** (`1.0`).

*(For developers: see [DEVELOPER_MANUAL.md](DEVELOPER_MANUAL.md) for architecture, `build.ps1`, and unit tests.)*
