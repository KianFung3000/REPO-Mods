using System;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace SoloSecondWind;

internal static class SoloReviveManager
{
    public static bool IsCountdownActive { get; private set; }
    public static bool WaitingForFloor { get; private set; }
    public static float CountdownRemaining { get; private set; }
    public static float CountdownTotal { get; private set; }
    public static int RevivesUsedThisLevel { get; private set; }
    public static float LastReviveToastTime { get; private set; } = -99f;

    private static bool _wasInLevel;
    private static float _waitingForFloorSeconds;

    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> PlayerIsDisabledField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isDisabled");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> PlayerDeadSetField =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("deadSet");
    private static readonly AccessTools.FieldRef<PlayerAvatar, PlayerDeathHead> PlayerDeathHeadField =
        AccessTools.FieldRefAccess<PlayerAvatar, PlayerDeathHead>("playerDeathHead");
    private static readonly AccessTools.FieldRef<PlayerDeathHead, PhysGrabObject> DeathHeadPhysGrabField =
        AccessTools.FieldRefAccess<PlayerDeathHead, PhysGrabObject>("physGrabObject");
    private static readonly AccessTools.FieldRef<PlayerDeathHead, bool> DeathHeadSpectatedGroundedField =
        AccessTools.FieldRefAccess<PlayerDeathHead, bool>("spectatedJumpGrounded");
    private static readonly AccessTools.FieldRef<PlayerHealth, int> PlayerHealthField =
        AccessTools.FieldRefAccess<PlayerHealth, int>("health");
    private static readonly AccessTools.FieldRef<PlayerHealth, int> PlayerMaxHealthField =
        AccessTools.FieldRefAccess<PlayerHealth, int>("maxHealth");
    private static readonly AccessTools.FieldRef<RunManager, bool> AllPlayersDeadField =
        AccessTools.FieldRefAccess<RunManager, bool>("allPlayersDead");
    private static readonly AccessTools.FieldRef<MenuManager, MenuPage> CurrentMenuPageField =
        AccessTools.FieldRefAccess<MenuManager, MenuPage>("currentMenuPage");

    public static int GetActivePlayerCount()
    {
        try
        {
            if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
                return PhotonNetwork.CurrentRoom.PlayerCount;

            if (GameDirector.instance != null && GameDirector.instance.PlayerList != null && GameDirector.instance.PlayerList.Count > 0)
                return GameDirector.instance.PlayerList.Count;
        }
        catch { }

        return 1;
    }

    public static bool IsSoloHostInLevel()
    {
        try
        {
            if (!Plugin.Enabled.Value) return false;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return false;
            if (!SemiFunc.RunIsLevel()) return false;
            return GetActivePlayerCount() <= 1;
        }
        catch
        {
            return false;
        }
    }

    public static bool ShouldBlockGameOver()
    {
        return IsSoloHostInLevel();
    }

    public static void CancelCountdown()
    {
        IsCountdownActive = false;
        WaitingForFloor = false;
        CountdownRemaining = 0f;
        CountdownTotal = 0f;
        _waitingForFloorSeconds = 0f;
    }

    public static void Tick(float dt)
    {
        if (dt <= 0f || dt > 0.5f) return;

        bool inLevel;
        try { inLevel = SemiFunc.RunIsLevel(); }
        catch { return; }

        if (inLevel && !_wasInLevel)
        {
            _wasInLevel = true;
            RevivesUsedThisLevel = 0;
            CancelCountdown();
        }
        else if (!inLevel && _wasInLevel)
        {
            _wasInLevel = false;
            RevivesUsedThisLevel = 0;
            CancelCountdown();
            return;
        }

        if (!inLevel) return;

        // Wait until level generation finishes so loading-screen isDisabled states never trigger a false countdown
        bool genDone = false;
        try { genDone = SemiFunc.LevelGenDone(); } catch { }
        if (!genDone)
        {
            if (IsCountdownActive) CancelCountdown();
            return;
        }

        if (!IsSoloHostInLevel())
        {
            if (IsCountdownActive)
            {
                Plugin.Log.LogInfo("Co-op player joined or no longer solo host -> cancelling SoloSecondWind countdown.");
                CancelCountdown();
            }
            return;
        }

        var player = PlayerAvatar.instance;
        if (player == null) return;

        bool isDead;
        try { isDead = PlayerIsDisabledField(player) || PlayerDeadSetField(player); }
        catch { return; }

        if (!isDead)
        {
            if (IsCountdownActive) CancelCountdown();
            return;
        }

        // Player is dead while solo
        if (!IsCountdownActive)
        {
            CountdownTotal = Mathf.Max(1f, Plugin.ReviveDelaySeconds.Value);
            CountdownRemaining = CountdownTotal;
            IsCountdownActive = true;
            WaitingForFloor = false;
            _waitingForFloorSeconds = 0f;
            Plugin.Log.LogInfo($"Solo death detected -> Second Wind countdown started ({CountdownTotal:0}s).");
            return;
        }

        CountdownRemaining = Mathf.Max(0f, CountdownRemaining - dt);
        if (CountdownRemaining > 0f) return;

        // Wait until the death-freeze animation finishes, the death head exists, and the head has landed on a floor
        PlayerDeathHead? head;
        try
        {
            if (GameDirector.instance == null || GameDirector.instance.currentState != GameDirector.gameState.Main)
                return;
            head = PlayerDeathHeadField(player);
            if (head == null)
                return;
        }
        catch
        {
            return;
        }

        if (!IsDeathHeadOnFloor(head, dt))
        {
            WaitingForFloor = true;
            return;
        }

        WaitingForFloor = false;
        PerformSoloRevive(player);
    }

