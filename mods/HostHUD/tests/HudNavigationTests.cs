using Xunit;

namespace HostHUD.Tests;

public class HudNavigationTests
{
    private static int WrapPage(int index, int total)
    {
        if (total <= 0) return 0;
        int m = index % total;
        return m < 0 ? m + total : m;
    }

    private static string BuildPageDots(int currentPage, int totalPages)
    {
        var chars = new char[totalPages];
        for (int i = 0; i < totalPages; i++)
        {
            chars[i] = i == currentPage ? '●' : '○';
        }
        return new string(chars);
    }

    [Theory]
    [InlineData(0, 6, 0)]
    [InlineData(5, 6, 5)]
    [InlineData(6, 6, 0)]
    [InlineData(-1, 6, 5)]
    [InlineData(-7, 6, 5)]
    public void WrapPage_CyclesCleanlyForwardAndBackward(int index, int total, int expected)
    {
        Assert.Equal(expected, WrapPage(index, total));
    }

    [Fact]
    public void PageDots_HighlightCurrentPageOnly()
    {
        Assert.Equal("●○○○○○", BuildPageDots(0, 6));
        Assert.Equal("○○○●○○", BuildPageDots(3, 6));
        Assert.Equal("○○○○○●", BuildPageDots(5, 6));
    }
}
