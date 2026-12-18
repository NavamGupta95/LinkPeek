using LinkPeek.Core.Placement;
using Xunit;

namespace LinkPeek.Core.Tests;

public sealed class WindowPlacementCalculatorTests
{
    private static readonly RectD PrimaryWorkArea = new(0, 0, 1920, 1040);

    [Fact]
    public void ComputeNearCursor_PlacesNearCursor_WhenSpaceAvailable()
    {
        RectD result = WindowPlacementCalculator.ComputeNearCursor(400, 300, 900, 650, PrimaryWorkArea);

        Assert.Equal(416, result.Left);
        Assert.Equal(316, result.Top);
        Assert.Equal(900, result.Width);
        Assert.Equal(650, result.Height);
    }

    [Fact]
    public void ComputeNearCursor_ClampsToBottomRightEdge_NeverCropped()
    {
        RectD result = WindowPlacementCalculator.ComputeNearCursor(1850, 1000, 900, 650, PrimaryWorkArea);

        Assert.Equal(1020, result.Left);
        Assert.Equal(390, result.Top);
        Assert.True(result.Right <= PrimaryWorkArea.Right);
        Assert.True(result.Bottom <= PrimaryWorkArea.Bottom);
    }

    [Fact]
    public void ComputeNearCursor_ClampsOnSecondaryMonitorWithNegativeCoordinates()
    {
        RectD leftMonitor = new(-1920, 0, 1920, 1040);

        RectD result = WindowPlacementCalculator.ComputeNearCursor(-100, 900, 900, 650, leftMonitor);

        Assert.True(result.Left >= leftMonitor.Left);
        Assert.True(result.Right <= leftMonitor.Right);
        Assert.True(result.Top >= leftMonitor.Top);
        Assert.True(result.Bottom <= leftMonitor.Bottom);
    }

    [Fact]
    public void ComputeNearCursor_ShrinksOversizedWindowToFitWorkArea()
    {
        RectD smallWorkArea = new(0, 0, 800, 600);

        RectD result = WindowPlacementCalculator.ComputeNearCursor(100, 100, 1200, 900, smallWorkArea);

        Assert.Equal(800, result.Width);
        Assert.Equal(600, result.Height);
        Assert.Equal(0, result.Left);
        Assert.Equal(0, result.Top);
    }
}
