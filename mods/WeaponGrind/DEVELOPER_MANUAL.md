# WeaponGrind — Developer Manual

Technical reference for building, debugging, and extending **WeaponGrind** (`local.weapongrind`, tested on R.E.P.O. **v0.5.4**).

---

## 1. Architecture & File Layout

| File | Responsibility |
| --- | --- |
| `Plugin.cs` | BepInEx entry point, `ConfigEntry` bindings (`REPOConfig`), `Update()` death-poll tick & hotkey handling (`K` chat report, `F7` HUD toggle), and `OnGUI()` HUD hook. |
| `WeaponXPManager.cs` | Team-wide per-weapon-type XP & level state, `2×` XP curve, map-level XP scaling, kill + `20%` assist + `120%` same-weapon teammate assist logic, Lv.5 personal & Lv.10 Ascended Dual Evolution rolling (`PlayerEvolutions` + `PlayerSecondEvolutions`), Co-op Weapon Synergy detection, Killstreak Momentum tracking, melee heal-on-kill, Option 4A save/load JSON persistence, and vanilla chat broadcast. |
| `Patches.cs` | Harmony patches for gun bullet tagging, gun & melee dual-evolution battery adjustments, `HurtCollider.EnemyHurt` damage/knockback scaling (stacking Synergy + Dual Evolutions), `EnemyHealth.Death` XP/streak/synergy awards, and `StatsManager` save/load lifecycle. |
| `WeaponHud.cs` | Local-only Unity IMGUI (`OnGUI`) top-left card with held-weapon detection (`PhysGrabber.instance`), XP bars, Ascended Dual Evolution display, active Killstreak badge, 3s `LEVEL UP!` / `SYNERGY!` flash banners, and `MenuManager` pause auto-hide. |

---

## 2. Host-Only Networking Rules
- **Zero `.repobundle` / custom prefabs:** All effects mutate host-authoritative values (`HurtCollider.enemyDamage`, `ItemBattery.batteryLife`, `PlayerHealth.HealOther`) so vanilla clients never hang on loading.
- Every patch guards with `SemiFunc.IsMasterClientOrSingleplayer()`.
- Private/internal R.E.P.O. fields are accessed via cached `AccessTools.FieldRefAccess<T, F>` delegates (avoiding `FieldAccessException` across game updates).

---

## 3. Harmony Patch Targets (R.E.P.O. v0.5.4)

| Target | Hook | Purpose |
| --- | --- | --- |
| `ItemGun.ShootBulletRPC` | Postfix | Attaches `WeaponHurtTag` (weapon key, display name, attacker) to the bullet's `HurtCollider`. |
| `ItemGun.ShootRPC` | Prefix / Postfix | Captures `itemBattery.batteryLife` before shot and refunds `drained * reduction`. |
| `ItemMelee.SwingHitRPC` & `EnemyOrPVPSwingHitRPC` | Prefix / Postfix | Captures `itemBattery.batteryLife` before swing/hit and refunds `drained * reduction`. |
| `HurtCollider.EnemyHurt` | Prefix / Postfix | Records `(weaponKey, attackerId)` hit contributor; temporarily scales `enemyDamage` and restores in Postfix. |
| `EnemyHealth.Death` | Prefix | Awards 100% kill XP, 20% assist XP (including 120% same-weapon teammate assist), and melee heal-on-kill. |
| `StatsManager.SaveGame` / `LoadGame` / `SaveFileCreate` / `ResetAllStats` | Postfix | Syncs `BepInEx/config/HostWeaponXP_Saves/<SaveName>.json` with R.E.P.O.'s save/rollback lifecycle. |

---

## 4. Building, Testing & Packaging

One-command build & Thunderstore `.zip` package (reads `<Version>` directly from `.csproj`):
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -SyncToModZips
```

Run automated unit tests (`xUnit`):
```powershell
dotnet test tests/WeaponGrind.Tests.csproj -c Release
```

## 5. CI & Engineering Standards
- **`.gitattributes` & `.editorconfig`:** Normalize line endings (LF) and C# formatting across editors.
- **GitHub Actions (`.github/workflows/ci.yml`):** Automatically verifies required docs, checks version consistency across `.csproj` / `Plugin.cs` / `CHANGELOG.md`, and runs `dotnet test` on every push & PR.
- **Git Hook (`.githooks/pre-push`):** Blocks `git push` if `.cs` or `.csproj` files changed without updating `README.md`, `USER_MANUAL.md`, and `CHANGELOG.md`.
