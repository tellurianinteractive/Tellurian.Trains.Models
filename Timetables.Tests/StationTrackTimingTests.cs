namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// A train runs a station track at the lower of its own speed and the track's speed limit, and that time is split at the
/// station's midpoint between the leg arriving at the station and the leg departing from it.
/// </summary>
/// <remarks>
/// With the default settings (fast clock 5, 100 km/h mapped to 0.25 m/s and 60 km/h or slower to 0.15 m/s) a 3 m stretch
/// at 100 km/h takes 1 fast-clock minute, a 2 m main track at 100 km/h 2/3 of a minute, and a 6 m siding limited to
/// 40 km/h 3 1/3 minutes.
/// </remarks>
[TestClass]
public sealed class StationTrackTimingTests
{
    private const double Tolerance = 0.001;
    private static readonly TimeAndSpeedSettings Settings = new();

    private static (Train Train, TrackStretch Stretch, StationTrack Main, StationTrack Siding) Create()
    {
        var a = new Station(1, "Alpha", "A");
        var b = new Station(2, "Beta", "B");
        var main = new StationTrack(21, "1") { Length = 2 };
        var siding = new StationTrack(22, "2", isMain: false, isScheduled: true) { Length = 6, SpeedLimit = 40 };
        b.Add(main);
        b.Add(siding);
        var stretch = new TrackStretch(1, a, b, 3);
        var train = new Train(1, 101) { MaxSpeed = 100 };
        return (train, stretch, main, siding);
    }

    [TestMethod]
    public void AMainTrackWithoutALimitIsRunAtTheStretchSpeed()
    {
        var (train, stretch, main, _) = Create();

        Assert.AreEqual(2.0 / 3, train.StationTrackTravelMinutes(main, stretch, Settings), Tolerance);
    }

    [TestMethod]
    public void ASidingIsRunAtItsOwnLimit()
    {
        var (train, stretch, _, siding) = Create();

        Assert.AreEqual(40, train.EffectiveScaleSpeed(siding, stretch));
        Assert.AreEqual(10.0 / 3, train.StationTrackTravelMinutes(siding, stretch, Settings), Tolerance);
    }

    [TestMethod]
    public void ALimitAboveTheTrainsSpeedDoesNotSpeedItUp()
    {
        var (train, stretch, main, _) = Create();
        main.SpeedLimit = 200;

        Assert.AreEqual(100, train.EffectiveScaleSpeed(main, stretch));
    }

    [TestMethod]
    public void ALegIntoASlowSidingTakesLongerThanOneIntoTheMainTrack()
    {
        var (train, stretch, main, siding) = Create();

        // 1 + 1/3 + 1/3 rounds to 2; 1 + 1/3 + 5/3 is 3.
        Assert.AreEqual(2, train.ScheduledLegMinutes(stretch, Settings, false, false, main, main));
        Assert.AreEqual(3, train.ScheduledLegMinutes(stretch, Settings, false, false, main, siding));
    }

    [TestMethod]
    public void ALegCountsOnlyThePartOfEachTrackOnItsOwnSideOfTheMidpoint()
    {
        var (train, stretch, _, siding) = Create();

        // Leaving the origin from the siding: half of 3 1/3 after the midpoint, so 1 + 5/3 rounds to 3, plus the
        // minute for standing still at the start.
        Assert.AreEqual(4, train.ScheduledLegMinutes(stretch, Settings, standsAtStart: true, standsAtEnd: false, siding, null));
        Assert.AreEqual(StationTrackTiming.DefaultMidpoint, StationTrackTiming.ArrivingShare(siding));
        Assert.AreEqual(1, StationTrackTiming.ArrivingShare(siding) + StationTrackTiming.DepartingShare(siding), Tolerance);
    }

    [TestMethod]
    public void ATrackWithoutALengthAddsNothing()
    {
        var (train, stretch, main, siding) = Create();
        main.Length = 0;
        siding.Length = 0;

        Assert.AreEqual(
            train.ScheduledLegMinutes(stretch, Settings, true, true),
            train.ScheduledLegMinutes(stretch, Settings, true, true, main, siding));
    }
}