    private static bool IsDeathHeadOnFloor(PlayerDeathHead head, float dt)
    {
        try
        {
            var pgo = DeathHeadPhysGrabField(head);
            var rb = pgo != null ? pgo.rb : head.GetComponent<Rigidbody>();
            Vector3 pos = pgo != null ? pgo.centerPoint : head.transform.position;

            // Block revive while falling into a pit or flying upward out of a pit
            if (rb != null && Mathf.Abs(rb.linearVelocity.y) > 0.65f)
            {
                _waitingForFloorSeconds = 0f;
                return false;
            }

            // Native grounded check from PlayerDeathHead
            if (DeathHeadSpectatedGroundedField(head))
                return true;

            // Raycast straight down ignoring the head's own colliders, requiring an upward-facing floor normal
            var hits = Physics.RaycastAll(pos + Vector3.up * 0.15f, Vector3.down, 0.85f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.collider.transform.IsChildOf(head.transform)) continue;
                if (hit.normal.y >= 0.55f)
                    return true;
            }

            // Anti-softlock fallback: if completely motionless on an uneven prop for 3s (not falling), allow revive
            if (rb != null && rb.linearVelocity.sqrMagnitude < 0.02f)
            {
                _waitingForFloorSeconds += dt;
                if (_waitingForFloorSeconds >= 3.0f)
                    return true;
            }
            else
            {
                _waitingForFloorSeconds = 0f;
            }
        }
        catch
        {
            return true;
        }

        return false;
    }

    private static void PerformSoloRevive(PlayerAvatar player)
    {
        CancelCountdown();
        RevivesUsedThisLevel++;

        try
        {
            if (RunManager.instance != null)
            {
                AllPlayersDeadField(RunManager.instance) = false;
            }

            // Revive in place on the floor at the death head (works in singleplayer and solo multiplayer lobbies)
            player.Revive(false);

            // Restore full Max HP
            if (player.playerHealth != null)
            {
                int curHp = PlayerHealthField(player.playerHealth);
                int maxHp = Mathf.Max(1, PlayerMaxHealthField(player.playerHealth));
                if (maxHp > curHp)
                {
                    player.playerHealth.HealOther(maxHp - curHp, false);
                }
            }

            // Grant 5s post-revive invincibility & monster stealth so enemies don't insta-kill on spawn
            float invSec = Plugin.PostReviveInvincibleSec.Value;
            if (invSec > 0f)
            {
                if (player.playerHealth != null)
                    player.playerHealth.InvincibleSet(invSec);
                player.OverrideDisableEnemyInvestigate(invSec);
            }

            LastReviveToastTime = Time.unscaledTime;
            Plugin.Log.LogInfo(
                $"Solo Second Wind revived player at full Max HP! (Revive #{RevivesUsedThisLevel}, Invincible={invSec:0.#}s)");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Solo Second Wind revive failed: {ex}");
        }
    }

    public static bool ShouldShowHud()
    {
        try
        {
            if (!IsCountdownActive && Time.unscaledTime - LastReviveToastTime > 2.5f) return false;
            if (MenuManager.instance != null && CurrentMenuPageField(MenuManager.instance) != null)
                return false;
            return SemiFunc.RunIsLevel();
        }
        catch
        {
            return false;
        }
    }
}
