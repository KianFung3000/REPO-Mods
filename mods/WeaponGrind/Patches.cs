using System.Collections;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace WeaponGrind;

internal static class Patches
{
    private static readonly AccessTools.FieldRef<ItemGun, HurtCollider> GunHurtColliderField =
        AccessTools.FieldRefAccess<ItemGun, HurtCollider>("hurtCollider");
    private static readonly AccessTools.FieldRef<ItemGun, ItemBattery> GunBatteryField =
        AccessTools.FieldRefAccess<ItemGun, ItemBattery>("itemBattery");
    private static readonly AccessTools.FieldRef<ItemGun, PhysGrabObject> GunPhysGrabField =
        AccessTools.FieldRefAccess<ItemGun, PhysGrabObject>("physGrabObject");
    private static readonly AccessTools.FieldRef<EnemyHealth, int> EnemyHealthCurrentField =
        AccessTools.FieldRefAccess<EnemyHealth, int>("healthCurrent");
    private static readonly AccessTools.FieldRef<Enemy, EnemyParent> EnemyParentField =
        AccessTools.FieldRefAccess<Enemy, EnemyParent>("EnemyParent");
    private static readonly AccessTools.FieldRef<Enemy, EnemyHealth> EnemyHealthField =
        AccessTools.FieldRefAccess<Enemy, EnemyHealth>("Health");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> PlayerIsDisabledField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isDisabled");
    private static readonly AccessTools.FieldRef<PlayerHealth, int> PlayerHealthCurrentField =
        AccessTools.FieldRefAccess<PlayerHealth, int>("health");
    private static readonly AccessTools.FieldRef<PlayerHealth, int> PlayerHealthMaxField =
        AccessTools.FieldRefAccess<PlayerHealth, int>("maxHealth");

    private static bool _isBurstFollowUpShot;

    private static readonly AccessTools.FieldRef<ItemMelee, ItemBattery> MeleeBatteryField =
        AccessTools.FieldRefAccess<ItemMelee, ItemBattery>("itemBattery");
    private static readonly AccessTools.FieldRef<ItemMelee, PlayerAvatar> MeleePlayerAvatarField =
        AccessTools.FieldRefAccess<ItemMelee, PlayerAvatar>("playerAvatar");
    private static readonly AccessTools.FieldRef<ItemMelee, PhysGrabObject> MeleePhysGrabField =
        AccessTools.FieldRefAccess<ItemMelee, PhysGrabObject>("physGrabObject");

    private static readonly AccessTools.FieldRef<HurtCollider, PlayerAvatar> HurtPlayerCausingField =
        AccessTools.FieldRefAccess<HurtCollider, PlayerAvatar>("playerCausingHurt");

    private static readonly AccessTools.FieldRef<EnemyHealth, Enemy> EnemyHealthEnemyField =
        AccessTools.FieldRefAccess<EnemyHealth, Enemy>("enemy");
    private static readonly AccessTools.FieldRef<EnemyHealth, bool> EnemyHealthDeadField =
        AccessTools.FieldRefAccess<EnemyHealth, bool>("dead");
    private static readonly AccessTools.FieldRef<Enemy, bool> EnemyHasHealthField =
        AccessTools.FieldRefAccess<Enemy, bool>("HasHealth");
    private static readonly AccessTools.FieldRef<PhysGrabObject, PlayerAvatar> PhysGrabLastPlayerField =
        AccessTools.FieldRefAccess<PhysGrabObject, PlayerAvatar>("lastPlayerGrabbing");

