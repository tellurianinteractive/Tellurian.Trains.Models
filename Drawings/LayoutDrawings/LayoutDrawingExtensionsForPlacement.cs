using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// Places the modules of a <see cref="LayoutDrawing"/> in its locality (<c>LayoutsLayerSurvey.md</c> 2.8, the engine): each
/// connected group from its <see cref="Anchor"/>, module by module across the joints of its lines, with the tracks in line
/// (<see cref="ModuleGeometry.JoinPose"/>, <see cref="Join.PlacementFor"/>). A <see cref="Line.EndAt"/> joint doesn't place a module: it closes a loop or a
/// rejoining line, and its gap is measured (<see cref="Join.Gap"/>).
/// </summary>
public static class LayoutDrawingExtensionsForPlacement
{
    extension(LayoutDrawing plan)
    {
        /// <summary>Where every module stands, the closure gaps, the joints, and the problems found. Nothing is changed.</summary>
        public LayoutPlacement Placement()
        {
            var layout = plan.Layout;
            var log = new LineProblemLog();
            var joins = new LineJoins(layout, log);
            var placements = new Dictionary<int, Transform>();
            foreach (var mainLine in layout.MainLines) PlaceGroup(plan, joins, log, mainLine, placements);
            var closures = Closures(plan, joins, log, placements);
            var joints = LineJoints.JointChecks(layout, joins);
            foreach (var joint in joints)
            {
                if (joint.Fit?.Fit == JointFit.Incompatible) log.Report(new(LineProblemCode.JointDoesNotFit, joint.First.ModuleId, joint.First.Place));
                if (joint.Alignment is { IsAligned: false }) log.Report(new(LineProblemCode.JointTracksDoNotAlign, joint.First.ModuleId, joint.First.Place));
                if (joint.HeightStep is double step && Math.Abs(step) > plan.Settings.Height) log.Report(new(LineProblemCode.HeightStepTooLarge, joint.First.ModuleId, joint.First.Place));
            }
            return new([.. placements.Select(p => new ModulePlacement(p.Key, p.Value))], closures, joints, log.Problems);
        }
    }

    /// <summary>Places the group of <paramref name="mainLine"/> from its anchor, across every joint that isn't closing.</summary>
    private static void PlaceGroup(LayoutDrawing plan, LineJoins joins, LineProblemLog log, Line mainLine, Dictionary<int, Transform> placements)
    {
        var modules = plan.Layout.GroupOf(mainLine).SelectMany(l => l.Entries).Select(e => e.ModuleId).Distinct().ToList();
        if (plan.FindAnchor(mainLine.Id) is { } anchor && modules.Contains(anchor.ModuleId) && joins.Modules.ContainsKey(anchor.ModuleId))
        {
            placements[anchor.ModuleId] = Transform.FromPose(anchor.Pose);
            var queue = new Queue<int>([anchor.ModuleId]);
            while (queue.TryDequeue(out var moduleId))
            {
                foreach (var place in LineJoins.ExitsOf(joins.Modules[moduleId]))
                {
                    var exit = ExitReference.To(moduleId, place);
                    if (!joins.TryGet(exit, out var join) || join.IsClosing || placements.ContainsKey(join.Other.ModuleId)) continue;
                    if (JoinPose(plan, joins, exit) is not { } from)
                    {
                        log.Report(new(LineProblemCode.ExitNotDrawn, exit.ModuleId, exit.Place));
                        continue;
                    }
                    if (JoinPose(plan, joins, join.Other) is not { } to)
                    {
                        log.Report(new(LineProblemCode.ExitNotDrawn, join.Other.ModuleId, join.Other.Place));
                        continue;
                    }
                    placements[join.Other.ModuleId] = Join.PlacementFor(placements[moduleId].Apply(from), to);
                    queue.Enqueue(join.Other.ModuleId);
                }
            }
        }
        foreach (var moduleId in modules.Where(id => !placements.ContainsKey(id) && joins.Modules.ContainsKey(id)))
            log.Report(new(LineProblemCode.ModuleNotPlaced, moduleId));
    }

    private static List<ClosureCheck> Closures(LayoutDrawing plan, LineJoins joins, LineProblemLog log, Dictionary<int, Transform> placements)
    {
        var closures = new List<ClosureCheck>();
        foreach (var (first, join) in joins.Forward.Where(j => j.Value.IsClosing))
        {
            var second = join.Other;
            if (!placements.TryGetValue(first.ModuleId, out var a) || !placements.TryGetValue(second.ModuleId, out var b)) continue;
            if (JoinPose(plan, joins, first) is not { } poseA || JoinPose(plan, joins, second) is not { } poseB) continue;
            var gap = Join.Gap(a.Apply(poseA), b.Apply(poseB));
            var isWithin = gap.IsWithin(plan.Settings.JointGap, plan.Settings.JointAngle);
            if (!isWithin) log.Report(new(LineProblemCode.ClosureGapTooLarge, first.ModuleId, first.Place));
            closures.Add(new(first, second, gap, isWithin));
        }
        return closures;
    }

    /// <summary>Where the module is joined at the exit, in its drawing; null when the drawing has no such exit.</summary>
    private static Pose? JoinPose(LayoutDrawing plan, LineJoins joins, ExitReference exit) =>
        joins.Modules[exit.ModuleId].Module.Drawing is var drawing && exit.Place.In(drawing) is { } drawn ? ModuleGeometry.JoinPose(drawing, drawn, plan.Layout.FindEndProfile) : null;
}
