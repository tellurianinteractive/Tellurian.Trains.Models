namespace Tellurian.Trains.Models.Timetables.Tests;

/// <summary>
/// A branch line worked by a train controller: Mike (manned) — Juliet (manned junction) — Bravo — Charlie — Echo, the
/// last three unmanned stations worked by the train controller Zulu. Train 1 runs Mike–Echo, standing at Juliet and
/// Bravo and running through Charlie; train 2 runs back Echo–Mike, standing at Charlie and running through Bravo.
/// Optionally with one more location (<see cref="Inserted"/>), such as a halt or a block post, after one of the
/// stations.
/// </summary>
internal sealed record TrainControllerBranch(Plan Plan, Station Mike, Station Juliet, Station Bravo, Station Charlie, Station Echo, TrainController Zulu)
{
    public const int JulietPhone = 10;
    public const int ZuluPhone = 12;

    /// <summary>The location inserted into the line, if any.</summary>
    public OperationLocation? Inserted { get; init; }

    public Timetable Timetable => Plan.Timetable;

    public Train Down => Timetable.Trains.Single(t => t.Number == 1);

    public Train Up => Timetable.Trains.Single(t => t.Number == 2);

    /// <param name="withTrains">Whether trains 1 and 2 are added.</param>
    /// <param name="withController">Whether Zulu works Bravo, Charlie and Echo.</param>
    /// <param name="inserted">A location inserted into the line after the station with index <c>After</c>
    /// (0 = Mike); its id must be above 5.</param>
    public static TrainControllerBranch Create(bool withTrains = true, bool withController = true, (OperationLocation Location, int After)? inserted = null)
    {
        var layout = new Layout { Name = "Branch" };
        var mike = (Station)layout.Add(new Station(1, "Mike", "M") { IsManned = true });
        var juliet = (Station)layout.Add(new Station(2, "Juliet", "J") { IsManned = true });
        var bravo = (Station)layout.Add(new Station(3, "Bravo", "B"));
        var charlie = (Station)layout.Add(new Station(4, "Charlie", "C"));
        var echo = (Station)layout.Add(new Station(5, "Echo", "E"));
        List<OperationLocation> all = [mike, juliet, bravo, charlie, echo];
        if (inserted is var (extra, after))
        {
            layout.Add(extra);
            all.Insert(after + 1, extra);
        }
        foreach (var location in all)
        {
            location.Add(new StationTrack(location.Id * 10 + 1, "1"));
            location.Add(new StationTrack(location.Id * 10 + 2, "2"));
        }
        for (var i = 0; i < all.Count - 1; i++) layout.Add(new TrackStretch(i + 1, all[i], all[i + 1], 10));

        var timetable = TestDataFactory.NewTimetable("Branch", layout);
        timetable.EnsurePlanningOf(juliet).PhoneNumber = JulietPhone;
        var zulu = timetable.CreateTrainController("Zugleiter Nebenbahn");
        zulu.PhoneNumber = ZuluPhone;
        if (withController)
        {
            foreach (var station in new[] { bravo, charlie, echo }) Assert.IsTrue(timetable.SetTrainController(station, zulu));
        }
        timetable.DispatchStretches = timetable.CreateDispatchStretches();
        var plan = Plan.Create("Branch", timetable);
        var branch = new TrainControllerBranch(plan, mike, juliet, bravo, charlie, echo, zulu) { Inserted = inserted?.Location };
        if (withTrains)
        {
            branch.Run(1, (mike, 0, 0), (juliet, 10, 12), (bravo, 20, 22), (charlie, 30, 30), (echo, 40, 40));
            branch.Run(2, (echo, 60, 60), (charlie, 70, 72), (bravo, 80, 80), (juliet, 90, 92), (mike, 100, 100));
        }
        return branch;
    }

    private static TrainCategory Category => new() { Id = 1, Name = "P", Prefix = "P" };

    // A train calling at the given locations, with (arrival, departure) in minutes after 08:00, on track 1 for the
    // first train and track 2 for the second. It stops at its first and last calls and wherever it stands; it runs
    // through a call in between with equal times.
    public Train Run(int number, params (OperationLocation Location, int Arrival, int Departure)[] calls)
    {
        var train = new Train(number, Category, number) { Category = Category, Sessions = Sessions.All };
        var id = number * 10;
        var start = Time.FromHourAndMinute(8, 0);
        for (var i = 0; i < calls.Length; i++)
        {
            var (location, arrival, departure) = calls[i];
            var track = location.Tracks.OrderBy(t => t.Number).ElementAt((number - 1) % location.Tracks.Count);
            var stops = i == 0 || i == calls.Length - 1 || arrival != departure;
            _ = train.Add(new StationCall(++id, track, start.AddMinutes(arrival), start.AddMinutes(departure)) { IsArrival = stops, IsDeparture = stops });
        }
        Timetable.Add(train);
        return train;
    }

    public static StationCall CallAt(Train train, OperationLocation location) =>
        train.Calls.Single(c => c.OperationLocation.Equals(location));
}
