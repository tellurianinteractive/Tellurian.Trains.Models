using Bunit;
using Microsoft.AspNetCore.Components;

namespace Tellurian.Trains.Models.Drawings.Components.Tests;

[TestClass]
public sealed class DrawingCanvasTests
{
    private const string ModulePath = "./_content/Tellurian.Trains.Models.Drawings/Components/DrawingCanvas.razor.js";

    private static readonly Viewport View = new() { Center = new(1000, 500), Scale = 0.5, Width = 800, Height = 600 };

    private static BunitContext Context()
    {
        var context = new BunitContext();
        context.JSInterop.SetupModule(ModulePath).Mode = JSRuntimeMode.Loose;
        return context;
    }

    [TestMethod]
    public void RendersTheViewBoxAndTheWorldGroupFlipped()
    {
        using var context = Context();
        var canvas = context.Render<DrawingCanvas>(p => p
            .Add(c => c.Viewport, View)
            .AddChildContent("<circle class=\"shape\" r=\"10\" />"));

        Assert.AreEqual("200 -1100 1600 1200", canvas.Find("svg").GetAttribute("viewBox"));
        var world = canvas.Find("g.drawing-world");
        Assert.AreEqual("scale(1,-1)", world.GetAttribute("transform"));
        Assert.IsNotNull(world.QuerySelector("circle.shape"));
    }

    [TestMethod]
    public async Task RendersStaticallyWithoutAnyScript()
    {
        var html = await StaticRendering.RenderAsync<DrawingCanvas>(new Dictionary<string, object?>
        {
            [nameof(DrawingCanvas.Viewport)] = View,
            [nameof(DrawingCanvas.Label)] = "Module",
        });
        StringAssert.Contains(html, "viewBox=\"200 -1100 1600 1200\"");
        StringAssert.Contains(html, "aria-label=\"Module\"");
    }

    [TestMethod]
    public void FitButtonShowsTheWholeDrawing()
    {
        using var context = Context();
        var view = View;
        var drawing = new Tellurian.Trains.Models.Drawings.Geometry.BoundingBox(new(0, 0), new(20000, 12000));
        var canvas = context.Render<DrawingCanvas>(p => p
            .Add(c => c.Viewport, View)
            .Add(c => c.FitArea, drawing)
            .Add(c => c.FitText, "Zoom to fit")
            .Add(c => c.ViewportChanged, EventCallback.Factory.Create<Viewport>(new object(), v => view = v)));

        var button = canvas.Find("button.drawing-fit");
        Assert.AreEqual("Zoom to fit", button.GetAttribute("title"));
        button.Click();

        Assert.IsTrue(view.VisibleWorld.Contains(drawing.Min) && view.VisibleWorld.Contains(drawing.Max), "The whole drawing is in view.");
        Assert.IsTrue(view.Center.IsCloseTo(drawing.Center, Precision));
    }

    [TestMethod]
    public void NoFitButtonWithoutAnAreaToFit()
    {
        using var context = Context();
        var canvas = context.Render<DrawingCanvas>(p => p.Add(c => c.Viewport, View));
        Assert.IsEmpty(canvas.FindAll("button.drawing-fit"));
    }

    [TestMethod]
    public async Task NoFitButtonWhenRenderedStatically()
    {
        var html = await StaticRendering.RenderAsync<DrawingCanvas>(new Dictionary<string, object?>
        {
            [nameof(DrawingCanvas.Viewport)] = View,
            [nameof(DrawingCanvas.AutoFit)] = new Tellurian.Trains.Models.Drawings.Geometry.BoundingBox(new(0, 0), new(1000, 1000)),
        });
        Assert.DoesNotContain("drawing-fit", html, "It can't work without interactivity.");
    }

    [TestMethod]
    public void GridSpacingFollowsTheScale()
    {
        using var context = Context();
        var canvas = context.Render<DrawingCanvas>(p => p.Add(c => c.Viewport, View));
        var spacing = NiceSteps.GridSpacing(View.Scale);
        Assert.AreEqual(spacing.ToString(System.Globalization.CultureInfo.InvariantCulture), canvas.Find("pattern.drawing-grid").GetAttribute("width"));
    }

