# SoloSecondWind — User Manual

## 1. Standalone & Vanilla-Friend Safe
- **100% standalone** — no longer requires `ReviveCountdown` (you can uninstall it cleanly!).
- **Only the host needs `SoloSecondWind` installed.**
- Automatically activates **only when you are playing alone** (`PlayerCount <= 1`, including solo inside a multiplayer lobby) and turns completely off the instant a 2nd player joins (`PlayerCount >= 2`).

## 2. How Solo Auto-Revive Works
1. When you die while solo in a level (after level generation finishes), `SoloSecondWind` pauses R.E.P.O.'s solo Game Over transition and starts a **10-second** countdown overlay (`SOLO SECOND WIND — Reviving in 10s...`).
2. **Floor-Only Check:** When the countdown reaches `0s`, if your death head is still airborne (for example, flying out of a pit or bouncing), the overlay displays `Waiting to land on floor...` and waits until your head lands safely on solid ground.
3. Once grounded on the floor, you revive in place with:
   - **Unlimited revives** per level while solo,
   - **Full 100% Max HP** restored, and
   - **`5s` post-revive invincibility & monster stealth** so nearby monsters don't immediately spawn-kill you.

## 3. Configuration (`REPOConfig` or `local.solosecondwind.cfg`)

### `[1. General]`
- **`Enabled`** (`true`) — Master on/off switch (still only activates when `PlayerCount <= 1`).
- **`Revive Delay (Seconds)`** (`10`, range `1–300`) — Countdown seconds before reviving once your head lands on the floor.
- **`Post-Revive Invincibility (Seconds)`** (`5.0`, range `1.0–15.0`) — Seconds of invincibility & enemy stealth after reviving.

### `[2. Last Man Standing (Co-op)]`
- **`Enable Last Man Standing`** (`true`) — Activates in multiplayer (`2+` players) when only 1 survivor remains alive.
- **`Show Last Man Standing HUD`** (`true`) — Displays a golden `LAST MAN STANDING` banner on the host screen while active.
- **`Instant Clutch Heal (HP)`** (`35`, range `0–100`) & **`Activation Shield (Seconds)`** (`2.0`)
- **`Damage Reduction`** (`0.35`, range `0–0.75`) — Reduces incoming damage by 35% (synced to vanilla teammates).
- **`Ongoing Regen (HP / Interval)`** (`2 HP` every `3.0s`)
- **`Host Speed Multiplier / Bonus Stamina Regen`** (`1.25×` / `12/s`)

*(For developers: see [DEVELOPER_MANUAL.md](DEVELOPER_MANUAL.md) for architecture, Harmony hooks, `build.ps1`, and `xUnit` tests.)*
