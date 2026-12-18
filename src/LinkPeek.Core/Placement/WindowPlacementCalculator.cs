namespace LinkPeek.Core.Placement;

/// <summary>
/// Represents a 2D rectangle in device-independent pixels.
/// </summary>
public readonly record struct RectD(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;
    public double Bottom => Top + Height;
}

/// <summary>
/// Computes near-cursor peek window bounds clamped to the active monitor work area.
/// </summary>
public static class WindowPlacementCalculator
{
    private const double CursorOffset = 16.0;

    /// <summary>
    /// Places a window of (<paramref name="desiredWidth"/>, <paramref name="desiredHeight"/>) near (<paramref name="cursorX"/>, <paramref name="cursorY"/>),
    /// clamping both size and position so the window is completely visible inside <paramref name="workArea"/>.
    /// </summary>
    public static RectD ComputeNearCursor(
        double cursorX,
        double cursorY,
        double desiredWidth,
        double desiredHeight,
        RectD workArea)
    {
        double width = Math.Clamp(desiredWidth, Math.Min(320.0, workArea.Width), workArea.Width);
        double height = Math.Clamp(desiredHeight, Math.Min(240.0, workArea.Height), workArea.Height);

        // Prefer placing slightly down-right of the cursor; clamp to work area edges.
        double left = cursorX + CursorOffset;
        double top = cursorY + CursorOffset;

        if (left + width > workArea.Right)
        {
            left = workArea.Right - width;
        }

        if (top + height > workArea.Bottom)
        {
            top = workArea.Bottom - height;
        }

        if (left < workArea.Left)
        {
            left = workArea.Left;
        }

        if (top < workArea.Top)
        {
            top = workArea.Top;
        }

        return new RectD(left, top, width, height);
    }
}
