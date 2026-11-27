using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using GeometryTrainer.Core.Models;

namespace GeometryTrainer.Desktop.Views;

/// <summary>Draws a real, resizable Avalonia grid. It contains no geometry formulas.</summary>
public sealed class RectangleGrid : Control
{
    public static readonly StyledProperty<GridRectangle> SelectionProperty =
        AvaloniaProperty.Register<RectangleGrid, GridRectangle>(nameof(Selection), GridRectangle.Centered(6, 4, 12));
    public static readonly StyledProperty<int> GridSizeProperty =
        AvaloniaProperty.Register<RectangleGrid, int>(nameof(GridSize), 12);
    public static readonly StyledProperty<bool> ByPointsProperty =
        AvaloniaProperty.Register<RectangleGrid, bool>(nameof(ByPoints), true);
    public static readonly StyledProperty<bool> KeepSquareProperty =
        AvaloniaProperty.Register<RectangleGrid, bool>(nameof(KeepSquare));
    public static readonly StyledProperty<bool> IsDarkProperty =
        AvaloniaProperty.Register<RectangleGrid, bool>(nameof(IsDark));
    public static readonly StyledProperty<bool> ShowAxisProperty =
        AvaloniaProperty.Register<RectangleGrid, bool>(nameof(ShowAxis), true);
    public static readonly StyledProperty<bool> IsPreviewProperty =
        AvaloniaProperty.Register<RectangleGrid, bool>(nameof(IsPreview));

    private static readonly IBrush Blue = new SolidColorBrush(Color.Parse("#3478F6"));
    private static readonly IBrush DarkBlue = new SolidColorBrush(Color.Parse("#79ADFF"));
    private static readonly IBrush Ink = new SolidColorBrush(Color.Parse("#536985"));
    private static readonly IBrush DarkInk = new SolidColorBrush(Color.Parse("#ACBDDA"));
    private static readonly IBrush DarkSurface = new SolidColorBrush(Color.Parse("#151E30"));
    private static readonly IBrush LightFill = new SolidColorBrush(Color.Parse("#E0EDFF"));
    private static readonly IBrush DarkFill = new SolidColorBrush(Color.Parse("#244774"));
    private static readonly Pen GridPen = new(new SolidColorBrush(Color.Parse("#E6EAF0")), 1);
    private static readonly Pen DarkGridPen = new(new SolidColorBrush(Color.Parse("#2C3B54")), 1);
    private static readonly Pen FilledGridPen = new(new SolidColorBrush(Color.Parse("#AECFFF")), 1);
    private static readonly Pen DarkFilledGridPen = new(new SolidColorBrush(Color.Parse("#3C6498")), 1);
    private const double HandleRadius = 6.5;
    private static readonly Cursor ResizeNwSe = new(StandardCursorType.TopLeftCorner);
    private static readonly Cursor ResizeNeSw = new(StandardCursorType.TopRightCorner);
    private static readonly Cursor ResizeHorizontal = new(StandardCursorType.SizeWestEast);
    private static readonly Cursor ResizeVertical = new(StandardCursorType.SizeNorthSouth);
    private RectangleCorner? activeCorner;
    private RectangleSide? activeSide;
    private GridRectangle dragStart;
    private IPointer? pointer;

    public GridRectangle Selection { get => GetValue(SelectionProperty); set => SetValue(SelectionProperty, value); }
    public int GridSize { get => GetValue(GridSizeProperty); set => SetValue(GridSizeProperty, value); }
    public bool ByPoints { get => GetValue(ByPointsProperty); set => SetValue(ByPointsProperty, value); }
    public bool KeepSquare { get => GetValue(KeepSquareProperty); set => SetValue(KeepSquareProperty, value); }
    public bool IsDark { get => GetValue(IsDarkProperty); set => SetValue(IsDarkProperty, value); }
    public bool ShowAxis { get => GetValue(ShowAxisProperty); set => SetValue(ShowAxisProperty, value); }
    public bool IsPreview { get => GetValue(IsPreviewProperty); set => SetValue(IsPreviewProperty, value); }
    public event EventHandler<GridRectangle>? RectangleResized;

    static RectangleGrid() => AffectsRender<RectangleGrid>(SelectionProperty, GridSizeProperty, ByPointsProperty,
        IsDarkProperty, ShowAxisProperty, IsPreviewProperty);

    public RectangleGrid() => ActualThemeVariantChanged += (_, _) => InvalidateVisual();

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        if (!IsEffectivelyEnabled || pointer is not null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
            || !TryGetGrid(out var origin, out var cell))
            return;

