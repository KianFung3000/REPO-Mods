# SoloSecondWind

A **100% standalone, host-only** solo auto-revive countdown mod for **R.E.P.O.** (tested on v0.5.4) — **zero dependency on `ReviveCountdown`** and zero custom `.repobundle` assets!

When you play **alone** (`PlayerCount <= 1` — works in singleplayer AND when hosting a multiplayer lobby solo), dying triggers a clean `10s` countdown and revives you **once your head lands on the floor** with **full Max HP** and **`5s` invincibility**. The instant a friend joins (`PlayerCount >= 2`), it automatically turns completely off so co-op remains 100% vanilla.

---

## Features

- **100% Standalone (No `ReviveCountdown` Needed):** Uninstall `ReviveCountdown` completely — `SoloSecondWind` handles everything natively.
- **Automatic Solo-Only Detection:** Checks live room player count (`PhotonNetwork.CurrentRoom.PlayerCount` / `GameDirector.PlayerList`), so it works even when you host a multiplayer lobby alone and shuts off automatically when a teammate joins.
- **Unlimited Solo Revives & Safe Game-Over Pause:** Cleanly pauses R.E.P.O.'s solo Game Over while counting down (`10s` default) and never leaves game flags dirty if a friend joins or you exit.
- **Floor-Only Grounded Revive:** Waits until your death head has landed on solid floor (never revives mid-air while falling into or bouncing out of a pit — shows `Waiting to land on floor...` on the HUD until grounded!).
- **Full Max HP + 5s Spawn Protection:** Restores **100% Max HP** on revive and grants **`5s` invincibility & monster stealth** so enemies don't immediately insta-kill you.
- **Co-op Last Man Standing (`2+` Players, 1 Survivor Left):** When all teammates fall in multiplayer, the sole survivor automatically gets **`+35 HP` instant heal**, **`2s` activation shield**, **`-35%` incoming damage reduction**, quiet **`+2 HP / 3s` regen** (100% synced to vanilla friends!), plus **`+25%` speed & stamina regen** for the host and a golden `LAST MAN STANDING` banner until a teammate is revived!
- **Center-Screen Countdown Overlay:** Clean emerald progress bar showing remaining seconds and a brief `SECOND WIND ACTIVATED!` toast (auto-hides in pause/settings menus).

---

## Installation

1. Uninstall `Mao_Die_HQ-ReviveCountdown` — it is no longer needed!
2. In **Thunderstore Mod Manager** → **Settings** → **Profile** → **Import local mod** → select `SoloSecondWind-2.1.0.zip`.
3. Launch R.E.P.O. via **Start modded**.

## Documentation

- [User Manual](USER_MANUAL.md)
- [Developer Manual](DEVELOPER_MANUAL.md) — Architecture, Harmony patches, `build.ps1`, and unit tests.
- [Changelog](CHANGELOG.md)

## License

PolyForm Noncommercial License 1.0.0 — Copyright (c) 2026 **KianFung3000**. Noncommercial use and sharing permitted with attribution; commercial use prohibited. See [LICENSE](LICENSE).
