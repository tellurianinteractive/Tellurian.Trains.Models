namespace Tellurian.Trains.Models.Timetables;

/// <summary>
/// The least time vehicles need between arriving with one train and departing with the next.
/// </summary>
/// <param name="Minutes">The fast-clock minutes needed; zero when no turnaround is required.</param>
/// <param name="Category">The category whose <see cref="TrainCategory.MinimumTurnaroundMinutes"/> decides;
/// null when the loco runaround does, or when no turnaround is required.</param>
public readonly record struct RequiredTurnaround(int Minutes, TrainCategory? Category)
{
    /// <summary>No turnaround is required.</summary>
    public static RequiredTurnaround None => default;

    /// <summary>Whether it is running the locomotive round its train that decides the time.</summary>
    public bool IsForLocoRunaround => Minutes > 0 && Category is null;
}

/// <summary>
/// Works out the turnaround between two trains worked by the same vehicles (rule S10): the longest of the
/// minimum turnarounds of the two trains' categories and, where the locomotive is run round, the station's
/// loco runaround time. They are never added together.
/// </summary>
public static class RequiredTurnaroundExtensions
{
    extension(Plan plan)
    {
        /// <summary>
        /// The turnaround required between two parts the same vehicles work one after the other.
        /// </summary>
        /// <remarks>
        /// None is required where the parts don't meet at one location, within one train, where the arriving
        /// train continues as the next (<see cref="Train.ShowContinuesAs"/>), or where either is a shunting
        /// task. The runaround is counted where the note about it is given: where the traction leaves the way
        /// it came, unless it is stabled or lifted off, and as the planner has said otherwise with
        /// <see cref="TractionOptions.Runaround"/>.
        /// </remarks>
        /// <param name="arriving">The part that ends with the arrival.</param>
        /// <param name="departing">The part that begins with the departure. It need not be in a schedule yet.</param>
        public RequiredTurnaround TurnaroundBetween(ScheduledTrainPart arriving, ScheduledTrainPart departing)
        {
            ArgumentNullException.ThrowIfNull(arriving);
            ArgumentNullException.ThrowIfNull(departing);
            if (!departing.From.OperationLocation.Equals(arriving.To.OperationLocation)) return RequiredTurnaround.None;
            if (arriving.Train.Id == departing.Train.Id || arriving.Train.ShowContinuesAs) return RequiredTurnaround.None;
            if (arriving.Train.IsShuntingTask || departing.Train.IsShuntingTask) return RequiredTurnaround.None;
            return plan.LongestTurnaround(arriving.Train.Category, departing.Train.Category, arriving.To.OperationLocation, plan.RunsRoundBetween(arriving, departing));
        }

        /// <summary>
        /// The turnaround required at the end of <paramref name="train"/> before its vehicles can work a
        /// return train of the same category back the way it came.
        /// </summary>
        /// <param name="train">The train to return from.</param>
        public RequiredTurnaround TurnaroundForReturn(Train train)
        {
            ArgumentNullException.ThrowIfNull(train);
            if (train.IsShuntingTask || train.Calls.Count == 0) return RequiredTurnaround.None;
            return plan.LongestTurnaround(train.Category, train.Category, train.CallsInRunOrder[^1].OperationLocation, plan.NeedsLocoRunaround(train));
        }

        private RequiredTurnaround LongestTurnaround(TrainCategory? arriving, TrainCategory? departing, OperationLocation location, bool runsRound)
        {
            var category = (departing?.MinimumTurnaroundMinutes ?? 0) > (arriving?.MinimumTurnaroundMinutes ?? 0) ? departing : arriving;
            var minimum = Math.Max(0, category?.MinimumTurnaroundMinutes ?? 0);
            var runaround = runsRound && location.HasLocoRunaroundTime
                ? plan.Timetable.Settings.TimeAndSpeed.LocoRunaroundMinutes(plan.Timetable.PlanningOf(location).Timings)
                : 0;
            if (runaround > minimum) return new(runaround, null);
            return minimum > 0 ? new(minimum, category) : RequiredTurnaround.None;
        }

        private bool RunsRoundBetween(ScheduledTrainPart arriving, ScheduledTrainPart departing)
        {
            var vehicles = arriving.Schedule?.Vehicles.ToList() ?? [];
            // A wagonset turning on a schedule of its own is not what is run round.
            if (vehicles.Count > 0 && !vehicles.Any(v => v.IsTraction)) return false;
            // Until a vehicle is assigned, only two reversible trains say that nothing has to be run round.
            var needed = plan.NeedsLocoRunaround(arriving.Train) || (vehicles.Count == 0 && !departing.Train.IsReversible);
            return needed && (arriving.TractionOptions?.Runaround ?? RunaroundMode.Automatic) switch
            {
                RunaroundMode.Always => true,
                RunaroundMode.Never => false,
                _ => arriving.ReversesInto(departing, plan),
            };
        }
    }

    extension(ScheduledTrainPart arriving)
    {
        /// <summary>The fast-clock minutes from the end of this part to the departure of the one the vehicles work next.</summary>
        internal int MinutesUntil(ScheduledTrainPart departing) =>
            (int)Math.Round((departing.From.Departure.Value - arriving.To.Arrival.Value).TotalMinutes);
    }
}
