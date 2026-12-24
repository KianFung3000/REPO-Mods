using System;
using System.Collections.Generic;
using Xunit;

namespace WeaponGrind.Tests;

public class ProgressionLogicTests
{
    private static int GetXpForNextLevel(int currentLevel, int baseXp = 100, double mult = 2.0)
        => Math.Max(1, (int)Math.Round(baseXp * Math.Pow(mult, Math.Max(0, currentLevel))));

    private static float GetBatteryReduction(int level, float perLevel = 0.12f, float maxCap = 0.85f)
        => level <= 0 ? 0f : Math.Clamp(level * perLevel, 0f, maxCap);

    private static int GetMapScaledKillXp(int baseKillXp, int levelsCompleted, float bonusPerLevel = 0.15f)
        => Math.Max(1, (int)Math.Round(baseKillXp * (1f + Math.Max(0, levelsCompleted) * bonusPerLevel)));

    [Theory]
    [InlineData(0, 100)]
    [InlineData(1, 200)]
    [InlineData(2, 400)]
    [InlineData(3, 800)]
    [InlineData(4, 1600)]
    public void XpCurve_DoublesEveryLevel(int currentLevel, int expected)
    {
        Assert.Equal(expected, GetXpForNextLevel(currentLevel));
    }

    [Fact]
    public void BatteryReduction_CapsAt85Percent()
    {
        Assert.Equal(0f, GetBatteryReduction(0));
        Assert.Equal(0.60f, GetBatteryReduction(5), 3);
        Assert.Equal(0.85f, GetBatteryReduction(8), 3);
        Assert.Equal(0.85f, GetBatteryReduction(10), 3);
    }

    [Fact]
    public void MapLevelBonus_ScalesKillXpCorrectly()
    {
        Assert.Equal(100, GetMapScaledKillXp(100, 0)); // Map 1
        Assert.Equal(160, GetMapScaledKillXp(100, 4)); // Map 5
        Assert.Equal(235, GetMapScaledKillXp(100, 9)); // Map 10
    }

    [Fact]
    public void SameWeaponTeammateAssist_Awards120Percent_NoSelfAssist()
    {
        int killXp = 100;
        int assistXp = (int)Math.Round(killXp * 0.20f);

        // Case 1: Single player hits twice with shotgun -> 100 XP only
        var soloContributors = new HashSet<(string Weapon, int AttackerId)> { ("shotgun", 1001) };
        int soloTotal = killXp;
        foreach (var c in soloContributors)
        {
            if (c.Weapon == "shotgun" && c.AttackerId == 1001) continue;
            soloTotal += assistXp;
        }
        Assert.Equal(100, soloTotal);

        // Case 2: Teammate (2001) assists killer (1001) with same shotgun -> 120 XP
        var coopContributors = new HashSet<(string Weapon, int AttackerId)> { ("shotgun", 1001), ("shotgun", 2001) };
        int coopTotal = killXp;
        foreach (var c in coopContributors)
        {
            if (c.Weapon == "shotgun" && c.AttackerId == 1001) continue;
            coopTotal += assistXp;
        }
        Assert.Equal(120, coopTotal);
    }

    [Fact]
    public void EvolutionUnlock_RequiresUnlockLevelAndPersistsPerPlayer()
    {
        var evoMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int unlockLevel = 5;

        // Below Lv.5 -> no evolution
        int level = 4;
        Assert.False(level >= unlockLevel);

        // At Lv.5 -> Player A and Player B can hold different personal evolutions
        level = 5;
        Assert.True(level >= unlockLevel);
        evoMap["playerA"] = "BurstFire";
        evoMap["playerB"] = "ShockwaveRounds";
        Assert.Equal("BurstFire", evoMap["playerA"]);
        Assert.Equal("ShockwaveRounds", evoMap["playerB"]);
    }

