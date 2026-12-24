using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SquadBoard.Tests;

public class BadgeLogicTests
{
    private static string FormatBadges(List<string> earned)
    {
        if (earned.Count == 0) return "";
        if (earned.Contains("HardCarry")) return "[HARD CARRY]";
        return string.Join(" ", earned.Select(b => $"[{b}]"));
    }

    private record MockPlayer(
        string Id,
        int Steps,
        float DeadSec,
        int Kills,
        int Deaths,
        int Assists,
        int Saves = 0,
        int TeamHpHealed = 0,
        int LootDelivered = 0,
        int MoneyBroken = 0,
        int DamageTaken = 0)
    {
        public int MedicScore => Saves * 50 + TeamHpHealed;
    }

    private static Dictionary<string, List<string>> ComputeShameBadges(List<MockPlayer> players)
    {
        var map = new Dictionary<string, List<string>>();
        if (players.Count < 2) return map;
        foreach (var p in players) map[p.Id] = new List<string>();

        int topSteps = players.Max(p => p.Steps);
        if (topSteps >= 100)
        {
            int minSteps = players.Min(p => p.Steps);
            if (minSteps < topSteps * 0.5f)
            {
                foreach (var p in players.Where(x => x.Steps == minSteps))
                    map[p.Id].Add("CardioFraud");
            }
        }

        float maxDead = players.Max(p => p.DeadSec);
        if (maxDead >= 20f)
        {
            var topSpec = players.OrderByDescending(p => p.DeadSec).First();
            map[topSpec.Id].Add("ProSpectator");
        }

        if (players.Any(p => p.Kills > 0))
        {
            foreach (var p in players.Where(x => x.Kills == 0 && x.Assists == 0))
                map[p.Id].Add("Pacifist");
        }

        foreach (var p in players.Where(x => x.MoneyBroken >= 4200))
            map[p.Id].Add("Butterfingers");

        if (players.Max(p => p.DamageTaken) >= 80)
        {
            var topVictim = players.OrderByDescending(p => p.DamageTaken).First();
            map[topVictim.Id].Add("PunchingBag");
        }

        return map;
    }

    private static Dictionary<string, List<string>> ComputeExtendedSkillBadges(List<MockPlayer> players)
    {
        var map = players.ToDictionary(p => p.Id, _ => new List<string>());
        var topMedic = players.OrderByDescending(p => p.MedicScore).FirstOrDefault();
        var topLoot = players.OrderByDescending(p => p.LootDelivered).FirstOrDefault();
        var topAssists = players.OrderByDescending(p => p.Assists).FirstOrDefault();

        if (topMedic != null && (topMedic.Saves >= 1 || topMedic.TeamHpHealed >= 20))
            map[topMedic.Id].Add("FieldMedic");
        if (topLoot != null && topLoot.LootDelivered >= 500)
            map[topLoot.Id].Add("LootKing");
        if (topAssists != null && topAssists.Assists >= 2)
            map[topAssists.Id].Add("Wingman");
        if (players.Count >= 2 && players.Any(p => p.Deaths > 0))
        {
            foreach (var s in players.Where(p => p.Deaths == 0))
                map[s.Id].Add("Immortal");
        }

        return map;
    }

    [Fact]
    public void TwoBadges_StackTogether()
    {
        var earned = new List<string> { "Step King", "MVP" };
        Assert.Equal("[Step King] [MVP]", FormatBadges(earned));
    }

    [Fact]
    public void ThreeOrMoreBadges_PromotesToHardCarrySweep()
    {
        var earned = new List<string> { "Step King", "MVP", "Sprinter" };
        if (earned.Count >= 3) earned.Add("HardCarry");
        Assert.Equal("[HARD CARRY]", FormatBadges(earned));
        Assert.Equal(4, earned.Count);
    }

    [Fact]
    public void ShameBadges_NeverTriggerInSolo()
    {
        var solo = new List<MockPlayer> { new("p1", 10, 45f, 0, 1, 0, MoneyBroken: 5000, DamageTaken: 200) };
        var result = ComputeShameBadges(solo);
        Assert.Empty(result);
    }

    [Fact]
    public void ShameBadges_AwardAllFiveInCoop()
    {
        var coop = new List<MockPlayer>
        {
            new("p1", 1200, 0f, 5, 0, 1, MoneyBroken: 200, DamageTaken: 30),
            new("p2", 400, 35f, 0, 2, 0, MoneyBroken: 4200, DamageTaken: 140)
        };
        var result = ComputeShameBadges(coop);

        Assert.Empty(result["p1"]);
        Assert.Contains("CardioFraud", result["p2"]);
        Assert.Contains("ProSpectator", result["p2"]);
        Assert.Contains("Pacifist", result["p2"]);
        Assert.Contains("Butterfingers", result["p2"]);
        Assert.Contains("PunchingBag", result["p2"]);
    }

