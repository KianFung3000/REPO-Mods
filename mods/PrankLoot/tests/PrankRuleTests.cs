using System;
using Xunit;

namespace PrankLoot.Tests;

public class PrankRuleTests
{
    private static int ChoosePrankCount(int valuableCount, int minConfig, int maxConfig, float roll01)
    {
        if (valuableCount <= 1) return 0;

        int safeMin = Math.Max(0, minConfig);
        int safeMax = Math.Max(safeMin, maxConfig);
        int halfCap = valuableCount / 2;
        int upper = Math.Min(safeMax, halfCap);
        int lower = Math.Min(safeMin, upper);

        if (upper <= 0) return 0;
        if (lower >= upper) return upper;

        int span = upper - lower + 1;
        int offset = Math.Min(span - 1, (int)(Math.Max(0f, Math.Min(0.9999f, roll01)) * span));
        return lower + offset;
    }

    [Fact]
    public void ChoosePrankCount_RespectsHalfMapCapAndRange()
    {
        // 0 or 1 valuable -> never prank
        Assert.Equal(0, ChoosePrankCount(0, 1, 2, 0.5f));
        Assert.Equal(0, ChoosePrankCount(1, 1, 2, 0.5f));

        // 2 valuables -> always picks 1 (never both!)
        Assert.Equal(1, ChoosePrankCount(2, 1, 2, 0.0f));
        Assert.Equal(1, ChoosePrankCount(2, 1, 2, 0.99f));

        // 10 valuables with [1, 2] -> picks 1 on low roll, 2 on high roll
        Assert.Equal(1, ChoosePrankCount(10, 1, 2, 0.1f));
        Assert.Equal(2, ChoosePrankCount(10, 1, 2, 0.9f));

        // Disabled via 0..0
        Assert.Equal(0, ChoosePrankCount(10, 0, 0, 0.5f));
    }

    private static int CountEnabledPranks(bool bonk, bool lead, bool runaway, bool spin, bool delayed, bool gun)
    {
        int n = 0;
        if (bonk) n++;
        if (lead) n++;
        if (runaway) n++;
        if (spin) n++;
        if (delayed) n++;
        if (gun) n++;
        return n;
    }

    [Fact]
    public void EnabledPrankPool_RespectsIndividualToggles()
    {
        Assert.Equal(6, CountEnabledPranks(true, true, true, true, true, true));
        Assert.Equal(0, CountEnabledPranks(false, false, false, false, false, false));
        Assert.Equal(3, CountEnabledPranks(true, false, true, false, false, true));
    }
}
