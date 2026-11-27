namespace GeometryTrainer.Core.Models;

public enum RectangleCorner { TopLeft, TopRight, BottomRight, BottomLeft }
public enum RectangleSide { Left, Top, Right, Bottom }

public readonly record struct GridRectangle(int Left, int Top, int Width, int Height)
{
    public int Right => Left + Width;
    public int Bottom => Top + Height;

    public bool Fits(int gridSize) =>
        Width > 0 && Height > 0 && Left >= 0 && Top >= 0
        && Left <= gridSize - Width && Top <= gridSize - Height;

    public static GridRectangle Centered(int width, int height, int size) =>
        new((size - width) / 2, (size - height) / 2, width, height);

    // The corner across from the pointer stays fixed. Crossing it stops at one cell.
    public GridRectangle ResizeCorner(RectangleCorner corner, int x, int y, int gridSize, bool keepSquare = false)
    {
        if (!Fits(gridSize)) throw new ArgumentOutOfRangeException(nameof(gridSize));
        var movesLeft = corner is RectangleCorner.TopLeft or RectangleCorner.BottomLeft;
        var movesTop = corner is RectangleCorner.TopLeft or RectangleCorner.TopRight;
        int left = movesLeft ? Math.Clamp(x, 0, Right - 1) : Left;
        int top = movesTop ? Math.Clamp(y, 0, Bottom - 1) : Top;
        int right = movesLeft ? Right : Math.Clamp(x, Left + 1, gridSize);
        int bottom = movesTop ? Bottom : Math.Clamp(y, Top + 1, gridSize);
        if (keepSquare)
        {
            int maximum = Math.Min(movesLeft ? Right : gridSize - Left, movesTop ? Bottom : gridSize - Top);
            int side = Math.Min(maximum, (right - left + bottom - top + 1) / 2);
            return new(movesLeft ? Right - side : Left, movesTop ? Bottom - side : Top, side, side);
        }
        return new(left, top, right - left, bottom - top);
    }

    // Only the selected edge moves for a rectangle. A square keeps equal sides.
    public GridRectangle ResizeSide(RectangleSide side, int position, int gridSize, bool keepSquare = false)
    {
        if (!Fits(gridSize)) throw new ArgumentOutOfRangeException(nameof(gridSize));
        var resized = side switch
        {
            RectangleSide.Left => this with { Left = Math.Clamp(position, 0, Right - 1) },
            RectangleSide.Top => this with { Top = Math.Clamp(position, 0, Bottom - 1) },
            RectangleSide.Right => this with { Width = Math.Clamp(position, Left + 1, gridSize) - Left },
            RectangleSide.Bottom => this with { Height = Math.Clamp(position, Top + 1, gridSize) - Top },
            _ => throw new ArgumentOutOfRangeException(nameof(side))
        };
        if (side == RectangleSide.Left) resized = resized with { Width = Right - resized.Left };
        if (side == RectangleSide.Top) resized = resized with { Height = Bottom - resized.Top };
        if (!keepSquare) return resized;

        if (side is RectangleSide.Left or RectangleSide.Right)
            return resized with { Height = resized.Width, Top = Math.Min(Top, gridSize - resized.Width) };
        return resized with { Width = resized.Height, Left = Math.Min(Left, gridSize - resized.Height) };
    }
}
