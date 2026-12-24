# SoloSecondWind — Developer Manual

Technical reference for building, debugging, and maintaining **SoloSecondWind** (`local.solosecondwind`, tested on R.E.P.O. **v0.5.4**).

---

## 1. Architecture & File Layout

| File | Responsibility |
| --- | --- |
| `Plugin.cs` | BepInEx entry point, standalone `REPOConfig` bindings (`1. General`), Harmony initialization, `Update()` tick, and `OnGUI()` HUD hook. |
| `Patches.cs` | Scoped Harmony Prefix/Postfix on `RunManager.Update` that temporarily sets `allPlayersDeadCheckDisabled = true` while `SoloReviveManager.ShouldBlockGameOver()` is true and always restores the original value in Postfix. |
| `SoloReviveManager.cs` | Solo room-size detection (`PhotonNetwork.CurrentRoom.PlayerCount` / `GameDirector.PlayerList`), death detection, countdown state machine, floor-grounded head verification (`spectatedJumpGrounded`, downward `Physics.RaycastAll` floor-normal check, vertical velocity gate, and settled anti-softlock fallback), native `PlayerAvatar.Revive(false)` execution, full Max HP restore, and `5s` invincibility/enemy stealth. |
| `ReviveHud.cs` | Local-only Unity IMGUI (`OnGUI`) center-screen countdown bar (`Waiting to land on floor...` when airborne) and `2.5s` post-revive toast with `MenuManager` pause auto-hide. |

---

## 2. How Standalone Solo Revive Works (R.E.P.O. v0.5.4)
1. **Clean Game-Over Pause:** `RunManager.Update()` checks `allPlayersDeadCheckDisabled` before evaluating whether all players are dead and calling `AllPlayersDeadSet(true)` + `ChangeLevel(...)`. Toggling `allPlayersDeadCheckDisabled` only for the duration of `RunManager.Update()` (via Prefix + Postfix state restoration) guarantees the flag is never left dirty if a friend joins, the level ends, or the mod is disabled.
2. **Floor-Only Grounded Gate:** After the countdown hits `0s` and `GameDirector.currentState == Main`, `IsDeathHeadOnFloor()` checks that `Mathf.Abs(rb.velocity.y) <= 0.65f` and either `PlayerDeathHead.spectatedJumpGrounded` is true or a downward `Physics.RaycastAll` (ignoring the head's own colliders) hits a floor normal (`normal.y >= 0.55f`), with a `3s` completely-motionless fallback so uneven props never soft-lock.
3. **Full Max HP & 5s Protection:** Restores `maxHealth - health` via `PlayerHealth.HealOther`, then applies `PlayerHealth.InvincibleSet(5f)` and `PlayerAvatar.OverrideDisableEnemyInvestigate(5f)`.
4. **Private/Internal Fields:** Accessed via cached `AccessTools.FieldRefAccess<T, F>` delegates (`RunManager.allPlayersDeadCheckDisabled`, `RunManager.allPlayersDead`, `PlayerAvatar.isDisabled`, `PlayerAvatar.deadSet`, `PlayerAvatar.playerDeathHead`, `PlayerDeathHead.physGrabObject`, `PlayerDeathHead.spectatedJumpGrounded`, `PlayerHealth.health`, `PlayerHealth.maxHealth`, `MenuManager.currentMenuPage`).

---

## 3. Building, Testing & CI

One-command build & Thunderstore `.zip` package:
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -SyncToModZips
```

Run automated unit tests (`xUnit`):
```powershell
dotnet test tests/SoloSecondWind.Tests.csproj -c Release
```

- **`.gitattributes` & `.editorconfig`:** Normalize line endings and C# formatting.
- **GitHub Actions (`.github/workflows/ci.yml`):** Verifies required docs, version consistency (`.csproj` / `Plugin.cs` / `CHANGELOG.md`), and runs `dotnet test` on every push.
- **`.githooks/pre-push`:** Enforces doc updates whenever `.cs`/`.csproj` changes.