    [Theory]
    [InlineData(false, false, 7)]  // Gun normal only
    [InlineData(false, true, 10)]  // Gun normal + 3 cursed
    [InlineData(true, false, 7)]   // Melee normal only
    [InlineData(true, true, 10)]   // Melee normal + 3 cursed
    public void EvolutionPool_RespectsIncludeCursedToggle_AndAvoidsBackToBackRepeat(
        bool isMelee, bool includeCursed, int expectedPoolSize)
    {
        var pool = isMelee
            ? new List<string> { "VampireBlade", "TitanSlam", "Executioner", "Berserker", "CritCleaver", "TeamSiphon", "BountyCleaver" }
            : new List<string> { "BurstFire", "HeavySniper", "ShockwaveRounds", "CritShot", "EcoCore", "BountyHunter", "SiphonRounds" };

        if (includeCursed)
        {
            if (isMelee)
                pool.AddRange(new[] { "BloodPact", "BrittleGiant", "GamblersEdge" });
            else
                pool.AddRange(new[] { "Overheated", "CursedTrigger", "PowerDrain" });
        }

        Assert.Equal(expectedPoolSize, pool.Count);

        // Removing the previous round's evolution prevents back-to-back repeats
        string prev = pool[0];
        pool.Remove(prev);
        Assert.Equal(expectedPoolSize - 1, pool.Count);
        Assert.DoesNotContain(prev, pool);
    }

    [Theory]
    [InlineData(false, 7)]
    [InlineData(true, 10)]
    public void AscendedDualEvolution_RollsTwoDistinctEvolutions_AnyNormalOrCursedMix(bool includeCursed, int expectedPoolSize)
    {
        var pool = new List<string> { "BurstFire", "HeavySniper", "ShockwaveRounds", "CritShot", "EcoCore", "BountyHunter", "SiphonRounds" };
        if (includeCursed)
            pool.AddRange(new[] { "Overheated", "CursedTrigger", "PowerDrain" });

        Assert.Equal(expectedPoolSize, pool.Count);

        var rng = new Random(42);
        bool sawDoubleCursed = false;
        for (int i = 0; i < 200; i++)
        {
            string primary = pool[rng.Next(pool.Count)];
            var secondPool = new List<string>(pool);
            secondPool.Remove(primary);
            string secondary = secondPool[rng.Next(secondPool.Count)];

            Assert.NotEqual(primary, secondary);
            if (includeCursed && (primary is "Overheated" or "CursedTrigger" or "PowerDrain")
                && (secondary is "Overheated" or "CursedTrigger" or "PowerDrain"))
            {
                sawDoubleCursed = true;
            }
        }

        if (includeCursed)
            Assert.True(sawDoubleCursed, "Dual evolution pool should allow double cursed combinations.");
    }

    [Fact]
    public void CoopSynergy_RequiresDifferentPlayerAndDifferentWeaponWithinWindow()
    {
        static bool TriggersSynergy(int prevPlayer, string prevWeapon, float prevTime, int curPlayer, string curWeapon, float curTime, float window = 6f)
        {
            if (prevPlayer == 0 || curPlayer == 0) return false;
            if (curTime - prevTime > window) return false;
            return prevPlayer != curPlayer && !string.Equals(prevWeapon, curWeapon, StringComparison.OrdinalIgnoreCase);
        }

        // Different players, different weapons within 6s -> triggers
        Assert.True(TriggersSynergy(1001, "tranqgun", 10.0f, 2002, "shotgun", 13.5f));
        // Same player switching weapons -> does NOT trigger
        Assert.False(TriggersSynergy(1001, "tranqgun", 10.0f, 1001, "shotgun", 11.0f));
        // Different players using exact same weapon type -> does NOT trigger (covered by 120% assist instead)
        Assert.False(TriggersSynergy(1001, "shotgun", 10.0f, 2002, "shotgun", 11.0f));
        // Expired combo window (> 6s) -> does NOT trigger
        Assert.False(TriggersSynergy(1001, "tranqgun", 10.0f, 2002, "shotgun", 16.5f));
    }

    [Theory]
    [InlineData(0, 1.00f)]
    [InlineData(2, 1.00f)]
    [InlineData(3, 1.15f)]
    [InlineData(4, 1.15f)]
    [InlineData(5, 1.25f)]
    [InlineData(7, 1.25f)]
    [InlineData(8, 1.35f)]
    [InlineData(12, 1.35f)]
    public void KillstreakMomentum_ScalesBonusXpByTier(int streak, float expectedMult)
    {
        static float GetStreakMult(int s, int start = 3)
        {
            if (s >= start + 5) return 1.35f;
            if (s >= start + 2) return 1.25f;
            if (s >= start) return 1.15f;
            return 1.00f;
        }

        Assert.Equal(expectedMult, GetStreakMult(streak), 2);
    }
}
