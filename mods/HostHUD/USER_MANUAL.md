# HostHUD — User Manual

## 1. Host-Only & Modular Design
- **Only the host needs `HostHUD` installed.** Vanilla teammates never see the overlay and need zero mods.
- `HostHUD` dynamically discovers whichever mods from the suite are installed (`RoundChaos`, `WeaponGrind`, `SquadBoard`, `PrankLoot`, `ShrinkCart`, `SoloSecondWind`) via safe reflection — disabling any individual mod will never cause errors.

## 2. Default Controls
- **`F9`** — Show / Hide the unified HUD.
- **`[`** (`LeftBracket`) — Flip to the **Previous** page (wraps from page 1 → 6).
- **`]`** (`RightBracket`) — Flip to the **Next** page (wraps from page 6 → 1).

## 3. Configuration (`REPOConfig` or `local.hosthud.cfg`)
- **`1. General`:** `Enabled` (`true`), `Show On Start` (`true`), `Language` (`English` default, or `Chinese`).
- **`2. Controls`:** `Toggle HUD Key` (`F9`), `Previous Page Key` (`LeftBracket` / `[`), `Next Page Key` (`RightBracket` / `]`).
- **`3. Layout`:** `HUD Anchor` (`TopRight` default, `TopLeft`, or `TopCenter`), `HUD Offset X`, `HUD Offset Y`, `HUD Scale` (`1.0`).
