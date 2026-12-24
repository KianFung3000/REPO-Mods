# PrankLoot — User Manual

## 1. Host-Only & Vanilla Compatibility
- **Only the host needs `PrankLoot` installed.**
- All 6 prank types use vanilla host-side physics, `TumbleRequest/TumbleForce`, and `PlayerHealth.HurtOther` RPCs so vanilla friends experience every bonk, spin, heavy brick, runaway hop, delayed ambush, and surprise gunshot cleanly with zero disconnects.

## 2. How It Works
- ~2.5 seconds after a playable level enters `Main` state, `PrankLoot` secretly arms **1–2 random valuables** (never more than half the valuables on the map).
- Every prank valuable is **protected from breaking** (`PhysGrabObjectImpactDetector.Break` blocked) during its prank so it never shatters or loses value.
- Each prank triggers **once** — once finished, the valuable behaves 100% normally and can be safely extracted.

## 3. Configuration (`REPOConfig` or `local.prankloot.cfg`)

### `[1. General]`
- **`Enabled`** (`true`) — Master on/off switch.
- **`Min / Max Prank Valuables Per Level`** (`1` / `2`) — Hidden prank count per level (capped at `valuableCount / 2`).

### `[2. Prank Types]`
- **`Ambush Bonk (0 HP)`** (`true`) — First-lift lunge, random launch, innocent glide back to origin.
- **`Lead Brick (0 HP)`** (`true`) — Sudden 10× mass spike for `3s` on first lift.
- **`Runaway Hopper (0 HP)`** (`true`) — Breaks free on first lift and hops frantically away around the room for `4s` (break-protected).
- **`Beyblade Spin (0 HP)`** (`true`) — Wild power-drill spin in your grip for `3s`.
- **`Delayed Ambush (0 HP)`** (`true`) — Normal on first lift, then ambushes you `5–8s` later!
- **`Armed Valuable Gunshot (10 HP)`** (`true`) — Brief Huntsman-style aim lock, `10 HP` gunshot + knockback + recoil + monster noise alert, then glides back to origin.

### `[3. Physics & Tuning]`
- **`Min / Max Random Launch Force`** (`10.0` / `24.0`)
- **`Min / Max Ragdoll Duration (Seconds)`** (`1.5` / `2.8`)
- **`Item Return Duration (Seconds)`** (`0.55`)
- **`Armed Valuable Gunshot Damage (HP)`** (`10`, range `0–50`)
- **`Lead Brick Mass Multiplier / Duration`** (`10.0` / `3.0s`)
- **`Runaway Hopper Duration`** (`4.0s`)
- **`Beyblade Spin Duration`** (`3.0s`)
- **`Delayed Ambush Min / Max Fuse`** (`5.0s` / `8.0s`)
