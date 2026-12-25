using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ShrinkCart;

internal static class ShrinkManager
{
    private class TrackedItem
    {
        public PhysGrabObject Obj = null!;
        public PhysGrabObjectImpactDetector? ImpactDetector;
        public ItemEquippable? Equippable;
        public Vector3 OriginalScale;
        public float LastInCartTime;
    }

    private static readonly Dictionary<int, TrackedItem> TrackedById = new();
    public static int ActiveShrunkCount => TrackedById.Count;
    private static readonly List<int> RemoveQueue = new(16);

    private static readonly AccessTools.FieldRef<PhysGrabObject, bool> IsValuableField =
        AccessTools.FieldRefAccess<PhysGrabObject, bool>("isValuable");
    private static readonly AccessTools.FieldRef<PhysGrabObject, bool> IsEnemyField =
        AccessTools.FieldRefAccess<PhysGrabObject, bool>("isEnemy");
    private static readonly AccessTools.FieldRef<PhysGrabObject, bool> IsCartField =
        AccessTools.FieldRefAccess<PhysGrabObject, bool>("isCart");
    private static readonly AccessTools.FieldRef<PhysGrabObject, bool> GrabbedField =
        AccessTools.FieldRefAccess<PhysGrabObject, bool>("grabbed");
    private static readonly AccessTools.FieldRef<ItemEquippable, bool> EqIsEquippedField =
        AccessTools.FieldRefAccess<ItemEquippable, bool>("isEquipped");
    private static readonly AccessTools.FieldRef<ItemEquippable, bool> EqIsEquippingField =
        AccessTools.FieldRefAccess<ItemEquippable, bool>("isEquipping");
    private static readonly AccessTools.FieldRef<ItemEquippable, bool> EqIsUnequippingField =
        AccessTools.FieldRefAccess<ItemEquippable, bool>("isUnequipping");

