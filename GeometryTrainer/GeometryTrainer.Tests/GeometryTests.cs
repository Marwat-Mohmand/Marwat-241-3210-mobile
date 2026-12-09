// Import the rectangle, exercise, and settings types used by the geometry trainer.
using GeometryTrainer.Core.Models;
// Import geometry calculations and the services that manage exercises or save state.
using GeometryTrainer.Core.Services;

// Put this file’s types in the GeometryTrainer.Tests namespace.
namespace GeometryTrainer.Tests;

// Collect the automated checks for geometry.
public sealed class GeometryTests
{
    // Tell xUnit to run this test separately for each set of inputs.
    [Theory]
    // Run the theory with `6`, `4`, `20`, `24`.
    [InlineData(6, 4, 20, 24)]
    // Run the theory with `4`, `4`, `16`, `16`.
    [InlineData(4, 4, 16, 16)]
    // Run the theory with `1`, `1`, `4`, `1`.
    [InlineData(1, 1, 4, 1)]
    // Run the theory with `12`, `12`, `48`, `144`.
    [InlineData(12, 12, 48, 144)]
    // Run the theory with `8`, `3`, `22`, `24`.
    [InlineData(8, 3, 22, 24)]
    // Verify that formulas return expected results.
    public void FormulasReturnExpectedResults(int width, int height, long perimeter, long area)
    {
        // Keep a new `RectangleShape` using `width`, `height` in `rectangle`.
        var rectangle = new RectangleShape(width, height);
        // Check that the result of calling `CalculatePerimeter` with `rectangle` equals the expected `perimeter`.
        Assert.Equal(perimeter, GeometryCalculator.CalculatePerimeter(rectangle));
        // Check that the result of calling `CalculateArea` with `rectangle` equals the expected `area`.
        Assert.Equal(area, GeometryCalculator.CalculateArea(rectangle));
    }

    // Tell xUnit to run this test separately for each set of inputs.
    [Theory]
    // Run the theory with `0`, `4`.
    [InlineData(0, 4)] [InlineData(6, 0)] [InlineData(-1, 4)] [InlineData(6, -2)]
    // Verify that constructor rejects nonpositive sides.
    public void ConstructorRejectsNonpositiveSides(int width, int height) =>
        // Verify that the callback throws the expected exception.
        Assert.Throws<ArgumentOutOfRangeException>(() => new RectangleShape(width, height));

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that invalid resize does not partially change the rectangle.
    public void InvalidResizeDoesNotPartiallyChangeTheRectangle()
    {
        // Keep a new `RectangleShape` using `6`, `4` in `rectangle`.
        var rectangle = new RectangleShape(6, 4);
        // Verify that the callback throws the expected exception.
        Assert.Throws<ArgumentOutOfRangeException>(() => rectangle.Resize(8, 0));
        // Check that `rectangle.Width` equals the expected `6`.
        Assert.Equal(6, rectangle.Width); Assert.Equal(4, rectangle.Height);
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that resize notifies once and updates both formulas.
    public void ResizeNotifiesOnceAndUpdatesBothFormulas()
    {
        // Keep a new `RectangleShape` using `6`, `4` in `rectangle`.
        var rectangle = new RectangleShape(6, 4);
        // Keep `0` in `notifications`.
        var notifications = 0;
        // Register a callback for `rectangle.Changed` that runs when the event is raised.
        rectangle.Changed += (_, _) => notifications++;
        // Call `Resize` with `8`, `3`.
        rectangle.Resize(8, 3); rectangle.Resize(8, 3);
        // Check that `notifications` equals the expected `1`.
        Assert.Equal(1, notifications);
        // Check that the result of calling `CalculatePerimeter` with `rectangle` equals the expected `22`.
        Assert.Equal(22, GeometryCalculator.CalculatePerimeter(rectangle));
        // Check that the result of calling `CalculateArea` with `rectangle` equals the expected `24`.
        Assert.Equal(24, GeometryCalculator.CalculateArea(rectangle));
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that swapping sides preserves perimeter and area.
    public void SwappingSidesPreservesPerimeterAndArea()
    {
        // Keep a new `RectangleShape` using `12`, `3` in `first`.
        var first = new RectangleShape(12, 3);
        // Keep a new `RectangleShape` using `3`, `12` in `second`.
        var second = new RectangleShape(3, 12);
        // Check that the result of calling `CalculatePerimeter` with `second` equals the expected the result of calling
        // `CalculatePerimeter` with `first`.
        Assert.Equal(GeometryCalculator.CalculatePerimeter(first), GeometryCalculator.CalculatePerimeter(second));
        // Check that the result of calling `CalculateArea` with `second` equals the expected the result of calling
        // `CalculateArea` with `first`.
        Assert.Equal(GeometryCalculator.CalculateArea(first), GeometryCalculator.CalculateArea(second));
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that large integer sides do not overflow.
    public void LargeIntegerSidesDoNotOverflow()
    {
        // Keep a new `RectangleShape` using `int.MaxValue`, `int.MaxValue` in `rectangle`.
        var rectangle = new RectangleShape(int.MaxValue, int.MaxValue);
        // Check that the result of calling `CalculatePerimeter` with `rectangle` equals the expected `8_589_934_588L`.
        Assert.Equal(8_589_934_588L, GeometryCalculator.CalculatePerimeter(rectangle));
        // Check that the result of calling `CalculateArea` with `rectangle` equals the expected
        // `4_611_686_014_132_420_609L`.
        Assert.Equal(4_611_686_014_132_420_609L, GeometryCalculator.CalculateArea(rectangle));
    }

    // Tell xUnit to run this test once.
    [Fact]
    // Verify that calculations reject null.
    public void CalculationsRejectNull()
    {
        // Verify that the callback throws the expected exception.
        Assert.Throws<ArgumentNullException>(() => GeometryCalculator.CalculatePerimeter(null!));
        // Verify that the callback throws the expected exception.
        Assert.Throws<ArgumentNullException>(() => GeometryCalculator.CalculateArea(null!));
    }
}
