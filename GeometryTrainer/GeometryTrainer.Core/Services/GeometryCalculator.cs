// Import the rectangle, exercise, and settings types used by the geometry trainer.
using GeometryTrainer.Core.Models;

// Put this file’s types in the GeometryTrainer.Core.Services namespace.
namespace GeometryTrainer.Core.Services;

/// <summary>Reusable C# geometry formulas, independent of Avalonia.</summary>
public static class GeometryCalculator
{
    // Add the two side lengths and double their sum to get the perimeter.
    public static long CalculatePerimeter(RectangleShape rectangle)
    {
        // Call `ThrowIfNull` with `rectangle`.
        ArgumentNullException.ThrowIfNull(rectangle);
        // Cast before adding to avoid overflowing a 32-bit integer.
        return 2L * ((long)rectangle.Width + rectangle.Height);
    }

    // Multiply the width by the height to get the area in square units.
    public static long CalculateArea(RectangleShape rectangle)
    {
        // Call `ThrowIfNull` with `rectangle`.
        ArgumentNullException.ThrowIfNull(rectangle);
        // Return `(long)rectangle.Width` multiplied by `rectangle.Height`.
        return (long)rectangle.Width * rectangle.Height;
    }
}
