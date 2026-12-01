namespace Tellurian.Trains.Models.Drawings.Components.Tests;

/// <summary>
/// Scrollbars of a drawing 10 000 mm long and 600 mm wide, seen in a canvas of 1000 × 500 px at 1 px/mm: the view is
/// 1000 mm wide and 500 mm high, and a scrollbar can take it a quarter of a view beyond the drawing.
/// </summary>
[TestClass]
public sealed class ScrollbarLayoutTests
{
    private static readonly BoundingBox Drawing = new(new(0, -300), new(10_000, 300));

    private static Viewport ViewAt(double x, double y = 0) => new() { Center = new(x, y), Scale = 1, Width = 1000, Height = 500 };

    [TestMethod]
    public void ThumbIsTheViewsShareOfTheDrawing()
    {
        var bar = ScrollbarLayout.For(ViewAt(500), Drawing, ScrollAxis.Horizontal)!;

        // The scrolled extent is −250 to 10 250 mm, 10 500 mm, and the view from 0 to 1000 mm.
        Assert.AreEqual(1000.0 / 10_500, bar.Length, Precision);
        Assert.AreEqual(250.0 / 10_500, bar.Start, Precision);
    }

    [TestMethod]
    public void ThumbIsAtTheEndWhenTheViewIs()
    {
        var bar = ScrollbarLayout.For(ViewAt(9750), Drawing, ScrollAxis.Horizontal)!;
        Assert.AreEqual(1, bar.Start + bar.Length, Precision);
    }

    [TestMethod]
    public void NoScrollbarWhenAllIsInView() =>
        Assert.IsNull(ScrollbarLayout.For(ViewAt(5000) with { Scale = 0.05 }, Drawing, ScrollAxis.Horizontal));

    // World Y grows upwards, the vertical track downwards: a view of the top of the drawing has its thumb at the top.
    [TestMethod]
    public void VerticalThumbIsAtTheTopForTheTopOfTheDrawing()
    {
        var top = ScrollbarLayout.For(ViewAt(500, 175 + 125), Drawing, ScrollAxis.Vertical)!;
        var bottom = ScrollbarLayout.For(ViewAt(500, -300), Drawing, ScrollAxis.Vertical)!;

        Assert.IsLessThan(bottom.Start, top.Start);
        Assert.AreEqual(0, top.Start, Precision);
    }

    [TestMethod]
    public void DraggingTheThumbMovesTheViewAsFar()
    {
        var view = ViewAt(5000);
        var before = ScrollbarLayout.For(view, Drawing, ScrollAxis.Horizontal)!;

        var scrolled = ScrollbarLayout.Scrolled(view, Drawing, ScrollAxis.Horizontal, 0.1);
        var after = ScrollbarLayout.For(scrolled, Drawing, ScrollAxis.Horizontal)!;

        Assert.AreEqual(1050, scrolled.Center.X - view.Center.X, Precision, "A tenth of the track is a tenth of the 10 500 mm.");
        Assert.AreEqual(before.Start + 0.1, after.Start, Precision, "The thumb follows the pointer.");
    }

    [TestMethod]
    public void DraggingTheVerticalThumbDownMovesTheViewDown()
    {
        var view = ViewAt(500, 0);
        var scrolled = ScrollbarLayout.Scrolled(view, Drawing, ScrollAxis.Vertical, 0.1);
        Assert.IsLessThan(view.Center.Y, scrolled.Center.Y);
    }

    [TestMethod]
    public void ClickingBesideTheThumbScrollsMostOfAView()
    {
        var view = ViewAt(5000);
        Assert.AreEqual(5900, ScrollbarLayout.Paged(view, ScrollAxis.Horizontal, towardsStart: false).Center.X, Precision);
        Assert.AreEqual(4100, ScrollbarLayout.Paged(view, ScrollAxis.Horizontal, towardsStart: true).Center.X, Precision);
        Assert.AreEqual(450, ScrollbarLayout.Paged(view, ScrollAxis.Vertical, towardsStart: true).Center.Y, Precision, "Towards the top is up.");
    }
}
