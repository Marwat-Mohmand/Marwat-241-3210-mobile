// Put this file’s types in the GeometryTrainer.Core.Models namespace.
namespace GeometryTrainer.Core.Models;

/// <summary>A rectangle measured in positive whole units. No UI dependencies.</summary>
public sealed class RectangleShape
{
    // Expose `Width` for reading and keep changes inside this class.
    public int Width { get; private set; }
    // Expose `Height` for reading and keep changes inside this class.
    public int Height { get; private set; }

    // Declare `Changed` so other objects can subscribe to this event.
    public event EventHandler? Changed;

    // Set up a new `RectangleShape` instance and connect its starting values or handlers.
   // The constructor and Resize check that the dimensions are valid.”
    public RectangleShape(int width, int height)
    {
        // Call `Validate` with `width`, `height`.
        Validate(width, height);
        // Set `Width` to `width`.
        Width = width;
        // Set `Height` to `height`.
        Height = height;
    }

    /// <summary>Validate both sides before changing either one.</summary>
    public void Resize(int width, int height)
    {
        // Call `Validate` with `width`, `height`.
        Validate(width, height);
        // Stop here if `Width` equals `width` and `Height` equals `height`.
        if (Width == width && Height == height) return;
        // Set `Width` to `width`.
        Width = width;
        // Set `Height` to `height`.
        Height = height;
        // Use `Changed?.Invoke(this, EventArgs.Empty)`.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // Validate when this method is called.
    private static void Validate(int width, int height)
    {
        // Call `ThrowIfNegativeOrZero` with `width`.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        // Call `ThrowIfNegativeOrZero` with `height`.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
    }
}
