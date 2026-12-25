using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace PrankLoot;

internal static class RunawayCartManager
{
    private const float PostRunawayGraceSeconds = 3.0f;
    private const float PitDropThresholdMeters = 2.2f;
    private const float CartScanInterval = 0.5f;

    private static readonly AccessTools.FieldRef<PhysGrabCart, bool> CartBeingPulledField =
        AccessTools.FieldRefAccess<PhysGrabCart, bool>("cartBeingPulled");
    private static readonly AccessTools.FieldRef<PhysGrabCart, bool> CartIsSmallField =
        AccessTools.FieldRefAccess<PhysGrabCart, bool>("isSmallCart");
    private static readonly AccessTools.FieldRef<PhysGrabCart, List<PhysGrabObject>> CartItemsField =
        AccessTools.FieldRefAccess<PhysGrabCart, List<PhysGrabObject>>("itemsInCart");
    private static readonly AccessTools.FieldRef<PhysGrabCart, Rigidbody> CartRbField =
        AccessTools.FieldRefAccess<PhysGrabCart, Rigidbody>("rb");
    private static readonly AccessTools.FieldRef<PhysGrabObjectImpactDetector, PhysGrabObject> DetectorPhysGrabField =
        AccessTools.FieldRefAccess<PhysGrabObjectImpactDetector, PhysGrabObject>("physGrabObject");
    private static readonly AccessTools.FieldRef<PhysGrabObject, RoomVolumeCheck> PgoRoomCheckField =
        AccessTools.FieldRefAccess<PhysGrabObject, RoomVolumeCheck>("roomVolumeCheck");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> PlayerDeadSetField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("deadSet");
    private static readonly AccessTools.FieldRef<PlayerAvatar, string> PlayerNameField =
        AccessTools.FieldRefAccess<PlayerAvatar, string>("playerName");

    private static bool _wasInLevel;
    private static bool _armedForLevel;
    private static bool _triggeredThisLevel;
    public static bool IsArmedForLevel => _armedForLevel && !_triggeredThisLevel;
    public static bool IsBolting => _activeCart != null && _runawayRemaining > 0f;
    public static float BoltTimeRemaining => _runawayRemaining;
    public static bool HasTriggeredThisLevel => _triggeredThisLevel;
    private static float _pullTriggerDelay;
    private static float _pullAccumulated;
    private static float _scanTimer;

    private static PhysGrabCart? _activeCart;
    private static PhysGrabObject? _activeCartPgo;
    private static Rigidbody? _activeCartRb;
    private static float _runawayRemaining;
    private static float _graceRemaining;
    private static Vector3 _runDirection = Vector3.forward;
    private static Vector3 _lastSafePos;
    private static Quaternion _lastSafeRot = Quaternion.identity;
    private static bool _hasSafePos;
    private static readonly HashSet<int> OriginRoomIds = new();
    private static readonly HashSet<int> ProtectedIds = new();
    private static readonly List<PhysGrabObject> TrackedCargo = new(16);
    private static readonly Dictionary<int, Vector3> CargoLocalOffsets = new(16);

    public static void Reset()
    {
        _wasInLevel = false;
        _armedForLevel = false;
        _triggeredThisLevel = false;
        _pullTriggerDelay = 0f;
        _pullAccumulated = 0f;
        _scanTimer = 0f;
        ClearActiveState();
    }

    private static void ClearActiveState()
    {
        _activeCart = null;
        _activeCartPgo = null;
        _activeCartRb = null;
        _runawayRemaining = 0f;
        _graceRemaining = 0f;
        _hasSafePos = false;
        OriginRoomIds.Clear();
        ProtectedIds.Clear();
        TrackedCargo.Clear();
        CargoLocalOffsets.Clear();
    }

    public static bool IsProtected(PhysGrabObjectImpactDetector detector)
    {
        if (ProtectedIds.Count == 0 || detector == null) return false;
        try
        {
            var pgo = DetectorPhysGrabField(detector) ?? detector.GetComponent<PhysGrabObject>();
            if (pgo == null) return false;
            return ProtectedIds.Contains(pgo.GetInstanceID());
        }
        catch { return false; }
    }