    [Fact]
    public void ExtendedSkillBadges_AwardMedicLootWingmanAndImmortal()
    {
        var coop = new List<MockPlayer>
        {
            new("p1", 1500, 0f, 3, 0, 3, Saves: 1, TeamHpHealed: 30, LootDelivered: 12000),
            new("p2", 1400, 20f, 4, 1, 1, Saves: 0, TeamHpHealed: 0, LootDelivered: 4500)
        };
        var result = ComputeExtendedSkillBadges(coop);

        Assert.Contains("FieldMedic", result["p1"]);
        Assert.Contains("LootKing", result["p1"]);
        Assert.Contains("Wingman", result["p1"]);
        Assert.Contains("Immortal", result["p1"]);
        Assert.Empty(result["p2"]);
    }

    [Fact]
    public void Butterfingers_HasNoPlayerLimit_AndShameBadgesNeverCountForMvpOrSkillTotals()
    {
        var squad = new List<MockPlayer>
        {
            new("p1", 1000, 0f, 3, 0, 0, MoneyBroken: 4200, DamageTaken: 20),
            new("p2", 1000, 0f, 1, 0, 1, MoneyBroken: 5000, DamageTaken: 30),
            new("p3", 1000, 0f, 0, 0, 0, MoneyBroken: 4200, DamageTaken: 95),
            new("p4", 1000, 0f, 0, 0, 0, MoneyBroken: 4199, DamageTaken: 10)
        };

        var shames = ComputeShameBadges(squad);
        var skills = ComputeExtendedSkillBadges(squad);

        // All 3 players who broke >= $4,200 earn Butterfingers; $4,199 does not
        Assert.Contains("Butterfingers", shames["p1"]);
        Assert.Contains("Butterfingers", shames["p2"]);
        Assert.Contains("Butterfingers", shames["p3"]);
        Assert.DoesNotContain("Butterfingers", shames["p4"]);

        // Shame badges never enter skill/MVP badge lists
        Assert.DoesNotContain("Butterfingers", skills["p1"]);
        Assert.DoesNotContain("PunchingBag", skills["p3"]);
        Assert.Empty(skills["p3"]);
    }

    [Fact]
    public void RivalryStreak_IncrementsAndBreaksCleanly()
    {
        string holder = "";
        int streak = 0;
        bool streakBroken = false;

        void OnWinner(string winner)
        {
            if (holder == winner)
            {
                streak++;
                streakBroken = false;
            }
            else
            {
                streakBroken = streak >= 2 && !string.IsNullOrEmpty(holder);
                holder = winner;
                streak = 1;
            }
        }

        OnWinner("A");
        Assert.Equal(1, streak);
        Assert.False(streakBroken);

        OnWinner("A");
        Assert.Equal(2, streak);
        Assert.False(streakBroken);

        OnWinner("B");
        Assert.Equal(1, streak);
        Assert.Equal("B", holder);
        Assert.True(streakBroken);
    }

    [Fact]
    public void BestSingleLevelSteps_TracksMaximumAcrossLevels()
    {
        int best = 0;
        foreach (int levelSteps in new[] { 950, 2450, 1800, 3100, 1200 })
            best = Math.Max(best, levelSteps);

        Assert.Equal(3100, best);
    }

    private static int ComputeOverchargedSurplus(int haulGoal, int haulCurrent, float thresholdPct, float bonusPct)
    {
        int baseSurplus = Math.Max(0, haulCurrent - haulGoal);
        if (haulGoal <= 0 || baseSurplus <= 0) return baseSurplus;
        int minRequired = (int)Math.Ceiling(haulGoal * (thresholdPct / 100.0));
        if (haulCurrent < minRequired) return baseSurplus;
        int bonus = Math.Max(100, (int)Math.Round(baseSurplus * (bonusPct / 100.0)));
        return baseSurplus + bonus;
    }

    [Fact]
    public void ExtractionOvercharge_TriggersAt150PercentAndAdds20PercentSurplus()
    {
        // Goal $10,000, Haul $14,900 (149%) -> normal surplus $4,900
        Assert.Equal(4900, ComputeOverchargedSurplus(10000, 14900, 150f, 20f));

        // Goal $10,000, Haul $15,000 (150%) -> surplus $5,000 + 20% ($1,000) = $6,000
        Assert.Equal(6000, ComputeOverchargedSurplus(10000, 15000, 150f, 20f));

        // Goal $10,000, Haul $20,000 (200%) -> surplus $10,000 + 20% ($2,000) = $12,000
        Assert.Equal(12000, ComputeOverchargedSurplus(10000, 20000, 150f, 20f));
    }
}