    public static void MarkCartItems(List<PhysGrabObject> items)
    {
        float now = Time.unscaledTime;

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            // Unity null check safely skips destroyed objects before touching .name or .transform!
            if (item == null || item.gameObject == null) continue;

            if (!IsEligibleForShrink(item)) continue;

            int id = item.GetInstanceID();
            if (!TrackedById.TryGetValue(id, out var entry))
            {
                entry = new TrackedItem
                {
                    Obj = item,
                    ImpactDetector = item.GetComponent<PhysGrabObjectImpactDetector>(),
                    Equippable = item.GetComponent<ItemEquippable>(),
                    OriginalScale = item.transform.localScale,
                    LastInCartTime = now
                };
                TrackedById[id] = entry;
            }
            else
            {
                entry.Obj = item;
                entry.LastInCartTime = now;
            }
        }
    }

    public static void Tick(float dt)
    {
        if (TrackedById.Count == 0) return;
        if (dt <= 0f || dt > 0.5f) return;

        bool isHost = false;
        try { isHost = SemiFunc.IsMasterClientOrSingleplayer(); }
        catch { }

        if (!isHost)
        {
            RestoreAllAndClear();
            return;
        }

        bool enabled = Plugin.Enabled.Value;
        float factor = Mathf.Clamp(Plugin.ShrinkScale.Value, 0.15f, 0.85f);
        float speed = Mathf.Max(0f, Plugin.SmoothSpeed.Value);
        float graceSeconds = Mathf.Clamp(Plugin.OutOfCartGraceSeconds.Value, 0.5f, 10.0f);
        bool silenceAudio = Plugin.SilenceCartCollisionSounds.Value;
        bool restoreWhenGrabbed = Plugin.RestoreWhenGrabbed.Value;
        float now = Time.unscaledTime;

        RemoveQueue.Clear();

        foreach (var kv in TrackedById)
        {
            var entry = kv.Value;
            // Prune destroyed or null Unity objects immediately (zero NullReferenceException risk!)
            if (entry.Obj == null || entry.Obj.gameObject == null)
            {
                RemoveQueue.Add(kv.Key);
                continue;
            }

            // Never fight R.E.P.O.'s hotbar pocket/unpocket scale animation!
            if (entry.Equippable != null)
            {
                try
                {
                    if (EqIsEquippingField(entry.Equippable) || EqIsEquippedField(entry.Equippable) || EqIsUnequippingField(entry.Equippable))
                    {
                        RemoveQueue.Add(kv.Key);
                        continue;
                    }
                }
                catch { }
            }

            bool isGrabbed = false;
            if (restoreWhenGrabbed)
            {
                try { isGrabbed = GrabbedField(entry.Obj); }
                catch { }
            }

            bool shouldBeShrunk = enabled
                && !isGrabbed
                && (now - entry.LastInCartTime <= graceSeconds);

            Vector3 targetScale = shouldBeShrunk
                ? entry.OriginalScale * factor
                : entry.OriginalScale;

            var tr = entry.Obj.transform;
            bool isActivelyResizing = (tr.localScale - targetScale).sqrMagnitude > 0.0004f;

            if (speed <= 0.01f)
            {
                tr.localScale = targetScale;
            }
            else
            {
                float t = 1f - Mathf.Exp(-speed * dt);
                tr.localScale = Vector3.Lerp(tr.localScale, targetScale, t);
            }

            // Suppress phantom cart banging/clinking audio and protect against collider-resize chip damage
            if (silenceAudio && entry.ImpactDetector != null)
            {
                if (shouldBeShrunk)
                {
                    entry.ImpactDetector.OverrideImpactAudioDisable(0.35f);
                }
                if (isActivelyResizing)
                {
                    entry.ImpactDetector.ImpactDisable(0.35f);
                }
            }

            // Once cleanly restored outside the cart, snap exact original scale and stop tracking
            if (!shouldBeShrunk && (tr.localScale - entry.OriginalScale).sqrMagnitude < 0.0001f)
            {
                tr.localScale = entry.OriginalScale;
                RemoveQueue.Add(kv.Key);
            }
        }

        for (int i = 0; i < RemoveQueue.Count; i++)
        {
            TrackedById.Remove(RemoveQueue[i]);
        }
    }

    public static void RestoreAllAndClear()
    {
        foreach (var kv in TrackedById)
        {
            var entry = kv.Value;
            if (entry.Obj != null && entry.Obj.gameObject != null)
            {
                try { entry.Obj.transform.localScale = entry.OriginalScale; }
                catch { }
            }
        }

        TrackedById.Clear();
        RemoveQueue.Clear();
    }

    internal const float VanillaCartSpeedCap = 5.0f;
    internal const float SprintSyncMinCartSpeed = 3.5f;

    internal static float ComputeSprintCartTargetSpeed(
        float playerHorizSpeed,
        float cartHorizSpeed,
        float catchupMultiplier,
        float maxCap)
    {
        // Don't boost if the cart is blocked/stationary or barely moving
        if (cartHorizSpeed < SprintSyncMinCartSpeed) return VanillaCartSpeedCap;

        float desired = playerHorizSpeed * catchupMultiplier;
        if (desired <= VanillaCartSpeedCap) return VanillaCartSpeedCap;

        float ceiling = Math.Max(VanillaCartSpeedCap, maxCap);
        return Math.Min(desired, ceiling);
    }

    internal static bool IsExcludedByName(string? objectName)
    {
        if (string.IsNullOrEmpty(objectName)) return false;
        return objectName.IndexOf("Laser", StringComparison.OrdinalIgnoreCase) >= 0
            || objectName.IndexOf("Cannon", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsEligibleForShrink(PhysGrabObject item)
    {
        try
        {
            // Never shrink enemies/monsters, carts, players, or death heads
            if (IsEnemyField(item) || IsCartField(item)) return false;
            if (item.GetComponent<EnemyRigidbody>() != null) return false;
            if (item.GetComponent<PhysGrabCart>() != null) return false;
            if (item.GetComponent<PlayerTumble>() != null) return false;
            if (item.GetComponent<PlayerDeathHead>() != null) return false;

            // Always exclude lasers & cannons (matching ShrinkerCartPlus safety)
            if (IsExcludedByName(item.name)) return false;

            // Optional exclusion of all guns & melee weapons
            if (Plugin.ExcludeAllWeapons.Value)
            {
                if (item.GetComponent<ItemGun>() != null || item.GetComponent<ItemMelee>() != null)
                    return false;
            }

            bool isValuable = IsValuableField(item);
            if (isValuable) return Plugin.ShrinkValuables.Value;
            return Plugin.ShrinkOtherItems.Value;
        }
        catch
        {
            return false;
        }
    }
}