    [TestMethod]
    public void GridAndScaleBarCanBeHidden()
    {
        using var context = Context();
        var canvas = context.Render<DrawingCanvas>(p => p.Add(c => c.Viewport, View).Add(c => c.ShowGrid, false).Add(c => c.ShowScaleBar, false));
        Assert.IsEmpty(canvas.FindAll("pattern"));
        Assert.IsEmpty(canvas.FindAll(".drawing-scale-bar"));
    }

    [TestMethod]
    public void ScaleBarShowsARoundLength()
    {
        using var context = Context();
        var canvas = context.Render<DrawingCanvas>(p => p.Add(c => c.Viewport, View));
        Assert.AreEqual("200 mm", canvas.Find(".drawing-scale-bar-text").TextContent, "At 0.5 px/mm, 120 px is 240 mm, rounded down to 200 mm.");
        Assert.AreEqual("width: 100px", canvas.Find(".drawing-scale-bar-line").GetAttribute("style"));

        var zoomedOut = context.Render<DrawingCanvas>(p => p.Add(c => c.Viewport, View with { Scale = 0.02 }));
        Assert.AreEqual("5 m", zoomedOut.Find(".drawing-scale-bar-text").TextContent);
    }

    [TestMethod]
    public void ViewReportedByTheScriptIsPassedOn()
    {
        using var context = Context();
        Viewport? reported = null;
        var canvas = context.Render<DrawingCanvas>(p => p
            .Add(c => c.Viewport, View)
            .Add(c => c.ViewportChanged, EventCallback.Factory.Create<Viewport>(this, v => reported = v)));

        canvas.InvokeAsync(() => canvas.Instance.ViewChanged(10, 20, 2, 1024, 768)).Wait();

        Assert.AreEqual(View with { Center = new(10, 20), Scale = 2, Width = 1024, Height = 768 }, reported);
    }

    [TestMethod]
    public void AutoFitRefitsOnResizeUntilTheUserMovesTheView()
    {
        using var context = Context();
        var area = new BoundingBox(new(0, 0), new(4000, 1000));
        var view = Viewport.Fit(area, 800, 600);
        var canvas = context.Render<DrawingCanvas>(p => p
            .Add(c => c.Viewport, view)
            .Add(c => c.AutoFit, area)
            .Add(c => c.ViewportChanged, EventCallback.Factory.Create<Viewport>(this, v => view = v)));

        canvas.InvokeAsync(() => canvas.Instance.ViewChanged(view.Center.X, view.Center.Y, view.Scale, 1640, 600)).Wait();
        Assert.AreEqual(0.4, view.Scale, Precision, "Fitted to the real width: 4000 mm across 1600 px.");

        canvas.Render(p => p.Add(c => c.Viewport, view));
        canvas.InvokeAsync(() => canvas.Instance.ViewChanged(100, 100, 1, 1640, 600)).Wait();
        canvas.Render(p => p.Add(c => c.Viewport, view));
        canvas.InvokeAsync(() => canvas.Instance.ViewChanged(100, 100, 1, 800, 600)).Wait();
        Assert.AreEqual(1, view.Scale, Precision, "After a pan or zoom, a resize keeps the user's view.");
    }

    [TestMethod]
    public void PointerEventsArriveInWorldCoordinates()
    {
        using var context = Context();
        CanvasPointerEventArgs? down = null;
        var canvas = context.Render<DrawingCanvas>(p => p
            .Add(c => c.Viewport, View)
            .Add(c => c.OnPointerDown, EventCallback.Factory.Create<CanvasPointerEventArgs>(this, e => down = e)));

        canvas.InvokeAsync(() => canvas.Instance.PointerDown(1200, 700, 500, 200, 0, 1, 2 | 8, "pen")).Wait();

        Assert.IsNotNull(down);
        Assert.AreEqual(new Point(1200, 700), down.World);
        Assert.AreEqual((true, true, false, "pen"), (down.CtrlKey, down.MetaKey, down.ShiftKey, down.PointerType));
        Assert.IsTrue(down.IsAdditive);
    }