    public static bool TryInterceptPitFall(PhysGrabObject pgo)
    {
        if (pgo == null || _activeCartPgo == null) return false;
        if (_runawayRemaining <= 0f && _graceRemaining <= 0f) return false;

        int id = pgo.GetInstanceID();
        if (id != _activeCartPgo.GetInstanceID() && !ProtectedIds.Contains(id))
        {
            return false;
        }

        RescueTeleportCartAndCargo("death pit trigger");
        return true;
    }

    public static void Tick(float dt)
    {
        if (dt <= 0f || dt > 0.5f) return;

        bool isHost = false;
        try { isHost = SemiFunc.IsMasterClientOrSingleplayer(); }
        catch { }

        if (!isHost || !Plugin.Enabled.Value || !Plugin.EnableRunawayCart.Value)
        {
            if (_wasInLevel || _activeCart != null) Reset();
            return;
        }

        bool inPlayableLevel = false;
        try
        {
            inPlayableLevel = SemiFunc.RunIsLevel()
                && !SemiFunc.RunIsShop()
                && !SemiFunc.RunIsLobby()
                && GameDirector.instance != null
                && GameDirector.instance.currentState == GameDirector.gameState.Main;
        }
        catch { }

        if (!inPlayableLevel)
        {
            if (_wasInLevel) Reset();
            return;
        }

        if (!_wasInLevel)
        {
            _wasInLevel = true;
            _triggeredThisLevel = false;
            _pullAccumulated = 0f;
            _pullTriggerDelay = UnityEngine.Random.Range(1.5f, 4.5f);
            float chance = Mathf.Clamp(Plugin.RunawayCartChancePercent.Value, 0f, 100f);
            _armedForLevel = UnityEngine.Random.Range(0f, 100f) < chance;
            Plugin.Log.LogInfo($"RunawayCart armed={_armedForLevel} (chance={chance:0}%, pullDelay={_pullTriggerDelay:0.0}s).");
        }

        if (_activeCart != null)
        {
            TickActiveCart(dt);
            return;
        }

        if (!_armedForLevel || _triggeredThisLevel) return;

        _scanTimer -= dt;
        if (_scanTimer > 0f) return;
        _scanTimer = CartScanInterval;

        try
        {
            var carts = UnityEngine.Object.FindObjectsByType<PhysGrabCart>(FindObjectsSortMode.None);
            for (int i = 0; i < carts.Length; i++)
            {
                var cart = carts[i];
                if (cart == null || !cart.gameObject.activeInHierarchy) continue;
                if (CartIsSmallField(cart)) continue;
                if (!CartBeingPulledField(cart)) continue;

                var items = CartItemsField(cart);
                if (items == null || items.Count == 0) continue;

                _pullAccumulated += CartScanInterval;
                if (_pullAccumulated >= _pullTriggerDelay)
                {
                    StartRunaway(cart);
                }
                break;
            }
        }
        catch { }
    }

    private static void StartRunaway(PhysGrabCart cart)
    {
        var pgo = cart.GetComponent<PhysGrabObject>();
        var rb = CartRbField(cart) ?? cart.GetComponent<Rigidbody>();
        if (pgo == null || rb == null) return;

        _triggeredThisLevel = true;
        _activeCart = cart;
        _activeCartPgo = pgo;
        _activeCartRb = rb;
        _runawayRemaining = Mathf.Clamp(Plugin.RunawayCartDurationSeconds.Value, 2f, 12f);
        _graceRemaining = PostRunawayGraceSeconds;

        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (flatVel.sqrMagnitude > 0.25f)
        {
            _runDirection = flatVel.normalized;
        }
        else
        {
            Vector3 fwd = new Vector3(cart.transform.forward.x, 0f, cart.transform.forward.z);
            _runDirection = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
        }

        _lastSafePos = cart.transform.position;
        _lastSafeRot = cart.transform.rotation;
        _hasSafePos = true;

        CaptureRooms(pgo, OriginRoomIds);
        RefreshProtectedCargo();

        Plugin.Log.LogInfo($"RunawayCart triggered! Bolting for {_runawayRemaining:0.0}s with {TrackedCargo.Count} cargo items.");
    }

