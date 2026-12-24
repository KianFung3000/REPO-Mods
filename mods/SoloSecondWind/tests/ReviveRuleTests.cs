using System;
using Xunit;

namespace SoloSecondWind.Tests;

public class ReviveRuleTests
{
    private static bool ShouldBlockGameOver(bool enabled, bool isHost, bool inLevel, int playerCount)
    {
        return enabled && isHost && inLevel && playerCount <= 1;
    }

    private static int ComputeFullMaxHpHealDelta(int currentHp, int maxHp)
    {
        int clampedMax = Math.Max(1, maxHp);
        return Math.Max(0, clampedMax - currentHp);
    }

    private static bool IsGroundedForRevive(float verticalVelocity, bool nativeGrounded, bool rayHitFloor, float settledSeconds)
    {
        if (Math.Abs(verticalVelocity) > 0.65f) return false;
        if (nativeGrounded || rayHitFloor) return true;
        return settledSeconds >= 3.0f;
    }

    [Theory]
    [InlineData(1, true)]   // Solo in singleplayer or solo multiplayer lobby -> active (unlimited)
    [InlineData(0, true)]   // Edge case fallback -> active
    [InlineData(2, false)]  // Friend joined -> disabled
    [InlineData(4, false)]  // Full squad -> disabled
    public void SoloGuard_OnlyBlocksGameOverWhenPlayerCountAtMostOne(int playerCount, bool expectedBlock)
    {
        Assert.Equal(expectedBlock, ShouldBlockGameOver(true, true, true, playerCount));
    }

    [Theory]
    [InlineData(1, 100, 99)]
    [InlineData(1, 160, 159)] // Upgraded max HP -> restores full 160 HP
    [InlineData(100, 100, 0)]
    public void ReviveHealth_RestoresFullMaxHp(int currentHp, int maxHp, int expectedHealDelta)
    {
        Assert.Equal(expectedHealDelta, ComputeFullMaxHpHealDelta(currentHp, maxHp));
    }

    [Theory]
    [InlineData(-4.5f, false, false, 0f, false)]  // Falling into pit -> blocked
    [InlineData(6.2f, false, true, 0f, false)]    // Flying upward out of pit -> blocked
    [InlineData(0.1f, false, true, 0f, true)]     // Landed on floor -> revives
    [InlineData(0.0f, true, false, 0f, true)]     // Native grounded -> revives
    [InlineData(0.0f, false, false, 3.1f, true)]  // Motionless on prop for 3s -> anti-softlock revives
    public void FloorCheck_PreventsMidAirAndPitRevives(
        float verticalVelocity, bool nativeGrounded, bool rayHitFloor, float settledSeconds, bool expectedCanRevive)
    {
        Assert.Equal(expectedCanRevive, IsGroundedForRevive(verticalVelocity, nativeGrounded, rayHitFloor, settledSeconds));
    }

    private static bool ShouldActivateLastManStanding(int totalPlayers, int alivePlayers, bool inPlayableLevel)
    {
        return inPlayableLevel && totalPlayers >= 2 && alivePlayers == 1;
    }

    private static int ApplyDamageReduction(int incomingDamage, float reductionFraction)
    {
        if (incomingDamage <= 0) return incomingDamage;
        float clamped = System.Math.Max(0f, System.Math.Min(0.75f, reductionFraction));
        int reduced = (int)System.Math.Round(incomingDamage * (1f - clamped));
        return System.Math.Max(1, reduced);
    }

    [Fact]
    public void LastManStanding_OnlyActivatesInMultiplayerWithOneSurvivor()
    {
        Assert.False(ShouldActivateLastManStanding(1, 1, true));
        Assert.False(ShouldActivateLastManStanding(3, 2, true));
        Assert.False(ShouldActivateLastManStanding(3, 0, true));
        Assert.False(ShouldActivateLastManStanding(3, 1, false));
        Assert.True(ShouldActivateLastManStanding(2, 1, true));
        Assert.True(ShouldActivateLastManStanding(4, 1, true));
    }

    [Fact]
    public void LastManDamageReduction_ReducesAndFloorsAtOne()
    {
        Assert.Equal(65, ApplyDamageReduction(100, 0.35f));
        Assert.Equal(1, ApplyDamageReduction(1, 0.75f));
        Assert.Equal(0, ApplyDamageReduction(0, 0.35f));
    }
}
