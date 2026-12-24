using System.Collections.Generic;
using Xunit;

namespace RoundChaos.Tests;

public class EventRuleTests
{
    private static List<string> BuildWorldPool(string slot1Event, int playerCount = 2)
    {
        var pool = new List<string>
        {
            "LowGravity", "HeavyGravity", "Poltergeist", "Loudmouth", "CampEject", "RegenAura"
        };
        if (playerCount >= 2)
            pool.Add("HotPotato");
        if (slot1Event != "TitanBounty")
            pool.Add("FragileMonsters");
        return pool;
    }

    private static List<string> BuildEscapePool(string slot2World)
    {
        var pool = new List<string>
        {
            "AdrenalineEscape", "CollapseTremors", "ExpressEscape", "ShockwaveBreak"
        };
        if (slot2World != "LowGravity")
            pool.Add("ZeroGEscape");
        return pool;
    }

    [Fact]
    public void FragileMonsters_NeverPairsWithBossBounties()
    {
        var poolWithBoss = BuildWorldPool("TitanBounty");
        Assert.DoesNotContain("FragileMonsters", poolWithBoss);

        var poolWithGold = BuildWorldPool("GoldRush");
        Assert.Contains("FragileMonsters", poolWithGold);
    }

    [Fact]
    public void HotPotato_OnlyRollsInCoopWithTwoOrMorePlayers()
    {
        var soloPool = BuildWorldPool("GoldRush", playerCount: 1);
        Assert.DoesNotContain("HotPotato", soloPool);
        Assert.Equal(7, soloPool.Count);

        var coopPool = BuildWorldPool("GoldRush", playerCount: 2);
        Assert.Contains("HotPotato", coopPool);
        Assert.Equal(8, coopPool.Count);
    }

    private static bool IsTruckScreenReady(
        bool started,
        bool isTyping,
        int lineIdx,
        int lineCount,
        bool autoNextPage,
        bool hasNextPage,
        float idleSince,
        float queueAge)
    {
        if (!started || isTyping) return false;
        bool pageFinished = lineIdx >= lineCount && !(autoNextPage && hasNextPage);
        return (pageFinished && idleSince >= 0.35f) || queueAge >= 15.0f;
    }

    [Fact]
    public void ZeroGEscape_SkipsWhenMoonGravityAlreadyActive()
    {
        var withMoon = BuildEscapePool("LowGravity");
        Assert.DoesNotContain("ZeroGEscape", withMoon);
        Assert.Equal(4, withMoon.Count);

        var withPoltergeist = BuildEscapePool("Poltergeist");
        Assert.Contains("ZeroGEscape", withPoltergeist);
        Assert.Equal(5, withPoltergeist.Count);
    }

    [Fact]
    public void TruckScreenQueue_WaitsUntilIntroPageFinishesTyping()
    {
        // Still typing intro -> must wait so MessageSendCustomRPC doesn't drop it
        Assert.False(IsTruckScreenReady(true, true, 0, 3, false, false, 1.0f, 3.0f));
        // Between lines of intro page -> must wait
        Assert.False(IsTruckScreenReady(true, false, 1, 3, false, false, 0.5f, 4.0f));
        // Finished page, idle >= 0.35s -> ready!
        Assert.True(IsTruckScreenReady(true, false, 3, 3, false, false, 0.4f, 6.0f));
        // Safety fallback after 15s when not typing -> ready!
        Assert.True(IsTruckScreenReady(true, false, 1, 3, false, false, 0.1f, 15.5f));
    }

    private static float ComputeHeavyGravityCompensation(float currentGravityY, float originalGravityY)
    {
        if (currentGravityY >= originalGravityY) return 0f;
        return originalGravityY - currentGravityY;
    }

    [Fact]
    public void HeavyGravityCompensation_RestoresBaselineGravityOnlyWhenHeavier()
    {
        // 1.4x Heavy Gravity (-13.734 vs -9.81) -> +3.924 upward acceleration
        float comp = ComputeHeavyGravityCompensation(-9.81f * 1.4f, -9.81f);
        Assert.InRange(comp, 3.92f, 3.93f);

        // Normal gravity -> 0 compensation
        Assert.Equal(0f, ComputeHeavyGravityCompensation(-9.81f, -9.81f));

        // Moon gravity (0.6x) -> 0 compensation (never pulls down)
        Assert.Equal(0f, ComputeHeavyGravityCompensation(-9.81f * 0.6f, -9.81f));
    }

    private static string ChoosePoltergeistAction(int intactCount, int brokenCount, float roll)
    {
        if (intactCount <= 0 && brokenCount <= 0) return "None";
        if (brokenCount <= 0) return "Slam";
        if (intactCount <= 0) return "Repair";
        return roll < 0.5f ? "Repair" : "Slam";
    }

    private static float ComputeMostWantedOrbValue(float baseValue, float multiplier)
    {
        float val = baseValue > 0f ? baseValue : 2000f;
        float boosted = (float)System.Math.Round((val * multiplier) / 100.0) * 100f;
        return boosted < 100f ? 100f : boosted;
    }

    [Fact]
    public void MostWantedOrbValue_DoublesAndRoundsToNearestHundred()
    {
        Assert.Equal(5000f, ComputeMostWantedOrbValue(2500f, 2.0f));
        Assert.Equal(4400f, ComputeMostWantedOrbValue(2220f, 2.0f));
        Assert.Equal(4000f, ComputeMostWantedOrbValue(0f, 2.0f));
    }

    [Fact]
    public void PoltergeistAction_BalancesRepairAndSlam()
    {
        Assert.Equal("None", ChoosePoltergeistAction(0, 0, 0.2f));
        Assert.Equal("Slam", ChoosePoltergeistAction(3, 0, 0.1f));
        Assert.Equal("Repair", ChoosePoltergeistAction(0, 2, 0.9f));
        Assert.Equal("Repair", ChoosePoltergeistAction(3, 2, 0.25f));
        Assert.Equal("Slam", ChoosePoltergeistAction(3, 2, 0.75f));
    }
}