    // ------------------------------------------------------------------
    // 1. Tag gun bullets so HurtCollider.EnemyHurt knows which gun fired
    // ------------------------------------------------------------------
    [HarmonyPatch(typeof(ItemGun), nameof(ItemGun.ShootBulletRPC))]
    [HarmonyPostfix]
    private static void ItemGun_ShootBulletRPC_Postfix(ItemGun __instance)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null) return;

        var hurtCollider = GunHurtColliderField(__instance);
        if (hurtCollider == null) return;

        if (!WeaponXPManager.TryGetWeaponInfo(__instance.gameObject, out string key, out string displayName))
            return;

        var tag = hurtCollider.GetComponent<WeaponHurtTag>() ?? hurtCollider.gameObject.AddComponent<WeaponHurtTag>();
        tag.WeaponKey = key;
        tag.DisplayName = displayName;
        tag.IsMelee = false;
        tag.Attacker = HurtPlayerCausingField(hurtCollider);
    }

    // ------------------------------------------------------------------
    // 2. Gun & Melee Battery Efficiency (refund drained fraction on host)
    // ------------------------------------------------------------------
    [HarmonyPatch(typeof(ItemGun), nameof(ItemGun.ShootRPC))]
    [HarmonyPrefix]
    private static void ItemGun_ShootRPC_Prefix(ItemGun __instance, out float __state)
    {
        __state = -1f;
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        var bat = GunBatteryField(__instance);
        if (bat != null) __state = bat.batteryLife;
    }

    [HarmonyPatch(typeof(ItemGun), nameof(ItemGun.ShootRPC))]
    [HarmonyPostfix]
    private static void ItemGun_ShootRPC_Postfix(ItemGun __instance, float __state)
    {
        if (__state < 0f || !Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        var bat = GunBatteryField(__instance);
        var pgo = GunPhysGrabField(__instance);
        var shooter = pgo != null ? PhysGrabLastPlayerField(pgo) : null;
        EvolutionPair evos = default;

        if (WeaponXPManager.TryGetWeaponInfo(__instance.gameObject, out string key, out _))
        {
            evos = WeaponXPManager.GetOrRollEvolutions(key, isMelee: false, shooter);
        }

        if (bat != null)
        {
            AdjustBatteryWithEvolution(__instance.gameObject, bat, __state, evos);
        }

        // Overheated cursed recoil (-4 HP on shot; skipped on Burst Fire follow-ups so 1 trigger pull = -4 HP)
        if (!_isBurstFollowUpShot && evos.Has(WeaponEvolution.Overheated) && shooter != null && shooter.playerHealth != null && !PlayerIsDisabledField(shooter))
        {
            try { shooter.playerHealth.HurtOther(4, shooter.transform.position, true, -1, false); } catch { }
        }

        // Burst Fire evolution: fire 2 rapid follow-up shots (3-round burst total!)
        if (!_isBurstFollowUpShot && evos.Has(WeaponEvolution.BurstFire) && __instance != null && Plugin.Instance != null)
        {
            Plugin.Instance.StartCoroutine(BurstFollowUpRoutine(__instance));
        }
    }

    private static IEnumerator BurstFollowUpRoutine(ItemGun gun)
    {
        for (int i = 0; i < 2; i++)
        {
            yield return new WaitForSeconds(0.085f);
            if (gun == null || !gun.gameObject.activeInHierarchy) yield break;
            var bat = GunBatteryField(gun);
            if (bat != null && bat.batteryLife <= 0.1f) yield break;

            try
            {
                _isBurstFollowUpShot = true;
                gun.Shoot();
            }
            catch { }
            finally
            {
                _isBurstFollowUpShot = false;
            }
        }
    }

    [HarmonyPatch(typeof(ItemMelee), nameof(ItemMelee.SwingHitRPC))]
    [HarmonyPrefix]
    private static void ItemMelee_SwingHitRPC_Prefix(ItemMelee __instance, out float __state)
    {
        __state = -1f;
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        var bat = MeleeBatteryField(__instance);
        if (bat != null) __state = bat.batteryLife;
    }

    [HarmonyPatch(typeof(ItemMelee), nameof(ItemMelee.SwingHitRPC))]
    [HarmonyPostfix]
    private static void ItemMelee_SwingHitRPC_Postfix(ItemMelee __instance, float __state)
    {
        if (__state < 0f || !Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        var bat = MeleeBatteryField(__instance);
        if (bat == null) return;

        var attacker = MeleePlayerAvatarField(__instance);
        if (attacker == null)
        {
            var pgo = MeleePhysGrabField(__instance);
            if (pgo != null) attacker = PhysGrabLastPlayerField(pgo);
        }

        EvolutionPair evos = default;
        if (WeaponXPManager.TryGetWeaponInfo(__instance.gameObject, out string key, out _))
            evos = WeaponXPManager.GetOrRollEvolutions(key, isMelee: true, attacker);

        AdjustBatteryWithEvolution(__instance.gameObject, bat, __state, evos);
    }

    [HarmonyPatch(typeof(ItemMelee), nameof(ItemMelee.EnemyOrPVPSwingHitRPC))]
    [HarmonyPrefix]
    private static void ItemMelee_EnemyOrPVPSwingHitRPC_Prefix(ItemMelee __instance, out float __state)
    {
        __state = -1f;
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        var bat = MeleeBatteryField(__instance);
        if (bat != null) __state = bat.batteryLife;
    }

    [HarmonyPatch(typeof(ItemMelee), nameof(ItemMelee.EnemyOrPVPSwingHitRPC))]
    [HarmonyPostfix]
    private static void ItemMelee_EnemyOrPVPSwingHitRPC_Postfix(ItemMelee __instance, float __state)
    {
        if (__state < 0f || !Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        var bat = MeleeBatteryField(__instance);
        if (bat == null) return;

        var attacker = MeleePlayerAvatarField(__instance);
        if (attacker == null)
        {
            var pgo = MeleePhysGrabField(__instance);
            if (pgo != null) attacker = PhysGrabLastPlayerField(pgo);
        }

        EvolutionPair evos = default;
        if (WeaponXPManager.TryGetWeaponInfo(__instance.gameObject, out string key, out _))
            evos = WeaponXPManager.GetOrRollEvolutions(key, isMelee: true, attacker);

        AdjustBatteryWithEvolution(__instance.gameObject, bat, __state, evos);
    }

    private static void AdjustBatteryWithEvolution(GameObject weaponGo, ItemBattery bat, float beforeLife, EvolutionPair evos)
    {
        float drained = beforeLife - bat.batteryLife;
        if (drained <= 0f) return;

        if (!WeaponXPManager.TryGetWeaponInfo(weaponGo, out string key, out _))
            return;

        float reduction = WeaponXPManager.GetBatteryReduction(key);
        float finalDrain = drained * (1f - reduction);

        finalDrain = ApplySingleBatteryEvo(finalDrain, evos.Primary);
        finalDrain = ApplySingleBatteryEvo(finalDrain, evos.Secondary);

        bat.batteryLife = Mathf.Clamp(beforeLife - finalDrain, 0f, 100f);
    }

    private static float ApplySingleBatteryEvo(float drain, WeaponEvolution evo)
    {
        return evo switch
        {
            WeaponEvolution.EcoCore => drain * 0.35f,
            WeaponEvolution.Overheated => drain * 1.75f,
            WeaponEvolution.PowerDrain or WeaponEvolution.BrittleGiant => drain * 2.0f,
            _ => drain
        };
    }

    // ------------------------------------------------------------------
    // 3. Damage Scaling, Evolutions, + Hit/Assist Tracking on EnemyHurt
    // ------------------------------------------------------------------
    private struct DamageState
    {
        public bool DamageModified;
        public int OriginalDamage;
        public bool ForceModified;
        public float OriginalForce;
    }

    [HarmonyPatch(typeof(HurtCollider), "EnemyHurt")]
    [HarmonyPrefix]
    private static void HurtCollider_EnemyHurt_Prefix(HurtCollider __instance, Enemy _enemy, out DamageState __state)
    {
        __state = default;
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null || _enemy == null || !EnemyHasHealthField(_enemy)) return;

        if (!TryResolveWeapon(__instance, out string key, out string displayName, out bool isMelee, out PlayerAvatar? attacker))
            return;

        bool synergyCombo = WeaponXPManager.RecordHit(_enemy, key, displayName, isMelee, attacker);

        var evos = WeaponXPManager.GetOrRollEvolutions(key, isMelee, attacker);

        float mult = WeaponXPManager.GetDamageMultiplier(key);
        if (synergyCombo)
            mult *= (1f + Plugin.SynergyDamageBonus.Value);

        float forceMult = 1f;
        bool forceOneDamage = false;

        ApplySingleHitEvolution(evos.Primary, _enemy, attacker, ref mult, ref forceMult, ref forceOneDamage);
        ApplySingleHitEvolution(evos.Secondary, _enemy, attacker, ref mult, ref forceMult, ref forceOneDamage);

        if (__instance.enemyDamage > 0 && (forceOneDamage || !Mathf.Approximately(mult, 1f)))
        {
            __state.DamageModified = true;
            __state.OriginalDamage = __instance.enemyDamage;
            __instance.enemyDamage = forceOneDamage ? 1 : Mathf.Max(1, Mathf.RoundToInt(__instance.enemyDamage * mult));
        }

        if (__instance.enemyHitForce > 0f && forceMult > 1f)
        {
            __state.ForceModified = true;
            __state.OriginalForce = __instance.enemyHitForce;
            __instance.enemyHitForce *= forceMult;
        }
    }

    private static void ApplySingleHitEvolution(
        WeaponEvolution evo,
        Enemy enemy,
        PlayerAvatar? attacker,
        ref float mult,
        ref float forceMult,
        ref bool forceOneDamage)
    {
        switch (evo)
        {
            case WeaponEvolution.BurstFire:
                // 3-round burst: 0.42x per bullet = 1.26x total burst DPS
                mult *= 0.42f;
                break;
            case WeaponEvolution.HeavySniper:
                mult *= 1.35f;
                break;
            case WeaponEvolution.ShockwaveRounds:
                mult *= 1.15f;
                forceMult *= 2.0f;
                break;
            case WeaponEvolution.CritShot:
                if (UnityEngine.Random.value < 0.25f) mult *= 1.75f;
                break;
            case WeaponEvolution.Overheated:
                mult *= 1.50f;
                break;
            case WeaponEvolution.CursedTrigger:
                if (UnityEngine.Random.value < 0.25f) forceOneDamage = true;
                else mult *= 1.40f;
                break;
            case WeaponEvolution.PowerDrain:
                mult *= 1.45f;
                break;
            case WeaponEvolution.VampireBlade:
                if (attacker != null && attacker.playerHealth != null && !PlayerIsDisabledField(attacker))
                {
                    try { attacker.playerHealth.HealOther(2, false); } catch { }
                }
                break;
            case WeaponEvolution.TitanSlam:
                mult *= 1.20f;
                forceMult *= 2.2f;
                break;
            case WeaponEvolution.Executioner:
                if (IsExecutionerTarget(enemy)) mult *= 1.40f;
                break;
            case WeaponEvolution.Berserker:
                mult *= GetBerserkerMultiplier(attacker);
                break;
            case WeaponEvolution.CritCleaver:
                if (UnityEngine.Random.value < 0.25f) mult *= 1.80f;
                break;
            case WeaponEvolution.BloodPact:
                mult *= 1.50f;
                if (attacker != null && attacker.playerHealth != null && !PlayerIsDisabledField(attacker))
                {
                    try { attacker.playerHealth.HurtOther(4, attacker.transform.position, true, -1, false); } catch { }
                }
                break;
            case WeaponEvolution.BrittleGiant:
                mult *= 1.40f;
                forceMult *= 2.2f;
                break;
            case WeaponEvolution.GamblersEdge:
                mult *= (UnityEngine.Random.value < 0.25f) ? 0.50f : 1.40f;
                break;
        }
    }

    [HarmonyPatch(typeof(HurtCollider), "EnemyHurt")]
    [HarmonyPostfix]
    private static void HurtCollider_EnemyHurt_Postfix(HurtCollider __instance, DamageState __state)
    {
        if (__instance == null) return;
        if (__state.DamageModified) __instance.enemyDamage = __state.OriginalDamage;
        if (__state.ForceModified) __instance.enemyHitForce = __state.OriginalForce;
    }

    private static float GetBerserkerMultiplier(PlayerAvatar? attacker)
    {
        if (attacker == null || attacker.playerHealth == null) return 1f;
        try
        {
            int cur = PlayerHealthCurrentField(attacker.playerHealth);
            int max = Mathf.Max(1, PlayerHealthMaxField(attacker.playerHealth));
            float missingRatio = Mathf.Clamp01(1f - ((float)cur / max));
            return 1f + missingRatio * 0.50f; // Up to +50% damage when near 0 HP
        }
        catch
        {
            return 1f;
        }
    }

    private static bool IsExecutionerTarget(Enemy enemy)
    {
        try
        {
            var parent = EnemyParentField(enemy);
            if (parent != null && parent.difficulty == EnemyParent.Difficulty.Difficulty3)
                return true;

            var eh = EnemyHealthField(enemy);
            if (eh != null && eh.health > 0)
            {
                float ratio = (float)EnemyHealthCurrentField(eh) / eh.health;
                if (ratio <= 0.5f) return true;
            }
        }
        catch { }

        return false;
    }

    private static bool TryResolveWeapon(
        HurtCollider hurtCollider,
        out string weaponKey,
        out string displayName,
        out bool isMelee,
        out PlayerAvatar? attacker)
    {
        weaponKey = "";
        displayName = "";
        isMelee = false;
        attacker = null;

        // Case A: Gun bullet tagged in ShootBulletRPC
        var tag = hurtCollider.GetComponent<WeaponHurtTag>();
        if (tag != null && !string.IsNullOrEmpty(tag.WeaponKey))
        {
            weaponKey = tag.WeaponKey;
            displayName = tag.DisplayName;
            isMelee = tag.IsMelee;
            attacker = tag.Attacker ?? HurtPlayerCausingField(hurtCollider);
            return true;
        }

        // Case B: Melee weapon HurtCollider
        var melee = hurtCollider.GetComponentInParent<ItemMelee>();
        if (melee != null && WeaponXPManager.TryGetWeaponInfo(melee.gameObject, out weaponKey, out displayName))
        {
            isMelee = true;
            attacker = MeleePlayerAvatarField(melee);
            if (attacker == null)
            {
                var pgo = MeleePhysGrabField(melee);
                if (pgo != null) attacker = PhysGrabLastPlayerField(pgo);
            }
            if (attacker == null)
                attacker = HurtPlayerCausingField(hurtCollider);
            return true;
        }

        // Case C: Fallback for any gun with a child HurtCollider
        var gun = hurtCollider.GetComponentInParent<ItemGun>();
        if (gun != null && WeaponXPManager.TryGetWeaponInfo(gun.gameObject, out weaponKey, out displayName))
        {
            isMelee = false;
            attacker = HurtPlayerCausingField(hurtCollider);
            return true;
        }

        return false;
    }

    // ------------------------------------------------------------------
    // 4. Award Kill + Assist XP & Melee Heal on EnemyHealth.Death
    // ------------------------------------------------------------------
    [HarmonyPatch(typeof(EnemyHealth), "Death")]
    [HarmonyPrefix]
    private static void EnemyHealth_Death_Prefix(EnemyHealth __instance)
    {
        if (!Plugin.Enabled.Value || !SemiFunc.IsMasterClientOrSingleplayer()) return;
        if (__instance == null || EnemyHealthDeadField(__instance)) return;

        var enemy = EnemyHealthEnemyField(__instance);
        if (enemy != null)
        {
            WeaponXPManager.OnEnemyKilled(enemy);
        }
    }

    // ------------------------------------------------------------------
    // 5. Option 4A Save / Load Hooks (StatsManager)
    // ------------------------------------------------------------------
    [HarmonyPatch(typeof(StatsManager), nameof(StatsManager.SaveGame))]
    [HarmonyPostfix]
    private static void StatsManager_SaveGame_Postfix(string fileName)
    {
        if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
        WeaponXPManager.SaveForFile(fileName);
    }

    [HarmonyPatch(typeof(StatsManager), nameof(StatsManager.LoadGame))]
    [HarmonyPostfix]
    private static void StatsManager_LoadGame_Postfix(string fileName)
    {
        if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
        WeaponXPManager.LoadForFile(fileName);
    }

    [HarmonyPatch(typeof(StatsManager), nameof(StatsManager.SaveFileCreate))]
    [HarmonyPostfix]
    private static void StatsManager_SaveFileCreate_Postfix(string saveFileName)
    {
        if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
        WeaponXPManager.ClearRuntime();
        WeaponXPManager.SaveForFile(saveFileName);
    }

    [HarmonyPatch(typeof(StatsManager), nameof(StatsManager.ResetAllStats))]
    [HarmonyPostfix]
    private static void StatsManager_ResetAllStats_Postfix()
    {
        WeaponXPManager.ClearRuntime();
    }

    [HarmonyPatch(typeof(StatsManager), nameof(StatsManager.StuffNeedingResetAtTheEndOfAScene))]
    [HarmonyPostfix]
    private static void StatsManager_SceneReset_Postfix()
    {
        WeaponXPManager.ClearCombatRecords();
    }
}
