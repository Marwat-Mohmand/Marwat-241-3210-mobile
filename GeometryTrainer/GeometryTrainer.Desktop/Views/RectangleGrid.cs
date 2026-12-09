// Import tools for parsing and formatting numbers and dates by culture.
using System.Globalization;
// Import Avalonia’s base application, properties, and layout types.
using Avalonia;
// Import UI controls such as windows, buttons, and text inputs.
using Avalonia.Controls;
// Import keyboard and pointer events used by the window or grid.
using Avalonia.Input;
// Import drawing, color, and typography types for the UI.
using Avalonia.Media;
// Import theme variants and styling types for the interface.
using Avalonia.Styling;
// Import the rectangle, exercise, and settings types used by the geometry trainer.
using GeometryTrainer.Core.Models;

// Put this file’s types in the GeometryTrainer.Desktop.Views namespace.
namespace GeometryTrainer.Desktop.Views;

/// <summary>Draws a real, resizable Avalonia grid. It contains no geometry formulas.</summary>
public sealed class RectangleGrid : Control
{
    // Register `Selection` with Avalonia so XAML can bind to it.
    public static readonly StyledProperty<GridRectangle> SelectionProperty =
        // Call `Register` with `nameof(Selection)`, `GridRectangle.Centered(6, 4, 12)`.
        AvaloniaProperty.Register<RectangleGrid, GridRectangle>(nameof(Selection), GridRectangle.Centered(6, 4, 12));
    // Register `GridSize` with Avalonia so XAML can bind to it.
    public static readonly StyledProperty<int> GridSizeProperty =
        // Call `Register` with `nameof(GridSize)`, `12`.
        AvaloniaProperty.Register<RectangleGrid, int>(nameof(GridSize), 12);
    // Register `ByPoints` with Avalonia so XAML can bind to it.
    public static readonly StyledProperty<bool> ByPointsProperty =
        // Call `Register` with `nameof(ByPoints)`, `true`.
        AvaloniaProperty.Register<RectangleGrid, bool>(nameof(ByPoints), true);
    // Register `KeepSquare` with Avalonia so XAML can bind to it.
    public static readonly StyledProperty<bool> KeepSquareProperty =
        // Call `Register` with `nameof(KeepSquare)`.
        AvaloniaProperty.Register<RectangleGrid, bool>(nameof(KeepSquare));
    // Register `IsDark` with Avalonia so XAML can bind to it.
    public static readonly StyledProperty<bool> IsDarkProperty =
        // Call `Register` with `nameof(IsDark)`.
        AvaloniaProperty.Register<RectangleGrid, bool>(nameof(IsDark));
    // Register `ShowAxis` with Avalonia so XAML can bind to it.
    public static readonly StyledProperty<bool> ShowAxisProperty =
        // Call `Register` with `nameof(ShowAxis)`, `true`.
        AvaloniaProperty.Register<RectangleGrid, bool>(nameof(ShowAxis), true);
    // Register `IsPreview` with Avalonia so XAML can bind to it.
    public static readonly StyledProperty<bool> IsPreviewProperty =
        // Call `Register` with `nameof(IsPreview)`.
        AvaloniaProperty.Register<RectangleGrid, bool>(nameof(IsPreview));

