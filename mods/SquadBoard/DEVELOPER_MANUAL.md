# SquadBoard — Developer Manual

Technical reference for building, debugging, and extending **SquadBoard** (`local.squadboard`, formerly `StepBoard`, tested on R.E.P.O. **v0.5.4**).

---

## 1. Architecture & File Layout

| File | Responsibility |
| --- | --- |
| `Plugin.cs` | BepInEx entry point, `ConfigEntry` bindings (`REPOConfig`), `Update()` tick + hotkeys (`J` live report, `F6` HUD toggle), and `OnGUI()` HUD hook. |
| `StepTracker.cs` | Host-side player sampler (XZ steps, sprint/run time, crouch/crawl hide time, deaths, dead time), revive & teammate-save recording, KDA tracking, skill badges + co-op shame badges, Rivalry/MVP streaks, run-wide Recap, shop auto-report queue, yearly JSON persistence (with automatic legacy `StepBoard_History` fallback), and `Documents\REPO_SquadBoard\` HTML mirroring. |
| `YearlyRecapHtml.cs` | Self-contained dark-mode Wrapped HTML generator writing `Recap_<YYYY>.html` with safe `WebUtility.HtmlEncode` escaping and English/Chinese labels. |
| `Patches.cs` | Harmony patches on `HurtCollider.EnemyHurt`, `EnemyHealth.Death`, and `PlayerAvatar.Revive` (resolving savior via `PlayerDeathHead.physGrabObject.lastPlayerGrabbing`). |
| `StepHud.cs` | Local-only Unity IMGUI (`OnGUI`) top-right `SQUAD BOARD` card with dynamic CJK OS font (`Microsoft YaHei`), active Rivalry Streak header, coral Shame Badges row, `GUI.matrix` scaling, and `MenuManager` pause auto-hide. |

---

## 2. Data & Persistence
- **Run-wide state:** `StatsByPlayer`, `RunBadgesByPlayer`, and rivalry streak state (cleared when returning to lobby/menu).
- **Yearly history & Wrapped HTML:** Saved on level completion (entering shop) to:
  ```text
  BepInEx/config/SquadBoard_History/yearly_<YYYY>.json
  BepInEx/config/SquadBoard_History/Recap_<YYYY>.html
  Documents\REPO_SquadBoard\Recap_<YYYY>.html
  ```
  Keyed by Steam ID (`YearlyPlayerRecord`: `LevelsPlayed`, `TotalSteps`, `BestSingleLevelSteps`, `TotalRunSeconds`, `TotalHideSeconds`, `TotalDeadSeconds`, `TotalKills`, `TotalDeaths`, `TotalAssists`, `TotalTimesRevived`, `TotalTeammatesRevived`, `TotalTeammateHpHealed`, `TotalLootDelivered`, `TotalMoneyBroken`, `TotalDamageTaken`, `BestMvpStreak`, `TotalBadges`, `BadgeCounts`, `ShameBadgeCounts`).

---

## 3. Harmony Patch Targets & Reflection (R.E.P.O. v0.5.4)
- `HurtCollider.EnemyHurt` (Prefix): Resolves attacker via `playerCausingHurt` → `ItemMelee.playerAvatar` → `PhysGrabObject.lastPlayerGrabbing`.
- `EnemyHealth.Death` (Prefix): Credits `+1 Kill` to last attacker and `+1 Assist` to all other unique attackers.
- `PlayerAvatar.Revive` (Prefix): Credits `+1 TimesRevived` to the revived player and, when `!_revivedByTruck`, resolves the teammate who delivered their death head via `PlayerDeathHead.physGrabObject.lastPlayerGrabbing` to credit `+1 TeammatesRevived`.
- `PlayerHealth.Hurt` (Prefix/Postfix, local host only) & `PlayerHealth.UpdateHealthRPC` (Prefix, remote clients only): Zero-double-count tracking of HP damage taken (`!hurtByHeal`) and neck-grab HP donated to teammates (`hurtByHeal`).
- `ItemHealthPack.UsedRPC` (Prefix): Credits `healAmount` to `TeammateHpHealed` when used while at least one other living teammate is injured.
- `PhysGrabObjectImpactDetector.Break` (Prefix): Tracks valuable `$` lost (`Butterfingers` / `败家之手`) via `lastPlayerGrabbing`.
- `ExtractionPoint.DestroyTheFirstPhysObjectsInHaulList` & `DestroyAllPhysObjectsInHaulList` (Prefix): Credits extracted `ValuableObject` value proportionally across players using `ValuableObject.playerGrabbedTime` (fallback `lastPlayerGrabbing`, deduped by instance ID).
- `PlayerAvatar` internal fields accessed via `AccessTools.FieldRefAccess`: `playerName`, `steamID`, `isDisabled`, `deadSet`, `isCrouching`, `isCrawling`, `isSprinting`, `playerDeathHead`.

---

## 4. Building, Testing & CI

One-command build & Thunderstore `.zip` package:
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -SyncToModZips
```

Run automated unit tests (`xUnit`):
```powershell
dotnet test tests/StepBoard.Tests.csproj -c Release
```

- **`.gitattributes` & `.editorconfig`:** Normalize line endings and C# formatting.
- **GitHub Actions (`.github/workflows/ci.yml`):** Verifies required docs, version consistency (`.csproj` / `Plugin.cs` / `CHANGELOG.md`), and runs `dotnet test` on every push.
- **`.githooks/pre-push`:** Enforces doc updates whenever `.cs`/`.csproj` changes.