    private static void TickActiveCart(float dt)
    {
        if (_activeCart == null || _activeCartPgo == null || _activeCartRb == null)
        {
            ClearActiveState();
            return;
        }

        RefreshProtectedCargo();
        ApplyCargoBreakProtection(1.2f);

        Vector3 cartPos = _activeCart.transform.position;

        // Track safe ground & rooms when cart is on solid non-pit floor
        if (HasSafeFloorAt(cartPos, 1.8f))
        {
            _lastSafePos = cartPos;
            _lastSafeRot = _activeCart.transform.rotation;
            _hasSafePos = true;
            CaptureRooms(_activeCartPgo, OriginRoomIds);
        }

        // Emergency Y-drop check (in case cart falls into a hole before touching a HurtCollider)
        if (_hasSafePos && cartPos.y < _lastSafePos.y - PitDropThresholdMeters)
        {
            RescueTeleportCartAndCargo("pit drop detected");
            return;
        }

        if (_runawayRemaining > 0f)
        {
            _runawayRemaining -= dt;
            SteerAroundPitsAndWalls(cartPos);

            float speed = Mathf.Clamp(Plugin.RunawayCartSpeed.Value, 4f, 12f);
            Vector3 vel = _activeCartRb.linearVelocity;
            Vector3 targetHoriz = _runDirection * speed;
            // Preserve vertical velocity so gravity keeps wheels on the floor
            _activeCartRb.linearVelocity = new Vector3(
                Mathf.Lerp(vel.x, targetHoriz.x, Mathf.Clamp01(dt * 9f)),
                Mathf.Min(vel.y, 0.5f),
                Mathf.Lerp(vel.z, targetHoriz.z, Mathf.Clamp01(dt * 9f)));

            // Keep cargo moving smoothly with the cart so items don't fly out
            for (int i = 0; i < TrackedCargo.Count; i++)
            {
                var item = TrackedCargo[i];
                if (item != null && item.rb != null)
                {
                    item.rb.linearVelocity = new Vector3(
                        Mathf.Lerp(item.rb.linearVelocity.x, targetHoriz.x, Mathf.Clamp01(dt * 6f)),
                        item.rb.linearVelocity.y,
                        Mathf.Lerp(item.rb.linearVelocity.z, targetHoriz.z, Mathf.Clamp01(dt * 6f)));
                }
            }
        }
        else if (_graceRemaining > 0f)
        {
            _graceRemaining -= dt;
            if (_graceRemaining <= 0f)
            {
                ClearActiveState();
            }
        }
    }

    private static void SteerAroundPitsAndWalls(Vector3 cartPos)
    {
        bool centerBlocked = IsDirectionBlockedOrPit(cartPos, _runDirection);
        if (!centerBlocked) return;

        Vector3 leftDir = Quaternion.Euler(0f, -45f, 0f) * _runDirection;
        Vector3 rightDir = Quaternion.Euler(0f, 45f, 0f) * _runDirection;
        bool leftBlocked = IsDirectionBlockedOrPit(cartPos, leftDir);
        bool rightBlocked = IsDirectionBlockedOrPit(cartPos, rightDir);

        if (!leftBlocked && rightBlocked)
        {
            _runDirection = leftDir.normalized;
        }
        else if (!rightBlocked && leftBlocked)
        {
            _runDirection = rightDir.normalized;
        }
        else if (!leftBlocked && !rightBlocked)
        {
            _runDirection = (UnityEngine.Random.value < 0.5f ? leftDir : rightDir).normalized;
        }
        else
        {
            // Both sides blocked or pit -> U-turn away from the hazard
            float turn = UnityEngine.Random.Range(150f, 210f);
            _runDirection = (Quaternion.Euler(0f, turn, 0f) * _runDirection).normalized;
        }
    }

