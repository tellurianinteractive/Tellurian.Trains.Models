namespace Tellurian.Trains.Models.Drawings;

/// <summary>The joints of the lines of a <see cref="LayoutDrawingContent"/> and how each works out (<c>LayoutsLayerSurvey.md</c> 2.8, 2.10).</summary>
public static class LineJoints
{
    extension(LayoutDrawingContent layout)
    {
        /// <summary>
        /// Every joint of the lines once, seen from the exit the line runs from, with the fit of its ends, its join method
        /// and its height step. Joints that name a module or exit that doesn't exist are left out.
        /// </summary>
        public IReadOnlyList<JointCheck> JointChecks() => JointChecks(layout, new LineJoins(layout, new LineProblemLog()));
    }

    internal static IReadOnlyList<JointCheck> JointChecks(LayoutDrawingContent layout, LineJoins joins) =>
        [.. joins.Forward.Select(j => Check(layout, joins, j.Key, j.Value))];

    private static JointCheck Check(LayoutDrawingContent layout, LineJoins joins, ExitReference first, LineJoin join)
    {
        var second = join.Other;
        var drawingA = joins.Modules[first.ModuleId].Module.Drawing;
        var drawingB = joins.Modules[second.ModuleId].Module.Drawing;
        var exitA = first.Place.In(drawingA);
        var exitB = second.Place.In(drawingB);
        var profileA = exitA?.EndProfileFrom(layout.FindEndProfile);
        var profileB = exitB?.EndProfileFrom(layout.FindEndProfile);
        var hasFit = profileA is not null && profileB is not null;
        return new()
        {
            First = first,
            Second = second,
            LineId = join.LineId,
            IsClosing = join.IsClosing,
            Fit = !hasFit
                ? null
                : JointFitEvaluator.Evaluate(
                    profileA!, exitA!.Orientation, ModuleGeometry.PlateSpan(drawingA, exitA),
                    profileB!, exitB!.Orientation, ModuleGeometry.PlateSpan(drawingB, exitB),
                    layout.Overrides, layout.EffectiveFitTolerances, layout.Rails,
                    exitA.EffectiveRailSystems(profileA), exitB.EffectiveRailSystems(profileB)),
            Alignment = hasFit || exitA is null || exitB is null
                ? null
                : TrackAlignment.Of((drawingA, exitA), profileA, (drawingB, exitB), profileB, layout.EffectiveFitTolerances.Joint),
            Decision = layout.FindJoint(first, second),
            HeightStep = exitA is null || exitB is null
                ? null
                : RailTop(layout, exitB, second.ModuleId) - RailTop(layout, exitA, first.ModuleId),
        };
    }

    /// <summary>The rail top at <paramref name="exit"/> as set up: the exit's offset plus the module's leg adjustment, mm.</summary>
    private static double RailTop(LayoutDrawingContent layout, ModuleExit exit, int moduleId) =>
        exit.RailTopOffset + (layout.FindEntry(moduleId)?.LegAdjustment ?? 0);
}