        var position = e.GetPosition(this);
        if (ByPoints) activeCorner = GetCorner(position, origin, cell);
        else activeSide = GetSide(position, ToPixels(origin, cell));
        if (activeCorner is null && activeSide is null) return;
        dragStart = Selection;
        pointer = e.Pointer;
        pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!IsEffectivelyEnabled || !TryGetGrid(out var origin, out var cell))
        {
            EndDrag();
            Cursor = null;
            return;
        }
        var position = e.GetPosition(this);
        if (pointer == e.Pointer)
        {
            var column = Snap(position.X - origin.X, cell);
            var row = Snap(position.Y - origin.Y, cell);
            var selection = activeCorner is { } corner
                ? dragStart.ResizeCorner(corner, column, row, GridSize, KeepSquare)
                : activeSide is { } side
                    ? dragStart.ResizeSide(side, side is RectangleSide.Left or RectangleSide.Right ? column : row,
                        GridSize, KeepSquare)
                    : Selection;
            if (selection != Selection) RectangleResized?.Invoke(this, selection);
            e.Handled = true;
        }
        if (!ByPoints)
        {
            Cursor = (activeSide ?? GetSide(position, ToPixels(origin, cell))) switch
            {
                RectangleSide.Left or RectangleSide.Right => ResizeHorizontal,
                RectangleSide.Top or RectangleSide.Bottom => ResizeVertical,
                _ => null
            };
            return;
        }
        var hover = activeCorner ?? GetCorner(position, origin, cell);
        Cursor = hover switch
        {
            RectangleCorner.TopLeft or RectangleCorner.BottomRight => ResizeNwSe,
            RectangleCorner.TopRight or RectangleCorner.BottomLeft => ResizeNeSw,
            _ => null
        };
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (pointer != e.Pointer) return;
        EndDrag();
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (pointer != e.Pointer) return;
        pointer = null;
        activeCorner = null;
        activeSide = null;
        Cursor = null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == GridSizeProperty || change.Property == ByPointsProperty || change.Property == KeepSquareProperty)
            EndDrag();
    }

    private void EndDrag()
    {
        var captured = pointer;
        pointer = null;
        activeCorner = null;
        activeSide = null;
        Cursor = null;
        captured?.Capture(null);
    }

    private static int Snap(double coordinate, double cell) =>
        (int)Math.Round(coordinate / cell, MidpointRounding.AwayFromZero);

    private RectangleCorner? GetCorner(Point position, Point origin, double cell)
    {
        var corners = Corners(ToPixels(origin, cell));
        double closest = Math.Pow(Math.Clamp(cell * 0.7, 5, 11), 2);
        RectangleCorner? result = null;
        for (int i = 0; i < corners.Length; i++)
        {
            double dx = position.X - corners[i].X;
            double dy = position.Y - corners[i].Y;
            double distance = dx * dx + dy * dy;
            if (distance > closest) continue;
            closest = distance;
            result = (RectangleCorner)i;
        }
        return result;
    }

    private bool TryGetGrid(out Point origin, out double cell)
    {
        double verticalMargin = ShowAxis ? 78 : 48;
        cell = Math.Min((Bounds.Width - 90) / GridSize, (Bounds.Height - verticalMargin) / GridSize);
        var side = cell * GridSize;
        origin = new((Bounds.Width - side) / 2 - 6, (Bounds.Height - side) / 2 - 5);
        return cell > 0 && Selection.Fits(GridSize);
    }

    private static RectangleSide? GetSide(Point point, Rect rectangle)
    {
        double closest = 10;
        RectangleSide? selected = null;
        void Consider(RectangleSide side, double distance)
        {
            if (distance >= closest) return;
            closest = distance;
            selected = side;
        }
        if (point.Y >= rectangle.Top - 4 && point.Y <= rectangle.Bottom + 4)
        {
            Consider(RectangleSide.Left, Math.Abs(point.X - rectangle.Left));
            Consider(RectangleSide.Right, Math.Abs(point.X - rectangle.Right));
        }
        if (point.X >= rectangle.Left - 4 && point.X <= rectangle.Right + 4)
        {
            Consider(RectangleSide.Top, Math.Abs(point.Y - rectangle.Top));
            Consider(RectangleSide.Bottom, Math.Abs(point.Y - rectangle.Bottom));
        }
        return selected;
    }

    private Rect ToPixels(Point origin, double cell) =>
        new(origin.X + Selection.Left * cell, origin.Y + Selection.Top * cell, Selection.Width * cell, Selection.Height * cell);

    private static Point[] Corners(Rect rectangle) =>
        [rectangle.TopLeft, rectangle.TopRight, rectangle.BottomRight, rectangle.BottomLeft];

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        bool dark = IsDark || ActualThemeVariant == ThemeVariant.Dark;
        if (IsPreview)
        {
            if (Bounds.Width <= 10 || Bounds.Height <= 6) return;
            double previewCell = Math.Min((Bounds.Width - 10) / Selection.Width, (Bounds.Height - 6) / Selection.Height);
            var preview = new Rect((Bounds.Width - Selection.Width * previewCell) / 2,
                (Bounds.Height - Selection.Height * previewCell) / 2, Selection.Width * previewCell, Selection.Height * previewCell);
            DrawSelection(context, preview, previewCell, dark);
            return;
        }
        if (!TryGetGrid(out var origin, out var cell)) return;
        var line = dark ? DarkGridPen : GridPen;
        var blue = dark ? DarkBlue : Blue;
        var surface = dark ? DarkSurface : Brushes.White;
        int cells = GridSize;
        var side = cell * cells;
        var (x, y) = origin;
        context.DrawRectangle(surface, null, new Rect(x, y, side, side));
        for (var i = 0; i <= cells; i++)
        {
            context.DrawLine(line, new Point(x + i * cell, y), new Point(x + i * cell, y + side));
            context.DrawLine(line, new Point(x, y + i * cell), new Point(x + side, y + i * cell));
        }

        // Both axes always use the same cell size; vertices sit on grid intersections.
        var (a, b) = (Selection.Width, Selection.Height);
        var rectangle = ToPixels(origin, cell);
        DrawSelection(context, rectangle, cell, dark);

        var outline = new Pen(surface, 2.5);
        if (ByPoints)
        {
            double radius = Math.Min(HandleRadius, cell * 0.38);
            foreach (var corner in Corners(rectangle))
                context.DrawEllipse(blue, outline, corner, radius, radius);
        }
        else
        {
            double length = Math.Min(23, Math.Min(rectangle.Width, rectangle.Height) * 0.68);
            DrawEdgeHandle(context, blue, surface, new Point(rectangle.Center.X, rectangle.Top), length, horizontal: true);
            DrawEdgeHandle(context, blue, surface, new Point(rectangle.Center.X, rectangle.Bottom), length, horizontal: true);
            DrawEdgeHandle(context, blue, surface, new Point(rectangle.Left, rectangle.Center.Y), length, horizontal: false);
            DrawEdgeHandle(context, blue, surface, new Point(rectangle.Right, rectangle.Center.Y), length, horizontal: false);
        }

        var labelA = Text($"a = {a}", 14, blue);
        var labelB = Text($"b = {b}", 14, blue);
        context.DrawText(labelA, new Point(rectangle.Center.X - labelA.Width / 2, rectangle.Bottom + (ShowAxis ? 12 : 8)));
        context.DrawText(labelB, new Point(rectangle.Right + 12, rectangle.Center.Y - labelB.Height / 2));
        if (!ShowAxis) return;
        for (var i = 0; i <= cells; i += cells > 16 ? 4 : 2)
        {
            var number = Text(i.ToString(CultureInfo.InvariantCulture), 10, dark ? DarkInk : Ink);
            context.DrawText(number, new Point(x + i * cell - number.Width / 2, y + side + 29));
        }
    }

    private void DrawSelection(DrawingContext context, Rect rectangle, double cell, bool dark)
    {
        var line = dark ? DarkFilledGridPen : FilledGridPen;
        var (left, top) = (rectangle.X, rectangle.Y);
        context.DrawRectangle(dark ? DarkFill : LightFill, null, rectangle);
        for (var column = 1; column < Selection.Width; column++)
            context.DrawLine(line, new Point(left + column * cell, top), new Point(left + column * cell, rectangle.Bottom));
        for (var row = 1; row < Selection.Height; row++)
            context.DrawLine(line, new Point(left, top + row * cell), new Point(rectangle.Right, top + row * cell));
        context.DrawRectangle(null, new Pen(dark ? DarkBlue : Blue, 2.5), rectangle);
    }

    private static void DrawEdgeHandle(DrawingContext context, IBrush fill, IBrush surface, Point center,
        double length, bool horizontal)
    {
        double width = horizontal ? length : 7;
        double height = horizontal ? 7 : length;
        context.DrawRectangle(fill, new Pen(surface, 1.5),
            new Rect(center.X - width / 2, center.Y - height / 2, width, height), 3.5, 3.5);
    }

    private static FormattedText Text(string text, double size, IBrush brush) => new(text,
        CultureInfo.GetCultureInfo("ru-RU"), FlowDirection.LeftToRight,
        new Typeface("avares://Avalonia.Fonts.Inter/Assets#Inter"), size, brush);
}
