namespace Tellurian.Trains.Models.Drawings.Components;

/// <summary>The direction a scrollbar scrolls: sideways along the bottom edge, or up and down along the right edge.</summary>
public enum ScrollAxis
{
    Horizontal,
    Vertical,
}

/// <summary>
/// Where a scrollbar's thumb is on its track, as shares of the track's length from its start (the left, or the top): the
/// view's part of the extent it can scroll over, which is the drawing with a margin around it, and the view itself.
/// Used by <see cref="DrawingCanvas"/>, which draws the scrollbars and turns a drag into a new view.
/// </summary>
/// <param name="Start">Where the thumb starts, from 0 to 1.</param>
/// <param name="Length">How long the thumb is, from 0 to 1.</param>
public sealed record ScrollbarLayout(double Start, double Length)
{
    /// <summary>How far beyond the drawing the view can be scrolled, as a share of the view's size.</summary>
    public const double Margin = 0.25;

    /// <summary>A thumb as long as this share of its track, or longer, means that everything is in view.</summary>
    private const double Everything = 0.999;

    /// <summary>
    /// The thumb of the scrollbar along <paramref name="axis"/> for <paramref name="view"/> of a drawing that covers
    /// <paramref name="content"/>; null when all of it is in view along that axis, so no scrollbar is needed.
    /// </summary>
    public static ScrollbarLayout? For(Viewport view, BoundingBox content, ScrollAxis axis)
    {
        ArgumentNullException.ThrowIfNull(view);
        var (min, size, viewMin, viewSize) = Extent(view, content, axis);
        var length = viewSize / size;
        if (length >= Everything) return null;
        var share = (viewMin - min) / (size - viewSize);
        // World Y grows upwards, the vertical track downwards.
        var start = (axis == ScrollAxis.Horizontal ? share : 1 - share) * (1 - length);
        return new(start, length);
    }

    /// <summary>
    /// <paramref name="view"/> scrolled so that the thumb along <paramref name="axis"/> moves <paramref name="trackShare"/>
    /// of its track's length, towards its end (the right, or the bottom) when positive, as when the thumb is dragged.
    /// </summary>
    public static Viewport Scrolled(Viewport view, BoundingBox content, ScrollAxis axis, double trackShare)
    {
        ArgumentNullException.ThrowIfNull(view);
        var (_, size, _, viewSize) = Extent(view, content, axis);
        // The thumb's free run is (1 − length) of the track and stands for (size − viewSize) of the world: so one share
        // of the track is size of the world.
        var distance = trackShare * size;
        return axis == ScrollAxis.Horizontal
            ? view with { Center = new(view.Center.X + distance, view.Center.Y) }
            : view with { Center = new(view.Center.X, view.Center.Y - distance) };
    }

    /// <summary>
    /// <paramref name="view"/> scrolled most of a view's length along <paramref name="axis"/>, towards the track's start
    /// (the left, or the top) when <paramref name="towardsStart"/>, as when the track beside the thumb is clicked.
    /// </summary>
    public static Viewport Paged(Viewport view, ScrollAxis axis, bool towardsStart)
    {
        ArgumentNullException.ThrowIfNull(view);
        const double PageShare = 0.9;
        var page = PageShare * (axis == ScrollAxis.Horizontal ? view.Width : view.Height) / view.Scale;
        return axis == ScrollAxis.Horizontal
            ? view with { Center = new(view.Center.X + (towardsStart ? -page : page), view.Center.Y) }
            : view with { Center = new(view.Center.X, view.Center.Y + (towardsStart ? page : -page)) };
    }

    /// <summary>The extent a scrollbar covers, the drawing with its margin and the view, and the view, along one axis.</summary>
    private static (double Min, double Size, double ViewMin, double ViewSize) Extent(Viewport view, BoundingBox content, ScrollAxis axis)
    {
        var visible = view.VisibleWorld;
        var (viewMin, viewSize) = axis == ScrollAxis.Horizontal ? (visible.Min.X, visible.Width) : (visible.Min.Y, visible.Height);
        if (content.IsEmpty) return (viewMin, viewSize, viewMin, viewSize);
        var (contentMin, contentMax) = axis == ScrollAxis.Horizontal ? (content.Min.X, content.Max.X) : (content.Min.Y, content.Max.Y);
        var min = Math.Min(contentMin - viewSize * Margin, viewMin);
        var max = Math.Max(contentMax + viewSize * Margin, viewMin + viewSize);
        return (min, max - min, viewMin, viewSize);
    }
}
