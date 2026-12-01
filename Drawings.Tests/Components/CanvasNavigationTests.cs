namespace Tellurian.Trains.Models.Drawings.Components.Tests;

/// <summary>Pan and zoom gestures in a canvas of 800 × 600 px at 1 px/mm, centred on the origin.</summary>
[TestClass]
public sealed class CanvasNavigationTests
{
    private static readonly Viewport View = new() { Center = Point.Origin, Scale = 1, Width = 800, Height = 600 };

    [TestMethod]
    public void MiddleButtonDragPansAndTheDrawingFollowsThePointer()
    {
        var navigation = new CanvasNavigation(panWithPrimaryButton: false);

        Assert.AreEqual(CanvasPress.Gesture, navigation.Down(1, new(100, 100), 1, "mouse", CanvasModifiers.None));
        var moved = navigation.Move(1, new(150, 80), View)!;
        Assert.AreEqual(CanvasPress.Gesture, navigation.Up(1));

        Assert.AreEqual(new Point(-50, -20), moved.Center, "Dragged 50 px right and 20 px up: the view moves the other way.");
        Assert.IsFalse(navigation.IsGesture);
    }

    [TestMethod]
    public void PrimaryButtonIsForTheToolsInAnEditor()
    {
        var navigation = new CanvasNavigation(panWithPrimaryButton: false);

        Assert.AreEqual(CanvasPress.Tool, navigation.Down(1, new(100, 100), 0, "mouse", CanvasModifiers.None));
        Assert.IsNull(navigation.Move(1, new(150, 80), View));
        Assert.AreEqual(CanvasPress.Tool, navigation.Up(1));
    }

    [TestMethod]
    public void CtrlDragPansFromWhereItWasPressed()
    {
        var navigation = new CanvasNavigation(panWithPrimaryButton: false);

        Assert.AreEqual(CanvasPress.Undecided, navigation.Down(1, new(100, 100), 0, "mouse", CanvasModifiers.Ctrl));
        Assert.IsNull(navigation.Move(1, new(102, 100), View), "Less than the drag threshold: still undecided.");
        var moved = navigation.Move(1, new(130, 100), View)!;

        Assert.AreEqual(new Point(-30, 0), moved.Center, "The whole drag from the press, not only beyond the threshold.");
        Assert.AreEqual(CanvasPress.Gesture, navigation.Up(1));
    }

    [TestMethod]
    public void CtrlClickWithoutDraggingIsAClickForTheTools()
    {
        var navigation = new CanvasNavigation(panWithPrimaryButton: false);

        navigation.Down(1, new(100, 100), 0, "mouse", CanvasModifiers.Ctrl);
        navigation.Move(1, new(101, 101), View);

        Assert.AreEqual(CanvasPress.Click, navigation.Up(1), "Ctrl+click still adds to the selection.");
    }

    [TestMethod]
    public void SpaceMakesThePrimaryButtonPan() =>
        Assert.AreEqual(CanvasPress.Gesture, new CanvasNavigation(false).Down(1, new(100, 100), 0, "mouse", CanvasModifiers.Space));

    [TestMethod]
    public void PrimaryButtonAndFingerPanInAReadOnlyView()
    {
        Assert.AreEqual(CanvasPress.Gesture, new CanvasNavigation(true).Down(1, new(100, 100), 0, "mouse", CanvasModifiers.None));
        Assert.AreEqual(CanvasPress.Gesture, new CanvasNavigation(true).Down(1, new(100, 100), 0, "touch", CanvasModifiers.None));
    }

    [TestMethod]
    public void TwoFingersPinchToZoom()
    {
        var navigation = new CanvasNavigation(panWithPrimaryButton: true);
        navigation.Down(1, new(300, 300), 0, "touch", CanvasModifiers.None);
        Assert.AreEqual(CanvasPress.Gesture, navigation.Down(2, new(500, 300), 0, "touch", CanvasModifiers.None), "The second finger starts a pinch.");

        var pinched = navigation.Move(2, new(700, 300), View)!;

        Assert.IsGreaterThan(View.Scale, pinched.Scale, "Fingers apart zoom in.");
        Assert.AreEqual(CanvasPress.Gesture, navigation.Up(2));
    }

    [TestMethod]
    public void WheelZoomsAtThePointerWhichStaysInPlace()
    {
        var pointer = new Point(600, 150);
        var under = View.ScreenToWorld(pointer);

        var zoomedIn = CanvasNavigation.Wheel(View, pointer, -100, 0);
        var zoomedOut = CanvasNavigation.Wheel(View, pointer, 100, 0);

        Assert.IsGreaterThan(View.Scale, zoomedIn.Scale, "Turned away from you, it zooms in.");
        Assert.IsLessThan(View.Scale, zoomedOut.Scale, "Turned towards you, it zooms out.");
        Assert.IsTrue(zoomedIn.ScreenToWorld(pointer).IsCloseTo(under));
        Assert.IsTrue(zoomedOut.ScreenToWorld(pointer).IsCloseTo(under));
    }

    [TestMethod]
    public void WheelInLinesZoomsAsFarAsInPixels() =>
        Assert.AreEqual(CanvasNavigation.Wheel(View, new(400, 300), 3 * CanvasNavigation.LineHeight, 0).Scale,
            CanvasNavigation.Wheel(View, new(400, 300), 3, 1).Scale, Precision);

    [TestMethod]
    public void SidewaysScrollDoesNotMoveTheView() => Assert.AreEqual(View, CanvasNavigation.Wheel(View, new(400, 300), 0, 0));

    [TestMethod]
    public void CursorIsAHandWhenADragPans()
    {
        var navigation = new CanvasNavigation(panWithPrimaryButton: false);
        Assert.IsNull(navigation.Cursor(CanvasModifiers.None), "The editor's own.");
        Assert.AreEqual("grab", navigation.Cursor(CanvasModifiers.Ctrl));
        Assert.AreEqual("grab", navigation.Cursor(CanvasModifiers.Space));

        navigation.Down(1, new(100, 100), 1, "mouse", CanvasModifiers.None);
        Assert.AreEqual("grabbing", navigation.Cursor(CanvasModifiers.None));
        Assert.AreEqual("grab", new CanvasNavigation(panWithPrimaryButton: true).Cursor(CanvasModifiers.None), "A read-only view pans with any drag.");
    }
}
