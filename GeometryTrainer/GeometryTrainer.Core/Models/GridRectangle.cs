// Put this file’s types in the GeometryTrainer.Core.Models namespace.
namespace GeometryTrainer.Core.Models;

// Define the named rectangle corner choices including top left, top right, bottom right, bottom left.
public enum RectangleCorner { TopLeft, TopRight, BottomRight, BottomLeft }
// Define the named rectangle side choices including left, top, right, bottom.
public enum RectangleSide { Left, Top, Right, Bottom }

// Represent a rectangle’s position and size in grid cells.
public readonly record struct GridRectangle(int Left, int Top, int Width, int Height)
{
    // Expose `Left` plus `Width` through `Right`.
    public int Right => Left + Width;
    // Expose `Top` plus `Height` through `Bottom`.
    public int Bottom => Top + Height;

    // Check whether the rectangle stays inside the grid and has positive dimensions.
    public bool Fits(int gridSize) =>
        // Check whether `Width` is greater than `0` and `Height` is greater than `0` and `Left` is at least `0` and `Top` is
        // at least `0` and `Left` is at most `gridSize` minus `Width` and `Top` is at most `gridSize` minus `Height`.
        Width > 0 && Height > 0 && Left >= 0 && Top >= 0
        // Also require that `Left` is at most `gridSize` minus `Width`.
        && Left <= gridSize - Width && Top <= gridSize - Height;

    // Place the rectangle near the grid’s center using whole-cell coordinates.
    public static GridRectangle Centered(int width, int height, int size) =>
        // Create value of the expected type.
        new((size - width) / 2, (size - height) / 2, width, height);

    // The corner across from the pointer stays fixed. Crossing it stops at one cell.
    public GridRectangle ResizeCorner(RectangleCorner corner, int x, int y, int gridSize, bool keepSquare = false)
    {
        // Reject the input if `Fits` returns false.
        if (!Fits(gridSize)) throw new ArgumentOutOfRangeException(nameof(gridSize));
        // Keep `corner is RectangleCorner.TopLeft or RectangleCorner.BottomLeft` in `movesLeft`.
        var movesLeft = corner is RectangleCorner.TopLeft or RectangleCorner.BottomLeft;
        // Keep `corner is RectangleCorner.TopLeft or RectangleCorner.TopRight` in `movesTop`.
        var movesTop = corner is RectangleCorner.TopLeft or RectangleCorner.TopRight;
        // Keep the result of calling `Clamp` with `x`, `0`, `Right - 1` or `Left` based on the condition in `left`.
        int left = movesLeft ? Math.Clamp(x, 0, Right - 1) : Left;
        // Keep the result of calling `Clamp` with `y`, `0`, `Bottom - 1` or `Top` based on the condition in `top`.
        int top = movesTop ? Math.Clamp(y, 0, Bottom - 1) : Top;
        // Keep `Right` or the result of calling `Clamp` with `x`, `Left + 1`, `gridSize` based on the condition in `right`.
        int right = movesLeft ? Right : Math.Clamp(x, Left + 1, gridSize);
        // Keep `Bottom` or the result of calling `Clamp` with `y`, `Top + 1`, `gridSize` based on the condition in `bottom`.
        int bottom = movesTop ? Bottom : Math.Clamp(y, Top + 1, gridSize);
        // Run this branch if `keepSquare` is true.
        if (keepSquare)
        {
            // Keep the result of calling `Min` with `movesLeft ? Right : gridSize - Left`,
            // `movesTop ? Bottom : gridSize - Top` in `maximum`.
            int maximum = Math.Min(movesLeft ? Right : gridSize - Left, movesTop ? Bottom : gridSize - Top);
            // Keep the result of calling `Min` with `maximum`, `(right - left + bottom - top + 1) / 2` in `side`.
            int side = Math.Min(maximum, (right - left + bottom - top + 1) / 2);
            // Return a new value of the expected type.
            return new(movesLeft ? Right - side : Left, movesTop ? Bottom - side : Top, side, side);
        }
        // Return a new value of the expected type.
        return new(left, top, right - left, bottom - top);
    }

    // Only the selected edge moves for a rectangle. A square keeps equal sides.
    public GridRectangle ResizeSide(RectangleSide side, int position, int gridSize, bool keepSquare = false)
    {
        // Reject the input if `Fits` returns false.
        if (!Fits(gridSize)) throw new ArgumentOutOfRangeException(nameof(gridSize));
        // Keep the value chosen for `side` in `resized`.
        var resized = side switch
        {
            // For `RectangleSide.Left`, use `this with { Left = Math.Clamp(position, 0, Right - 1) }`.
            RectangleSide.Left => this with { Left = Math.Clamp(position, 0, Right - 1) },
            // For `RectangleSide.Top`, use `this with { Top = Math.Clamp(position, 0, Bottom - 1) }`.
            RectangleSide.Top => this with { Top = Math.Clamp(position, 0, Bottom - 1) },
            // For `RectangleSide.Right`, use `this with { Width = Math.Clamp(position, Left + 1, gridSize) - Left }`.
            RectangleSide.Right => this with { Width = Math.Clamp(position, Left + 1, gridSize) - Left },
            // For `RectangleSide.Bottom`, use `this with { Height = Math.Clamp(position, Top + 1, gridSize) - Top }`.
            RectangleSide.Bottom => this with { Height = Math.Clamp(position, Top + 1, gridSize) - Top },
            // For the remaining cases, throw a new `ArgumentOutOfRangeException` to report the invalid case.
            _ => throw new ArgumentOutOfRangeException(nameof(side))
        };
        // Run this branch if `side` equals `RectangleSide.Left`.
        if (side == RectangleSide.Left) resized = resized with { Width = Right - resized.Left };
        // Run this branch if `side` equals `RectangleSide.Top`.
        if (side == RectangleSide.Top) resized = resized with { Height = Bottom - resized.Top };
        // If `keepSquare` is false, return `resized`.
        if (!keepSquare) return resized;

        // If `side` matches `RectangleSide.Left or RectangleSide.Right`, return
        // `resized with { Height = resized.Width, Top = Math.Min(Top, gridSize - resiz…`.
        if (side is RectangleSide.Left or RectangleSide.Right)
            // Return `resized with { Height = resized.Width, Top = Math.Min(Top, gridSize - resiz…`.
            return resized with { Height = resized.Width, Top = Math.Min(Top, gridSize - resized.Width) };
        // Return `resized with { Width = resized.Height, Left = Math.Min(Left, gridSize - res…`.
        return resized with { Width = resized.Height, Left = Math.Min(Left, gridSize - resized.Height) };
    }
}