    // Input arrives from the script in canvas pixels; a pan stays here, a press for the tools goes on in world coordinates.
    [TestMethod]
    public void MiddleButtonDragPansWithoutReachingTheTools()
    {
        using var context = Context();
        var toolEvents = 0;
        Viewport? reported = null;
        var canvas = context.Render<DrawingCanvas>(p => p
            .Add(c => c.Viewport, View)
            .Add(c => c.OnPointerDown, EventCallback.Factory.Create<CanvasPointerEventArgs>(this, _ => toolEvents++))
            .Add(c => c.OnPointerMove, EventCallback.Factory.Create<CanvasPointerEventArgs>(this, _ => toolEvents++))
            .Add(c => c.OnPointerUp, EventCallback.Factory.Create<CanvasPointerEventArgs>(this, _ => toolEvents++))
            .Add(c => c.ViewportChanged, EventCallback.Factory.Create<Viewport>(this, v => reported = v)));

        canvas.InvokeAsync(() => canvas.Instance.Input("down", 400, 300, 1, 4, 0, "mouse", 1)).Wait();
        var move = canvas.InvokeAsync(() => canvas.Instance.Input("move", 450, 300, 1, 4, 0, "mouse", 1));
        canvas.InvokeAsync(() => canvas.Instance.Input("up", 450, 300, 1, 0, 0, "mouse", 1)).Wait();
        move.Wait();

        Assert.AreEqual(0, toolEvents);
        Assert.AreEqual(View.Center.X - 50 / View.Scale, reported!.Center.X, Precision, "Reported once the view settles.");
    }

    [TestMethod]
    public void PrimaryButtonPressReachesTheToolsInWorldCoordinates()
    {
        using var context = Context();
        CanvasPointerEventArgs? down = null;
        var canvas = context.Render<DrawingCanvas>(p => p
            .Add(c => c.Viewport, View)
            .Add(c => c.OnPointerDown, EventCallback.Factory.Create<CanvasPointerEventArgs>(this, e => down = e)));

        canvas.InvokeAsync(() => canvas.Instance.Input("down", 400, 300, 0, 1, 1 | 16, "mouse", 1)).Wait();

        Assert.IsNull(down, "With Space held down, the primary button pans.");
        canvas.InvokeAsync(() => canvas.Instance.Input("up", 400, 300, 0, 0, 0, "mouse", 1)).Wait();
        canvas.InvokeAsync(() => canvas.Instance.Input("down", 600, 300, 0, 1, 1, "mouse", 2)).Wait();
        Assert.AreEqual(View.ScreenToWorld(new(600, 300)), down!.World);
        Assert.IsTrue(down.ShiftKey);
    }

    [TestMethod]
    public void WheelZoomsAndTellsTheParentWhenItSettles()
    {
        using var context = Context();
        Viewport? reported = null;
        var canvas = context.Render<DrawingCanvas>(p => p
            .Add(c => c.Viewport, View)
            .Add(c => c.ViewportChanged, EventCallback.Factory.Create<Viewport>(this, v => reported = v)));

        canvas.InvokeAsync(() => canvas.Instance.Wheel(400, 300, -100, 0)).Wait();

        Assert.IsGreaterThan(View.Scale, reported!.Scale);
        Assert.AreEqual(View.Center, reported.Center, "Zoomed at the canvas's centre, which stays in place.");
    }

