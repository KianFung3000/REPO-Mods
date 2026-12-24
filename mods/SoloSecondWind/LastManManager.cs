using System;
using HarmonyLib;
using UnityEngine;

namespace SoloSecondWind;

internal static class LastManManager
{
    public static bool IsActive { get; private set; }
    public static PlayerAvatar? ActiveSurvivor { get; private set; }
    public static string SurvivorName { get; private set; } = "";

    private static float _regenTimer;

    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> DeadSetField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("deadSet");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> IsDisabledField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isDisabled");
    private static readonly AccessTools.FieldRef<PlayerAvatar, string> PlayerNameField =
        AccessTools.FieldRefAccess<PlayerAvatar, string>("playerName");

    public static void Reset()
    {
        IsActive = false;
        ActiveSurvivor = null;
        SurvivorName = "";
        _regenTimer = 0f;
    }

    public static bool IsLastSurvivorHealth(PlayerHealth? health)
    {
        if (!IsActive || ActiveSurvivor == null || health == null) return false;
        return ActiveSurvivor.playerHealth == health;
    }

    public static void Tick(float dt)
    {
        if (dt <= 0f || dt > 0.5f) return;

        bool isHost = false;
        try { isHost = SemiFunc.IsMasterClientOrSingleplayer(); }
        catch { }

        if (!isHost || !Plugin.Enabled.Value || !Plugin.EnableLastManStanding.Value)
        {
            if (IsActive) Reset();
            return;
        }

        bool inPlayableLevel = false;
        try
        {
            inPlayableLevel = SemiFunc.RunIsLevel()
                && !SemiFunc.RunIsShop()
                && !SemiFunc.RunIsLobby()
                && SemiFunc.LevelGenDone()
                && GameDirector.instance != null
                && GameDirector.instance.currentState == GameDirector.gameState.Main;
        }
        catch { }

        if (!inPlayableLevel || GameDirector.instance?.PlayerList == null)
        {
            if (IsActive) Reset();
            return;
        }

        int totalPlayers = 0;
        int alivePlayers = 0;
        PlayerAvatar? soleAlive = null;

        var list = GameDirector.instance.PlayerList;
        for (int i = 0; i < list.Count; i++)
        {
            var p = list[i];
            if (p == null) continue;
            totalPlayers++;

            if (!DeadSetField(p) && !IsDisabledField(p))
            {
                alivePlayers++;
                soleAlive = p;
            }
        }

        if (!ShouldActivateLastManStanding(totalPlayers, alivePlayers, inPlayableLevel) || soleAlive == null)
        {
            if (IsActive)
            {
                Plugin.Log.LogInfo("[LastManStanding] Ended (squad revived or run state changed).");
                Reset();
            }
            return;
        }

        if (!IsActive || ActiveSurvivor != soleAlive)
        {
            ActivateFor(soleAlive);
        }

        int regenHp = Plugin.LastManRegenHP.Value;
        if (regenHp > 0 && ActiveSurvivor != null && ActiveSurvivor.playerHealth != null)
        {
            _regenTimer -= dt;
            if (_regenTimer <= 0f)
            {
                _regenTimer = Mathf.Max(1.0f, Plugin.LastManRegenIntervalSec.Value);
                try { ActiveSurvivor.playerHealth.HealOther(regenHp, false); }
                catch { }
            }
        }

        if (ActiveSurvivor == PlayerAvatar.instance && PlayerController.instance != null)
        {
            float spd = Mathf.Clamp(Plugin.LastManHostSpeedMultiplier.Value, 1.0f, 1.75f);
            if (spd > 1.01f)
            {
                try { PlayerController.instance.OverrideSpeed(spd, 0.35f, spd); }
                catch { }
            }

            float stamBonus = Mathf.Max(0f, Plugin.LastManHostStaminaRegenPerSec.Value);
            if (stamBonus > 0f)
            {
                float maxEnergy = Mathf.Max(40f, PlayerController.instance.EnergyStart);
                PlayerController.instance.EnergyCurrent = Mathf.Min(
                    maxEnergy,
                    PlayerController.instance.EnergyCurrent + stamBonus * dt);
            }
        }
    }

    private static void ActivateFor(PlayerAvatar survivor)
    {
        IsActive = true;
        ActiveSurvivor = survivor;
        SurvivorName = PlayerNameField(survivor) ?? "Survivor";
        _regenTimer = Mathf.Max(1.0f, Plugin.LastManRegenIntervalSec.Value);

        if (survivor.playerHealth != null)
        {
            int heal = Mathf.Max(0, Plugin.LastManHealHP.Value);
            if (heal > 0)
            {
                try { survivor.playerHealth.HealOther(heal, true); }
                catch { }
            }

            float shield = Mathf.Max(0f, Plugin.LastManShieldSeconds.Value);
            if (shield > 0f)
            {
                try { survivor.playerHealth.InvincibleSet(shield); }
                catch { }
            }
        }

        Plugin.Log.LogInfo($"[LastManStanding] Activated for {SurvivorName}! (+{Plugin.LastManHealHP.Value} HP, -{Mathf.RoundToInt(Plugin.LastManDamageReduction.Value * 100f)}% dmg taken)");
    }

    internal static bool ShouldActivateLastManStanding(int totalPlayers, int alivePlayers, bool inPlayableLevel)
    {
        return inPlayableLevel && totalPlayers >= 2 && alivePlayers == 1;
    }

    internal static int ApplyDamageReduction(int incomingDamage, float reductionFraction)
    {
        if (incomingDamage <= 0) return incomingDamage;
        float clamped = Math.Max(0f, Math.Min(0.75f, reductionFraction));
        int reduced = (int)Math.Round(incomingDamage * (1f - clamped));
        return Math.Max(1, reduced);
    }
}
