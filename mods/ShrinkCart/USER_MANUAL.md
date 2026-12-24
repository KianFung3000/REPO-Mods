# ShrinkCart — User Manual

## 1. Host-Only & Vanilla Compatibility
- **Only the host needs `ShrinkCart` installed.**
- Because R.E.P.O. simulates all valuable and cart collision physics on the host, shrinking an item's scale on the host shrinks its physics collider too — allowing both you and your unmodded teammates to stack way more valuables into any cart without items popping out.
- On the host's screen, items smoothly shrink down and grow back when pulled out; on vanilla clients' screens, meshes remain visually full-sized while still fitting tightly inside the cart with zero crashes or disconnects.

## 2. What Gets Shrunk (and What Stays Full-Size)
- **Shrunk by default:** All valuables (`isValuable`) and small utility items (health packs, upgrades, grenades, energy crystals) placed inside any Normal Cart or Pocket Cart.
- **Always excluded (safety):** Monsters/enemies, players, severed death heads, other carts, lasers, and cannons.
- **Automatic restore:** Taking an item out of the cart (or disabling the mod in `REPOConfig`) smoothly restores its exact original size.

## 3. Configuration (`REPOConfig` or `local.shrinkcart.cfg`)

### `[1. General]`
- **`Enabled`** (`true`) — Master on/off switch (immediately restores all shrunk items when turned off).
- **`Cart Scale Multiplier`** (`0.35`, range `0.15–0.85`) — Size multiplier inside carts (`0.35` = 35% original size for much tighter packing).
- **`Transition Speed`** (`10.0`, range `0–30`) — Smooth scale lerp speed (`0` = instant resize).
- **`Out-Of-Cart Grace (Seconds)`** (`2.5`, range `0.5–10.0`) — Keeps items shrunk briefly after leaving the cart so accidental bumps or rim slips don't immediately make them expand back to full size.
- **`Silence Cart Collision Sounds`** (`true`) — Suppresses phantom banging/clinking sounds on shrunk cart items and prevents resize jitter from chipping value.
- **`Shrink In Pocket Carts`** (`true`) — Also shrink items inside Small/Pocket Carts.

### `[2. Filters]`
- **`Shrink Valuables`** (`true`) — Shrink valuables inside carts.
- **`Shrink Non-Valuable Items`** (`true`) — Also shrink utility/shop items inside carts.
- **`Exclude All Weapons (Guns & Melee)`** (`false`) — Keep all guns and melee weapons full-sized inside carts (lasers & cannons are always excluded).
- **`Restore Size While Held`** (`false`) — Grow an item back to full size immediately while a player is grabbing it inside a cart.

### `[3. Cart Sprint Sync]`
- **`Enable Cart Sprint Sync`** (`true`) — Unlocks the cart's hardcoded vanilla `5.0 m/s` speed cap when a sprinting player (host or vanilla teammate) pulls the cart, preventing the cart from lagging behind and snapping out of your grab. Fully compatible with `Vippy-CartFix`.
- **`Sprint Catch-Up Multiplier`** (`1.08`, range `1.00–1.40`) — Target cart speed multiplier relative to the sprinting player's horizontal speed (`1.08` = 8% headroom to keep the cart glued to the handle).
- **`Max Cart Sprint Speed`** (`14.0`, range `6.0–25.0`) — Safety speed ceiling (`m/s`) so extreme Sprint Speed upgrade stacks stay controllable.

*(For developers: see [DEVELOPER_MANUAL.md](DEVELOPER_MANUAL.md) for architecture, `build.ps1`, and unit tests.)*