    [TestMethod]
    public void CtrlClickReachesTheToolsAndCtrlDragPans()
    {
        using var context = Context();
        var downs = new List<CanvasPointerEventArgs>();
        var ups = 0;
        Viewport? reported = null;
        var canvas = context.Render<DrawingCanvas>(p => p
            .Add(c => c.Viewport, View)
            .Add(c => c.OnPointerDown, EventCallback.Factory.Create<CanvasPointerEventArgs>(this, e => downs.Add(e)))
            .Add(c => c.OnPointerUp, EventCallback.Factory.Create<CanvasPointerEventArgs>(this, _ => ups++))
            .Add(c => c.ViewportChanged, EventCallback.Factory.Create<Viewport>(this, v => reported = v)));

        canvas.InvokeAsync(() => canvas.Instance.Input("down", 400, 300, 0, 1, 2, "mouse", 1)).Wait();
        Assert.IsEmpty(downs, "Undecided until dragged or released.");
        canvas.InvokeAsync(() => canvas.Instance.Input("up", 400, 300, 0, 0, 2, "mouse", 1)).Wait();
        Assert.HasCount(1, downs);
        Assert.AreEqual(1, ups);
        Assert.IsTrue(downs[0].CtrlKey, "A Ctrl click, which adds to the selection.");

        canvas.InvokeAsync(() => canvas.Instance.Input("down", 400, 300, 0, 1, 2, "mouse", 2)).Wait();
        var move = canvas.InvokeAsync(() => canvas.Instance.Input("move", 460, 300, 0, 1, 2, "mouse", 2));
        canvas.InvokeAsync(() => canvas.Instance.Input("up", 460, 300, 0, 0, 2, "mouse", 2)).Wait();
        move.Wait();
        Assert.HasCount(1, downs, "A drag pans; the tools get nothing.");
        Assert.AreEqual(View.Center.X - 60 / View.Scale, reported!.Center.X, Precision);
    }

    // A view made for another size than the canvas has, e.g. fitted before the canvas was measured, gets the real size, so
    // that the drawing shown and the view that zooming is worked out with agree: the point under the pointer stays put.
    [TestMethod]
    public void ViewForAnotherSizeGetsTheCanvasSizeAndZoomKeepsThePointUnderThePointer()
    {
        using var context = Context();
        var view = View;
        var canvas = context.Render<DrawingCanvas>(p => p
            .Add(c => c.Viewport, view)
            .Add(c => c.ViewportChanged, EventCallback.Factory.Create<Viewport>(this, v => view = v)));
        canvas.InvokeAsync(() => canvas.Instance.Resized(1000, 500)).Wait();

        canvas.Render(p => p.Add(c => c.Viewport, View with { Center = new(3000, 0), Width = 800, Height = 400 }));

        Assert.AreEqual((1000.0, 500.0), (view.Width, view.Height), "The canvas's own size.");
        Assert.AreEqual(new Point(3000, 0), view.Center, "Centre and scale kept.");
        var pointer = new Point(900, 100);
        var under = view.ScreenToWorld(pointer);
        canvas.InvokeAsync(() => canvas.Instance.Wheel(pointer.X, pointer.Y, -100, 0)).Wait();
        Assert.IsTrue(view.ScreenToWorld(pointer).IsCloseTo(under), $"{view.ScreenToWorld(pointer)} should stay at {under}.");
    }

    // A grid of 10 mm from a corner at (-250, 300): its lines start there, and it is shown as long as it isn't too fine.
    [TestMethod]
    public void GridStartsAtItsOriginWithTheGivenSpacing()
    {
        using var context = Context();
        var canvas = context.Render<DrawingCanvas>(p => p
            .Add(c => c.Viewport, View with { Scale = 1 })
            .Add(c => c.GridSpacing, 10.0)
            .Add(c => c.GridOrigin, new Point(-250, 300)));

        var pattern = canvas.Find("pattern.drawing-grid");
        Assert.AreEqual("10", pattern.GetAttribute("width"));
        Assert.AreEqual(("-250", "-300"), (pattern.GetAttribute("x"), pattern.GetAttribute("y")), "SVG Y points down.");

        canvas.Render(p => p.Add(c => c.Viewport, View with { Scale = 0.1 }));
        Assert.AreNotEqual("10", canvas.Find("pattern.drawing-grid").GetAttribute("width"), "1 px between lines is too fine to show.");
    }
}
