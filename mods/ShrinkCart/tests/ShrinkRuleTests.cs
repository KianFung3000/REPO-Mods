using System;
using Xunit;

namespace ShrinkCart.Tests;

public class ShrinkRuleTests
{
    private static bool IsExcludedByName(string? name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        return name.IndexOf("Laser", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("Cannon", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool ShouldBeShrunk(bool enabled, bool isGrabbed, bool restoreWhenGrabbed, float now, float lastSeenInCart, float grace = 0.45f)
    {
        if (!enabled) return false;
        if (restoreWhenGrabbed && isGrabbed) return false;
        return (now - lastSeenInCart) <= grace;
    }

    [Theory]
    [InlineData("Item Gun Laser(Clone)", true)]
    [InlineData("Item Gun Hand Cannon(Clone)", true)]
    [InlineData("Valuable Diamond Ring(Clone)", false)]
    [InlineData("Item Health Pack Medium(Clone)", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ExcludedNames_SkipsLasersAndCannonsSafely(string? objName, bool expectedExcluded)
    {
        Assert.Equal(expectedExcluded, IsExcludedByName(objName));
    }

    [Fact]
    public void MultiCartGraceWindow_StaysShrunkInsideGraceAndRestoresOutside()
    {
        // Seen 0.2s ago in Cart B -> stays shrunk even when Cart A refreshes
        Assert.True(ShouldBeShrunk(true, false, false, now: 10.2f, lastSeenInCart: 10.0f));

        // Taken out of all carts for 0.6s -> restores to original scale
        Assert.False(ShouldBeShrunk(true, false, false, now: 10.6f, lastSeenInCart: 10.0f));

        // Disabled -> immediately begins restoring
        Assert.False(ShouldBeShrunk(false, false, false, now: 10.1f, lastSeenInCart: 10.0f));

        // RestoreWhenGrabbed = true while held -> restores immediately
        Assert.False(ShouldBeShrunk(true, isGrabbed: true, restoreWhenGrabbed: true, now: 10.1f, lastSeenInCart: 10.0f));
    }

    private static float ComputeSprintCartTargetSpeed(float playerHorizSpeed, float cartHorizSpeed, float catchupMultiplier, float maxCap)
    {
        if (cartHorizSpeed < 3.5f) return 5.0f;
        float desired = playerHorizSpeed * catchupMultiplier;
        if (desired <= 5.0f) return 5.0f;
        return Math.Min(desired, Math.Max(5.0f, maxCap));
    }

    [Fact]
    public void CartSprintSync_MatchesSprinterSpeedAndRespectsSafetyCap()
    {
        // Cart blocked against a wall (low cart speed) -> no boost
        Assert.Equal(5.0f, ComputeSprintCartTargetSpeed(playerHorizSpeed: 9.0f, cartHorizSpeed: 1.5f, 1.08f, 14.0f));

        // Slow walking -> stays at vanilla 5.0 cap
        Assert.Equal(5.0f, ComputeSprintCartTargetSpeed(playerHorizSpeed: 4.0f, cartHorizSpeed: 4.0f, 1.08f, 14.0f));

        // Sprinting at 9.0 m/s -> boosts to 9.72 m/s
        float boosted = ComputeSprintCartTargetSpeed(playerHorizSpeed: 9.0f, cartHorizSpeed: 5.0f, 1.08f, 14.0f);
        Assert.InRange(boosted, 9.71f, 9.73f);

        // Extreme Sprint Speed stack (20 m/s) -> safely clamped to maxCap (14.0 m/s)
        Assert.Equal(14.0f, ComputeSprintCartTargetSpeed(playerHorizSpeed: 20.0f, cartHorizSpeed: 5.0f, 1.08f, 14.0f));
    }
}