    // Keep a new `SolidColorBrush` in `Blue` for this class to reuse.
    private static readonly IBrush Blue = new SolidColorBrush(Color.Parse("#3478F6"));
    // Keep a new `SolidColorBrush` in `DarkBlue` for this class to reuse.
    private static readonly IBrush DarkBlue = new SolidColorBrush(Color.Parse("#79ADFF"));
    // Keep a new `SolidColorBrush` in `Ink` for this class to reuse.
    private static readonly IBrush Ink = new SolidColorBrush(Color.Parse("#536985"));
    // Keep a new `SolidColorBrush` in `DarkInk` for this class to reuse.
    private static readonly IBrush DarkInk = new SolidColorBrush(Color.Parse("#ACBDDA"));
    // Keep a new `SolidColorBrush` in `DarkSurface` for this class to reuse.
    private static readonly IBrush DarkSurface = new SolidColorBrush(Color.Parse("#151E30"));
    // Keep a new `SolidColorBrush` in `LightFill` for this class to reuse.
    private static readonly IBrush LightFill = new SolidColorBrush(Color.Parse("#E0EDFF"));
    // Keep a new `SolidColorBrush` in `DarkFill` for this class to reuse.
    private static readonly IBrush DarkFill = new SolidColorBrush(Color.Parse("#244774"));
    // Keep a new value of the expected type in `GridPen` for this class to reuse.
    private static readonly Pen GridPen = new(new SolidColorBrush(Color.Parse("#E6EAF0")), 1);
    // Keep a new value of the expected type in `DarkGridPen` for this class to reuse.
    private static readonly Pen DarkGridPen = new(new SolidColorBrush(Color.Parse("#2C3B54")), 1);
    // Keep a new value of the expected type in `FilledGridPen` for this class to reuse.
    private static readonly Pen FilledGridPen = new(new SolidColorBrush(Color.Parse("#AECFFF")), 1);
    // Keep a new value of the expected type in `DarkFilledGridPen` for this class to reuse.
    private static readonly Pen DarkFilledGridPen = new(new SolidColorBrush(Color.Parse("#3C6498")), 1);
    // Use `6.5` as the fixed value for handle radius.
    private const double HandleRadius = 6.5;
    // Keep a new value of the expected type using `StandardCursorType.TopLeftCorner` in `ResizeNwSe` for this class to
    // reuse.
    private static readonly Cursor ResizeNwSe = new(StandardCursorType.TopLeftCorner);
    // Keep a new value of the expected type using `StandardCursorType.TopRightCorner` in `ResizeNeSw` for this class to
    // reuse.
    private static readonly Cursor ResizeNeSw = new(StandardCursorType.TopRightCorner);
    // Keep a new value of the expected type using `StandardCursorType.SizeWestEast` in `ResizeHorizontal` for this class to
    // reuse.
    private static readonly Cursor ResizeHorizontal = new(StandardCursorType.SizeWestEast);
    // Keep a new value of the expected type using `StandardCursorType.SizeNorthSouth` in `ResizeVertical` for this class to
    // reuse.
    private static readonly Cursor ResizeVertical = new(StandardCursorType.SizeNorthSouth);
    // Keep track of active corner between method calls.
    private RectangleCorner? activeCorner;
    // Keep track of active side between method calls.
    private RectangleSide? activeSide;
    // Keep track of drag start between method calls.
    private GridRectangle dragStart;
    // Keep track of pointer between method calls.
    private IPointer? pointer;

    // Give other code access to `Selection` through this property.
    public GridRectangle Selection { get => GetValue(SelectionProperty); set => SetValue(SelectionProperty, value); }
    // Give other code access to `GridSize` through this property.
    public int GridSize { get => GetValue(GridSizeProperty); set => SetValue(GridSizeProperty, value); }
    // Give other code access to `ByPoints` through this property.
    public bool ByPoints { get => GetValue(ByPointsProperty); set => SetValue(ByPointsProperty, value); }
    // Give other code access to `KeepSquare` through this property.
    public bool KeepSquare { get => GetValue(KeepSquareProperty); set => SetValue(KeepSquareProperty, value); }
    // Give other code access to `IsDark` through this property.
    public bool IsDark { get => GetValue(IsDarkProperty); set => SetValue(IsDarkProperty, value); }
    // Give other code access to `ShowAxis` through this property.
    public bool ShowAxis { get => GetValue(ShowAxisProperty); set => SetValue(ShowAxisProperty, value); }
    // Give other code access to `IsPreview` through this property.
    public bool IsPreview { get => GetValue(IsPreviewProperty); set => SetValue(IsPreviewProperty, value); }
    // Declare `RectangleResized` so other objects can subscribe to this event.
    public event EventHandler<GridRectangle>? RectangleResized;

    // Set up a new `RectangleGrid` instance and connect its starting values or handlers.
    static RectangleGrid() => AffectsRender<RectangleGrid>(SelectionProperty, GridSizeProperty, ByPointsProperty,
        // Supply `IsDarkProperty` as part of the surrounding call or data.
        IsDarkProperty, ShowAxisProperty, IsPreviewProperty);

    // Set up a new `RectangleGrid` instance and connect its starting values or handlers.
    public RectangleGrid() => ActualThemeVariantChanged += (_, _) => InvalidateVisual();