    private static bool IsDirectionBlockedOrPit(Vector3 cartPos, Vector3 dir)
    {
        Vector3 flatDir = new Vector3(dir.x, 0f, dir.z);
        if (flatDir.sqrMagnitude < 0.001f) return false;
        flatDir.Normalize();

        // 1. Check wall/obstacle ahead (1.4m)
        Vector3 chestOrigin = cartPos + Vector3.up * 0.55f;
        var forwardHits = Physics.RaycastAll(chestOrigin, flatDir, 1.4f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < forwardHits.Length; i++)
        {
            var col = forwardHits[i].collider;
            if (col == null || IsSelfOrCargoCollider(col)) continue;
            if (forwardHits[i].distance < 1.25f) return true;
        }

        // 2. Check floor/pit ahead (1.6m ahead, cast straight down 3.0m)
        Vector3 probeOrigin = cartPos + flatDir * 1.6f + Vector3.up * 0.6f;
        return !HasSafeFloorAt(probeOrigin, 3.0f);
    }

    private static bool HasSafeFloorAt(Vector3 origin, float maxDistance)
    {
        var hits = Physics.RaycastAll(origin, Vector3.down, maxDistance, ~0, QueryTriggerInteraction.Collide);
        bool foundSolidFloor = false;
        float closestFloorDist = float.MaxValue;
        float closestPitDist = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i].collider;
            if (col == null || IsSelfOrCargoCollider(col)) continue;

            var hc = col.GetComponent<HurtCollider>() ?? col.GetComponentInParent<HurtCollider>();
            if (hc != null && hc.deathPit)
            {
                if (hits[i].distance < closestPitDist) closestPitDist = hits[i].distance;
                continue;
            }

