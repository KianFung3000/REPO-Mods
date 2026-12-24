# ShrinkCart — Developer Manual

Technical reference for building, debugging, and extending **ShrinkCart** (`local.shrinkcart`, tested on R.E.P.O. **v0.5.4**).

---

## 1. Architecture & File Layout

| File | Responsibility |
| --- | --- |
| `Plugin.cs` | BepInEx entry point, `REPOConfig` bindings (`1. General`, `2. Filters`), Harmony setup, `Update()` tick, and `OnDestroy()` scale cleanup. |
| `Patches.cs` | Harmony Postfixes on `PhysGrabCart.ObjectsInCart` (host-only cart scan) and `StatsManager.StuffNeedingResetAtTheEndOfAScene` (scene cleanup). |
| `ShrinkManager.cs` | Instance-ID keyed `TrackedById` map (`Dictionary<int, TrackedItem>`), Unity null-safe dead-object pruning, multi-cart `0.45s` grace window, exclusion filters, and smooth exponential scale lerping. |

---

## 2. Why ShrinkCart Never Spams `NullReferenceException`
1. **Integer Keys (`GetInstanceID()`):** Never uses a `UnityEngine.Object` as a `Dictionary` key, avoiding Unity fake-null equality issues after an object is destroyed or extracted.
2. **Unity `== null` Guard Before Every Member Access:** Both `MarkCartItems()` and `Tick()` check `item == null || item.gameObject == null` before touching `.name`, `.transform`, or components, immediately queuing dead entries for removal.
3. **Multi-Cart Timestamp Window:** Instead of un-shrinking whenever one cart refreshes, any cart seeing an item refreshes `LastInCartTime = Time.unscaledTime`; an item only restores after `0.45s` of not being in *any* cart.
4. **Private/Internal Fields:** Accessed via cached `AccessTools.FieldRefAccess<T, F>` (`PhysGrabCart.itemsInCart`, `PhysGrabObject.isValuable`, `PhysGrabObject.isEnemy`, `PhysGrabObject.isCart`, `PhysGrabObject.grabbed`).

---

## 3. Building, Testing & CI

One-command build & Thunderstore `.zip` package:
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -SyncToModZips
```

Run automated unit tests (`xUnit`):
```powershell
dotnet test tests/ShrinkCart.Tests.csproj -c Release
```