    // Start a drag if the pointer presses a valid corner or side handle.
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        // Call `OnPointerPressed` with `e`.
        base.OnPointerPressed(e);
        // Move keyboard focus to the current value.
        Focus();
        // Stop here if `IsEffectivelyEnabled` is false or `pointer` is not null or
        // `e.GetCurrentPoint(this).Properties.IsLeftButtonPressed` is false or `TryGetGrid` returns false.
        if (!IsEffectivelyEnabled || pointer is not null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
            // Also match when `TryGetGrid` returns false.
            || !TryGetGrid(out var origin, out var cell))
            // Leave this method because `IsEffectivelyEnabled` is false or `pointer` is not null or
            // `e.GetCurrentPoint(this).Properties.IsLeftButtonPressed` is false or `TryGetGrid` returns false.
            return;

        // Keep the result of calling `GetPosition` with `this` in `position`.
        var position = e.GetPosition(this);
        // Run this branch if `ByPoints` is true.
        if (ByPoints) activeCorner = GetCorner(position, origin, cell);
        // Run this branch when the earlier condition is false.
        else activeSide = GetSide(position, ToPixels(origin, cell));
        // Stop here if `activeCorner` is null and `activeSide` is null.
        if (activeCorner is null && activeSide is null) return;
        // Set `dragStart` to `Selection`.
        dragStart = Selection;
        // Set `pointer` to `e.Pointer`.
        pointer = e.Pointer;
        // Call `Capture` with `this`.
        pointer.Capture(this);
        // Set `e.Handled` to `true`.
        e.Handled = true;
    }

    // Convert the pointer position to grid cells and send the proposed new rectangle.
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        // Call `OnPointerMoved` with `e`.
        base.OnPointerMoved(e);
        // Run this branch if `IsEffectivelyEnabled` is false or `TryGetGrid` returns false.
        if (!IsEffectivelyEnabled || !TryGetGrid(out var origin, out var cell))
        {
            // Call `EndDrag`.
            EndDrag();
            // Set `Cursor` to null.
            Cursor = null;
            // Leave this method because `IsEffectivelyEnabled` is false or `TryGetGrid` returns false.
            return;
        }
        // Keep the result of calling `GetPosition` with `this` in `position`.
        var position = e.GetPosition(this);
        // Run this branch if `pointer` equals `e.Pointer`.
        if (pointer == e.Pointer)
        {
            // Keep the result of calling `Snap` with `position.X - origin.X`, `cell` in `column`.
            var column = Snap(position.X - origin.X, cell);
            // Keep the result of calling `Snap` with `position.Y - origin.Y`, `cell` in `row`.
            var row = Snap(position.Y - origin.Y, cell);
            // Keep the result of calling `ResizeCorner` with `corner`, `column`, `row` and the remaining inputs or the
            // result of calling `ResizeSide` with `side`,
            // `side is RectangleSide.Left or RectangleSide.Right ? column : row`, `GridSize` and the remaining inputs or
            // `Selection` based on the condition based on the condition in `selection`.
            var selection = activeCorner is { } corner
                // Use the result of calling `ResizeCorner` with `corner`, `column`, `row` and the remaining inputs when the
                // condition is true.
                ? dragStart.ResizeCorner(corner, column, row, GridSize, KeepSquare)
                // Use the result of calling `ResizeSide` with `side`,
                // `side is RectangleSide.Left or RectangleSide.Right ? column : row`, `GridSize` and the remaining inputs or
                // `Selection` based on the condition when the condition is false.
                : activeSide is { } side
                    // Use the result of calling `ResizeSide` with `side`,
                    // `side is RectangleSide.Left or RectangleSide.Right ? column : row`, `GridSize` and the remaining
                    // inputs when the condition is true.
                    ? dragStart.ResizeSide(side, side is RectangleSide.Left or RectangleSide.Right ? column : row,
                        // Supply `GridSize` as part of the surrounding call or data.
                        GridSize, KeepSquare)
                    // Use `Selection` when the condition is false.
                    : Selection;
            // Run this branch if `selection` differs from `Selection`.
            if (selection != Selection) RectangleResized?.Invoke(this, selection);
            // Set `e.Handled` to `true`.
            e.Handled = true;
        }
        // Run this branch if `ByPoints` is false.
        if (!ByPoints)
        {
            // Set `Cursor` to the value chosen for `activeSide`, falling back to the result of calling `GetSide` with
            // `position`, `ToPixels(origin, cell)` if it is null.
            Cursor = (activeSide ?? GetSide(position, ToPixels(origin, cell))) switch
            {
                // For `RectangleSide.Left or RectangleSide.Right`, use `ResizeHorizontal`.
                RectangleSide.Left or RectangleSide.Right => ResizeHorizontal,
                // For `RectangleSide.Top or RectangleSide.Bottom`, use `ResizeVertical`.
                RectangleSide.Top or RectangleSide.Bottom => ResizeVertical,
                // For the remaining cases, use null.
                _ => null
            };
            // Leave this method because `ByPoints` is false.
            return;
        }
        // Keep `activeCorner`, falling back to the result of calling `GetCorner` with `position`, `origin`, `cell` if it is
        // null in `hover`.
        var hover = activeCorner ?? GetCorner(position, origin, cell);
        // Set `Cursor` to the value chosen for `hover`.
        Cursor = hover switch
        {
            // For `RectangleCorner.TopLeft or RectangleCorner.BottomRight`, use `ResizeNwSe`.
            RectangleCorner.TopLeft or RectangleCorner.BottomRight => ResizeNwSe,
            // For `RectangleCorner.TopRight or RectangleCorner.BottomLeft`, use `ResizeNeSw`.
            RectangleCorner.TopRight or RectangleCorner.BottomLeft => ResizeNeSw,
            // For the remaining cases, use null.
            _ => null
        };
    }

    // End the active drag when the pointer is released or capture is lost.
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        // Call `OnPointerReleased` with `e`.
        base.OnPointerReleased(e);
        // Stop here if `pointer` differs from `e.Pointer`.
        if (pointer != e.Pointer) return;
        // Call `EndDrag`.
        EndDrag();
        // Set `e.Handled` to `true`.
        e.Handled = true;
    }

    // End the active drag when the pointer is released or capture is lost.
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        // Call `OnPointerCaptureLost` with `e`.
        base.OnPointerCaptureLost(e);
        // Stop here if `pointer` differs from `e.Pointer`.
        if (pointer != e.Pointer) return;
        // Set `pointer` to null.
        pointer = null;
        // Set `activeCorner` to null.
        activeCorner = null;
        // Set `activeSide` to null.
        activeSide = null;
        // Set `Cursor` to null.
        Cursor = null;
    }

    // Respond to Avalonia property updates that affect the grid drawing.
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        // Call `OnPropertyChanged` with `change`.
        base.OnPropertyChanged(change);
        // Run this branch if `change.Property` equals `GridSizeProperty` or `change.Property` equals `ByPointsProperty` or
        // `change.Property` equals `KeepSquareProperty`.
        if (change.Property == GridSizeProperty || change.Property == ByPointsProperty || change.Property == KeepSquareProperty)
            // Call `EndDrag`.
            EndDrag();
    }

    // Clear the drag state and release any captured pointer.
    private void EndDrag()
    {
        // Keep `pointer` in `captured`.
        var captured = pointer;
        // Set `pointer` to null.
        pointer = null;
        // Set `activeCorner` to null.
        activeCorner = null;
        // Set `activeSide` to null.
        activeSide = null;
        // Set `Cursor` to null.
        Cursor = null;
        // Use `captured?.Capture(null)`.
        captured?.Capture(null);
    }

    // Round a screen coordinate to the nearest grid-cell position.
    private static int Snap(double coordinate, double cell) =>
        // Use `(int)Math.Round(coordinate / cell, MidpointRounding.AwayFromZero)`.
        (int)Math.Round(coordinate / cell, MidpointRounding.AwayFromZero);

    // Find the corner handle nearest the pointer within the permitted distance.
    private RectangleCorner? GetCorner(Point position, Point origin, double cell)
    {
        // Keep the result of calling `Corners` with `ToPixels(origin, cell)` in `corners`.
        var corners = Corners(ToPixels(origin, cell));
        // Keep the result of calling `Pow` with `Math.Clamp(cell * 0.7, 5, 11)`, `2` in `closest`.
        double closest = Math.Pow(Math.Clamp(cell * 0.7, 5, 11), 2);
        // Keep null in `result`.
        RectangleCorner? result = null;
        // Step through `i` while `i` is below `corners.Length`.
        for (int i = 0; i < corners.Length; i++)
        {
            // Keep `position.X` minus `corners[i].X` in `dx`.
            double dx = position.X - corners[i].X;
            // Keep `position.Y` minus `corners[i].Y` in `dy`.
            double dy = position.Y - corners[i].Y;
            // Keep `dx * dx` plus `dy * dy` in `distance`.
            double distance = dx * dx + dy * dy;
            // Skip this item if `distance` is greater than `closest`.
            if (distance > closest) continue;
            // Set `closest` to `distance`.
            closest = distance;
            // Set `result` to `(RectangleCorner)i`.
            result = (RectangleCorner)i;
        }
        // Return `result`.
        return result;
    }

    // Check the available drawing space and calculate the grid origin and cell size.
    private bool TryGetGrid(out Point origin, out double cell)
    {
        // Keep `78` or `48` based on the condition in `verticalMargin`.
        double verticalMargin = ShowAxis ? 78 : 48;
        // Set `cell` to the result of calling `Min` with `(Bounds.Width - 90) / GridSize`,
        // `(Bounds.Height - verticalMargin) / GridSize`.
        cell = Math.Min((Bounds.Width - 90) / GridSize, (Bounds.Height - verticalMargin) / GridSize);
        // Keep `cell` multiplied by `GridSize` in `side`.
        var side = cell * GridSize;
        // Set `origin` to a new value of the expected type.
        origin = new((Bounds.Width - side) / 2 - 6, (Bounds.Height - side) / 2 - 5);
        // Return `cell > 0 && Selection.Fits(GridSize)`.
        return cell > 0 && Selection.Fits(GridSize);
    }

    // Find a side handle close enough to the pointer to start a drag.
    private static RectangleSide? GetSide(Point point, Rect rectangle)
    {
        // Keep `10` in `closest`.
        double closest = 10;
        // Keep null in `selected`.
        RectangleSide? selected = null;
        // Define `Consider` for use inside this method.
        void Consider(RectangleSide side, double distance)
        {
            // Stop here if `distance` is at least `closest`.
            if (distance >= closest) return;
            // Set `closest` to `distance`.
            closest = distance;
            // Set `selected` to `side`.
            selected = side;
        }
        // Run this branch if `point.Y` is at least `rectangle.Top` minus `4` and `point.Y` is at most `rectangle.Bottom`
        // plus `4`.
        if (point.Y >= rectangle.Top - 4 && point.Y <= rectangle.Bottom + 4)
        {
            // Call `Consider` with `RectangleSide.Left`, `Math.Abs(point.X - rectangle.Left)`.
            Consider(RectangleSide.Left, Math.Abs(point.X - rectangle.Left));
            // Call `Consider` with `RectangleSide.Right`, `Math.Abs(point.X - rectangle.Right)`.
            Consider(RectangleSide.Right, Math.Abs(point.X - rectangle.Right));
        }
        // Run this branch if `point.X` is at least `rectangle.Left` minus `4` and `point.X` is at most `rectangle.Right`
        // plus `4`.
        if (point.X >= rectangle.Left - 4 && point.X <= rectangle.Right + 4)
        {
            // Call `Consider` with `RectangleSide.Top`, `Math.Abs(point.Y - rectangle.Top)`.
            Consider(RectangleSide.Top, Math.Abs(point.Y - rectangle.Top));
            // Call `Consider` with `RectangleSide.Bottom`, `Math.Abs(point.Y - rectangle.Bottom)`.
            Consider(RectangleSide.Bottom, Math.Abs(point.Y - rectangle.Bottom));
        }
        // Return `selected`.
        return selected;
    }

    // Convert rectangle coordinates from cells into screen pixels.
    private Rect ToPixels(Point origin, double cell) =>
        // Create value of the expected type.
        new(origin.X + Selection.Left * cell, origin.Y + Selection.Top * cell, Selection.Width * cell, Selection.Height * cell);

    // List the rectangle’s four corners in drawing coordinates.
    private static Point[] Corners(Rect rectangle) =>
        // Use `[rectangle.TopLeft, rectangle.TopRight, rectangle.BottomRight, rectangle.Bo…`.
        [rectangle.TopLeft, rectangle.TopRight, rectangle.BottomRight, rectangle.BottomLeft];

    // Draw the grid lines, labels, current rectangle, and resizing handles.
    public override void Render(DrawingContext context)
    {
        // Call `Render` with `context`.
        base.Render(context);
        // Keep `IsDark || ActualThemeVariant == ThemeVariant.Dark` in `dark`.
        bool dark = IsDark || ActualThemeVariant == ThemeVariant.Dark;
        // Run this branch if `IsPreview` is true.
        if (IsPreview)
        {
            // Stop here if `Bounds.Width` is at most `10` or `Bounds.Height` is at most `6`.
            if (Bounds.Width <= 10 || Bounds.Height <= 6) return;
            // Keep the result of calling `Min` with `(Bounds.Width - 10) / Selection.Width`,
            // `(Bounds.Height - 6) / Selection.Height` in `previewCell`.
            double previewCell = Math.Min((Bounds.Width - 10) / Selection.Width, (Bounds.Height - 6) / Selection.Height);
            // Keep a new `Rect` in `preview`.
            var preview = new Rect((Bounds.Width - Selection.Width * previewCell) / 2,
                // Supply `(Bounds.Height - Selection.Height * previewCell)` divided by `2` as part of the surrounding call
                // or data.
                (Bounds.Height - Selection.Height * previewCell) / 2, Selection.Width * previewCell, Selection.Height * previewCell);
            // Call `DrawSelection` with `context`, `preview`, `previewCell` and the remaining inputs.
            DrawSelection(context, preview, previewCell, dark);
            // Leave this method because `IsPreview` is true.
            return;
        }
        // Stop here if `TryGetGrid` returns false.
        if (!TryGetGrid(out var origin, out var cell)) return;
        // Keep `DarkGridPen` or `GridPen` based on the condition in `line`.
        var line = dark ? DarkGridPen : GridPen;
        // Keep `DarkBlue` or `Blue` based on the condition in `blue`.
        var blue = dark ? DarkBlue : Blue;
        // Keep `DarkSurface` or `Brushes.White` based on the condition in `surface`.
        var surface = dark ? DarkSurface : Brushes.White;
        // Keep `GridSize` in `cells`.
        int cells = GridSize;
        // Keep `cell` multiplied by `cells` in `side`.
        var side = cell * cells;
        // Set `var (x, y)` to `origin`.
        var (x, y) = origin;
        // Draw the rectangle with the supplied fill, border and bounds.
        context.DrawRectangle(surface, null, new Rect(x, y, side, side));
        // Step through `i` while `i` is at most `cells`.
        for (var i = 0; i <= cells; i++)
        {
            // Draw the line with the supplied pen and endpoints.
            context.DrawLine(line, new Point(x + i * cell, y), new Point(x + i * cell, y + side));
            // Draw the line with the supplied pen and endpoints.
            context.DrawLine(line, new Point(x, y + i * cell), new Point(x + side, y + i * cell));
        }

        // Both axes always use the same cell size; vertices sit on grid intersections.
        var (a, b) = (Selection.Width, Selection.Height);
        // Keep the result of calling `ToPixels` with `origin`, `cell` in `rectangle`.
        var rectangle = ToPixels(origin, cell);
        // Call `DrawSelection` with `context`, `rectangle`, `cell` and the remaining inputs.
        DrawSelection(context, rectangle, cell, dark);

        // Keep a new `Pen` using `surface`, `2.5` in `outline`.
        var outline = new Pen(surface, 2.5);
        // Run this branch if `ByPoints` is true.
        if (ByPoints)
        {
            // Keep the result of calling `Min` with `HandleRadius`, `cell * 0.38` in `radius`.
            double radius = Math.Min(HandleRadius, cell * 0.38);
            // Use `corner` for each item in the result of calling `Corners` with `rectangle`.
            foreach (var corner in Corners(rectangle))
                // Draw a circular drag handle at the supplied position.
                context.DrawEllipse(blue, outline, corner, radius, radius);
        }
        // Run this branch when the earlier condition is false.
        else
        {
            // Keep the result of calling `Min` with `23`, `Math.Min(rectangle.Width, rectangle.Height) * 0.68` in `length`.
            double length = Math.Min(23, Math.Min(rectangle.Width, rectangle.Height) * 0.68);
            // Call `DrawEdgeHandle` with `context`, `blue`, `surface` and the remaining inputs.
            DrawEdgeHandle(context, blue, surface, new Point(rectangle.Center.X, rectangle.Top), length, horizontal: true);
            // Call `DrawEdgeHandle` with `context`, `blue`, `surface` and the remaining inputs.
            DrawEdgeHandle(context, blue, surface, new Point(rectangle.Center.X, rectangle.Bottom), length, horizontal: true);
            // Call `DrawEdgeHandle` with `context`, `blue`, `surface` and the remaining inputs.
            DrawEdgeHandle(context, blue, surface, new Point(rectangle.Left, rectangle.Center.Y), length, horizontal: false);
            // Call `DrawEdgeHandle` with `context`, `blue`, `surface` and the remaining inputs.
            DrawEdgeHandle(context, blue, surface, new Point(rectangle.Right, rectangle.Center.Y), length, horizontal: false);
        }

        // Keep the result of calling `Text` with `$"a = {a}"`, `14`, `blue` in `labelA`.
        var labelA = Text($"a = {a}", 14, blue);
        // Keep the result of calling `Text` with `$"b = {b}"`, `14`, `blue` in `labelB`.
        var labelB = Text($"b = {b}", 14, blue);
        // Draw the text using the supplied position and font.
        context.DrawText(labelA, new Point(rectangle.Center.X - labelA.Width / 2, rectangle.Bottom + (ShowAxis ? 12 : 8)));
        // Draw the text using the supplied position and font.
        context.DrawText(labelB, new Point(rectangle.Right + 12, rectangle.Center.Y - labelB.Height / 2));
        // Stop here if `ShowAxis` is false.
        if (!ShowAxis) return;
        // Step through `i` while `i` is at most `cells`.
        for (var i = 0; i <= cells; i += cells > 16 ? 4 : 2)
        {
            // Keep the result of calling `Text` with `i.ToString(CultureInfo.InvariantCulture)`, `10`,
            // `dark ? DarkInk : Ink` in `number`.
            var number = Text(i.ToString(CultureInfo.InvariantCulture), 10, dark ? DarkInk : Ink);
            // Draw the text using the supplied position and font.
            context.DrawText(number, new Point(x + i * cell - number.Width / 2, y + side + 29));
        }
    }

    // Paint the current selection so it stands out from the grid.
    private void DrawSelection(DrawingContext context, Rect rectangle, double cell, bool dark)
    {
        // Keep `DarkFilledGridPen` or `FilledGridPen` based on the condition in `line`.
        var line = dark ? DarkFilledGridPen : FilledGridPen;
        // Set `var (left, top)` to `(rectangle.X, rectangle.Y)`.
        var (left, top) = (rectangle.X, rectangle.Y);
        // Draw the rectangle with the supplied fill, border and bounds.
        context.DrawRectangle(dark ? DarkFill : LightFill, null, rectangle);
        // Step through `column` while `column` is below `Selection.Width`.
        for (var column = 1; column < Selection.Width; column++)
            // Draw the line with the supplied pen and endpoints.
            context.DrawLine(line, new Point(left + column * cell, top), new Point(left + column * cell, rectangle.Bottom));
        // Step through `row` while `row` is below `Selection.Height`.
        for (var row = 1; row < Selection.Height; row++)
            // Draw the line with the supplied pen and endpoints.
            context.DrawLine(line, new Point(left, top + row * cell), new Point(rectangle.Right, top + row * cell));
        // Draw the rectangle with the supplied fill, border and bounds.
        context.DrawRectangle(null, new Pen(dark ? DarkBlue : Blue, 2.5), rectangle);
    }

    // Draw one side-resize handle at the specified edge position.
    private static void DrawEdgeHandle(DrawingContext context, IBrush fill, IBrush surface, Point center,
        // Accept `length` as an input.
        double length, bool horizontal)
    {
        // Keep `length` or `7` based on the condition in `width`.
        double width = horizontal ? length : 7;
        // Keep `7` or `length` based on the condition in `height`.
        double height = horizontal ? 7 : length;
        // Draw the rectangle with the supplied fill, border and bounds.
        context.DrawRectangle(fill, new Pen(surface, 1.5),
            // Supply a new `Rect` as part of the surrounding call or data.
            new Rect(center.X - width / 2, center.Y - height / 2, width, height), 3.5, 3.5);
    }

    // Create value of the expected type.
    private static FormattedText Text(string text, double size, IBrush brush) => new(text,
        // Call `GetCultureInfo` with `"ru-RU"`.
        CultureInfo.GetCultureInfo("ru-RU"), FlowDirection.LeftToRight,
        // Supply a new `Typeface` using `"avares://Avalonia.Fonts.Inter/Assets#Inter"` as part of the surrounding call or
        // data.
        new Typeface("avares://Avalonia.Fonts.Inter/Assets#Inter"), size, brush);
}
