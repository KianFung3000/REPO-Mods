# RoundChaos — Developer Manual

Technical reference for building, debugging, and extending **RoundChaos** (`local.roundchaos`, tested on R.E.P.O. **v0.5.4**).

---

## 1. Architecture & File Layout

| File | Responsibility |
| --- | --- |
| `Plugin.cs` | BepInEx entry point, `LevelEventType` (Slot 1), `WorldEventType` (Slot 2), and `EscapePanicType` (Slot 3) enums, all `REPOConfig` bindings, `Update()` tick + `F8` HUD toggle, and `OnGUI()` HUD hook. |
| `EventManager.cs` | Triple-slot event roller (no back-to-back repeats, conflict avoidance such as *Paper Monsters* vs. *Boss Bounties*, *Hot Potato* co-op `>= 2` guard, *Zero-G Escape* vs. *Moon Gravity*), `RoundDirector.allExtractionPointsCompleted` detection for Final Extraction Panic, live target-player TTS (`ChatMessageSendRPC`), Taxman Truck Screen (`TruckScreenText.MessageSendCustom`), physics tremors, monster stun/launch, and gravity lifecycle management. |
| `Patches.cs` | Harmony patches for `ValuableDirector.SetupHost`, `ValuableObject.DollarValueSetLogic`, `PhysGrabObjectImpactDetector.Break`, `EnemyHealth.Awake` & `Death`, `ItemGun`/`ItemMelee`/`ItemBattery` drain, and `HurtCollider.EnemyHurt`. |
| `EventHud.cs` | Local-only Unity IMGUI (`OnGUI`) top-center multi-slot banner with dynamic CJK OS font (`Microsoft YaHei`), live *Hot Potato* / *Express Escape* / bounty status suffixes, and `MenuManager` pause auto-hide. |

---

## 2. Host-Only Networking & Safety Guarantees
- **Zero `.repobundle` assets** — all events operate through host-authoritative logic and built-in R.E.P.O. RPCs:
  - *Mega Jackpot*: syncs new value via `PhotonView.RPC("DollarValueSetRPC", RpcTarget.All, newVal)`.
  - *Poltergeist*: invokes `PhysGrabHinge.OpenImpulse()` / `CloseImpulse()` (triggers built-in `OpenImpulseRPC` / `CloseImpulseRPC`) + rigidbody impulse.
  - *Loudmouth* & *Hot Potato*: triggers the target player's own robot TTS voice via host-authorized `PhotonView.RPC("ChatMessageSendRPC", RpcTarget.All, msg, false, locale)` (`MasterAndOwnerOnlyRPC`).
  - *Taxman Truck Screen Announcer*: queues Slot 1/2/3 announcements and flushes them via `TruckScreenText.instance.MessageSendCustom("", msg, 0)` only once `TruckScreenText.started == true`, `isTyping == false`, and the Taxman's opening page has finished typing (preventing vanilla `MessageSendCustomRPC`'s `if (isTyping) return;` guard from dropping them).
  - *Camp Eject* & *Hot Potato* (`0 HP` yeet): calls `PlayerTumble.TumbleRequest(true, false)`, `TumbleOverrideTime(2f)`, and `TumbleForce(impulse)` (treats truck `inTruck` as room ID `-999`).
  - *Shockwave Break* & *Hot Potato Monster Blast*: stuns via `EnemyStateStunned.Set(seconds)` and launches `EnemyRigidbody.rb` via `AddForce(..., ForceMode.Impulse)`.
  - *Collapse Tremors*: hops nearby `ValuableObject` rigidbodies, triggers door impulses, and lightly jostles monsters/outside players on host physics.
- **Gravity cleanup:** `_originalGravity` is captured before modifying `Physics.gravity` and always restored in `RestoreGravity()` on level exit, lobby entry, or non-host state.

---

## 3. Adding a New Event or World Modifier
1. Add the enum value to `LevelEventType` (Slot 1) or `WorldEventType` (Slot 2) in `Plugin.cs`.
2. Add its `ConfigEntry<bool>` toggle (and optional tuning config) in `Plugin.BindConfig()`.
3. Include it in `BuildEnabledPool()` or `BuildEnabledWorldPool()` in `EventManager.cs`.
4. Add its English/Chinese name, description, and accent color in `GetEventMeta()` or `GetWorldEventMeta()`.
5. Implement its runtime behavior in `EventManager.Tick()` or `Patches.cs`.

---

## 4. Building, Testing & CI

One-command build & Thunderstore `.zip` package:
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -SyncToModZips
```

Run automated unit tests (`xUnit`):
```powershell
dotnet test tests/RoundChaos.Tests.csproj -c Release
```

- **`.gitattributes` & `.editorconfig`:** Normalize line endings and C# formatting.
- **GitHub Actions (`.github/workflows/ci.yml`):** Verifies required docs, version consistency (`.csproj` / `Plugin.cs` / `CHANGELOG.md`), and runs `dotnet test` on every push.
- **`.githooks/pre-push`:** Enforces doc updates whenever `.cs`/`.csproj` changes.