            if (!col.isTrigger && hits[i].distance < closestFloorDist)
            {
                foundSolidFloor = true;
                closestFloorDist = hits[i].distance;
            }
        }

        if (!foundSolidFloor) return false;
        return closestFloorDist < closestPitDist;
    }

    private static bool IsSelfOrCargoCollider(Collider col)
    {
        var pgo = col.GetComponentInParent<PhysGrabObject>();
        if (pgo == null) return false;
        return ProtectedIds.Contains(pgo.GetInstanceID());
    }

    private static void RescueTeleportCartAndCargo(string reason)
    {
        if (_activeCart == null || _activeCartPgo == null)
        {
            ClearActiveState();
            return;
        }

        try
        {
            RefreshProtectedCargo();
            Vector3 destPos;
            Quaternion destRot;
            string targetDesc;

            if (TryFindOtherRoomPlayerDestination(out destPos, out destRot, out targetDesc))
            {
                Plugin.Log.LogInfo($"RunawayCart pit rescue ({reason}): teleporting cart + {TrackedCargo.Count} cargo to {targetDesc} in another room!");
            }
            else
            {
                destPos = _lastSafePos + Vector3.up * 0.35f;
                destRot = _lastSafeRot;
                Plugin.Log.LogInfo($"RunawayCart pit rescue ({reason}): no other-room teammate found, teleporting back to last safe floor.");
            }

            // Protect everything for 3 seconds on landing
            ApplyCargoBreakProtection(3.0f);

            if (_activeCartRb != null)
            {
                _activeCartRb.linearVelocity = Vector3.zero;
                _activeCartRb.angularVelocity = Vector3.zero;
            }

            _activeCartPgo.Teleport(destPos, destRot);

            for (int i = 0; i < TrackedCargo.Count; i++)
            {
                var item = TrackedCargo[i];
                if (item == null) continue;

                if (item.rb != null)
                {
                    item.rb.linearVelocity = Vector3.zero;
                    item.rb.angularVelocity = Vector3.zero;
                }

                Vector3 rel = CargoLocalOffsets.TryGetValue(item.GetInstanceID(), out var saved)
                    ? saved
                    : new Vector3(0f, 0.45f, 0f);
                // Keep item safely inside/above cart basket
                rel.x = Mathf.Clamp(rel.x, -0.45f, 0.45f);
                rel.y = Mathf.Clamp(rel.y, 0.25f, 1.0f);
                rel.z = Mathf.Clamp(rel.z, -0.55f, 0.55f);

                item.Teleport(destPos + rel, item.transform.rotation);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"RunawayCart rescue teleport error: {ex.Message}");
        }
        finally
        {
            // Stop runaway right after rescue teleport, keep brief protection
            _runawayRemaining = 0f;
            _graceRemaining = 0f;
            ClearActiveState();
        }
    }

    private static bool TryFindOtherRoomPlayerDestination(out Vector3 destPos, out Quaternion destRot, out string playerName)
    {
        destPos = Vector3.zero;
        destRot = Quaternion.identity;
        playerName = string.Empty;

        var gd = GameDirector.instance;
        if (gd == null || gd.PlayerList == null || gd.PlayerList.Count == 0) return false;

        var candidates = new List<PlayerAvatar>(gd.PlayerList.Count);
        for (int i = 0; i < gd.PlayerList.Count; i++)
        {
            var p = gd.PlayerList[i];
            if (p == null || PlayerDeadSetField(p) || p.playerTransform == null) continue;
            if (!IsPlayerInDifferentRoom(p, OriginRoomIds)) continue;
            candidates.Add(p);
        }

        if (candidates.Count == 0) return false;

        var chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        string pName = PlayerNameField(chosen);
        playerName = string.IsNullOrEmpty(pName) ? "teammate" : pName;

        Vector3 pPos = chosen.playerTransform.position;
        Vector3 pFwd = new Vector3(chosen.playerTransform.forward.x, 0f, chosen.playerTransform.forward.z);
        if (pFwd.sqrMagnitude < 0.01f) pFwd = Vector3.forward;
        pFwd.Normalize();

        // Try 1.5m in front of the player, fallback to right beside/above if blocked by a wall
        Vector3 candidatePos = pPos + pFwd * 1.5f + Vector3.up * 0.35f;
        if (Physics.Raycast(pPos + Vector3.up * 0.6f, pFwd, 1.7f, ~0, QueryTriggerInteraction.Ignore)
            || !HasSafeFloorAt(candidatePos + Vector3.up * 0.4f, 2.5f))
        {
            candidatePos = pPos + Vector3.up * 0.65f;
        }

        destPos = candidatePos;
        destRot = Quaternion.LookRotation(-pFwd, Vector3.up);
        return true;
    }

    private static bool IsPlayerInDifferentRoom(PlayerAvatar player, HashSet<int> cartRooms)
    {
        if (cartRooms.Count == 0) return false;
        var rvc = player.RoomVolumeCheck;
        if (rvc == null || rvc.CurrentRooms == null || rvc.CurrentRooms.Count == 0) return false;

        for (int i = 0; i < rvc.CurrentRooms.Count; i++)
        {
            var r = rvc.CurrentRooms[i];
            if (r != null && cartRooms.Contains(r.GetInstanceID()))
            {
                return false;
            }
        }
        return true;
    }

    private static void CaptureRooms(PhysGrabObject pgo, HashSet<int> dest)
    {
        var rvc = PgoRoomCheckField(pgo);
        if (rvc == null || rvc.CurrentRooms == null || rvc.CurrentRooms.Count == 0) return;

        dest.Clear();
        for (int i = 0; i < rvc.CurrentRooms.Count; i++)
        {
            var r = rvc.CurrentRooms[i];
            if (r != null) dest.Add(r.GetInstanceID());
        }
    }

    private static void RefreshProtectedCargo()
    {
        if (_activeCart == null || _activeCartPgo == null) return;

        ProtectedIds.Add(_activeCartPgo.GetInstanceID());
        var items = CartItemsField(_activeCart);
        if (items == null) return;

        Vector3 cartPos = _activeCart.transform.position;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item == null) continue;
            int id = item.GetInstanceID();
            if (ProtectedIds.Add(id))
            {
                TrackedCargo.Add(item);
            }
            CargoLocalOffsets[id] = item.transform.position - cartPos;
        }
    }

    private static void ApplyCargoBreakProtection(float seconds)
    {
        ProtectPgo(_activeCartPgo, seconds);
        for (int i = 0; i < TrackedCargo.Count; i++)
        {
            ProtectPgo(TrackedCargo[i], seconds);
        }
    }

    private static void ProtectPgo(PhysGrabObject? pgo, float seconds)
    {
        if (pgo == null) return;
        try
        {
            var detector = pgo.GetComponent<PhysGrabObjectImpactDetector>();
            if (detector != null)
            {
                detector.ImpactDisable(seconds);
                detector.OverrideImpactAudioDisable(seconds);
            }
        }
        catch { }
    }
}
