using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// Classifies how two module ends with end profiles fit (spec §3.2, decided 2026-12-14). End A's drawing, as built at its exit, is
/// mirrored and laid over end B's, aligned on rail top and the middle of the tracks, as the modules are joined
/// (<see cref="ModuleGeometry.JoinPose"/>): the tracks needn't be in the middle of their end profiles, so end profiles of any two
/// widths can meet. In that position three things are compared:
/// <list type="number">
/// <item>the screw holes: at least two must line up, so that the ends can be bolted together;</item>
/// <item>the landscape: the ground lines must agree where both ends are, and the narrower end must be within the wider one, so that
/// two equal ends turned against each other, each sticking out on its own side, don't match;</item>
/// <item>the tracks: as many, with the same distances centre to centre and the same gauge.</item>
/// </list>
/// All three: <see cref="JointFit.Fits"/>. Without the landscape: <see cref="JointFit.FitsWithMismatch"/>. Without the screw holes:
/// <see cref="JointFit.FitsWithClamps"/>. Without the tracks: <see cref="JointFit.Incompatible"/>. What isn't known, since an end profile
/// lacks it, isn't fulfilled. A catalogue override replaces the result.
/// </summary>
public static class JointFitEvaluator
{
    /// <summary>Evaluates how end A and end B fit, each in its profile orientation at its exit; the first of <paramref name="overrides"/> that applies to the pair replaces the rule result.</summary>
    public static JointFitResult Evaluate(
        EndProfile a, ProfileOrientation orientationA,
        EndProfile b, ProfileOrientation orientationB,
        IEnumerable<EndProfileCompatibilityOverride>? overrides = null,
        FitTolerances? tolerances = null) =>
        Evaluate(a, orientationA, null, b, orientationB, null, overrides, tolerances);

    /// <summary>
    /// Evaluates how end A and end B fit, each in its profile orientation at its exit and placed on its end plate: only the
    /// stretch where both plates are (<paramref name="plateA"/> and <paramref name="plateB"/>, each in its profile's end view
    /// X as built at its exit; null for all of the profile) is compared. The tracks are compared wherever they are.
    /// The rail systems are the module ends', not the end profiles' (decision 22 of <c>CrossAppReview.md</c>): ends wired for
    /// <paramref name="railSystemsA"/> and <paramref name="railSystemsB"/> (<see cref="ModuleExit.EffectiveRailSystems"/>)
    /// that share none, or an end that the layout's <paramref name="rails"/> doesn't take, is a difference in
    /// <see cref="FitDifferences.RailSystem"/>. Rail systems not given aren't checked.
    /// </summary>
    public static JointFitResult Evaluate(
        EndProfile a, ProfileOrientation orientationA, PlateSpan? plateA,
        EndProfile b, ProfileOrientation orientationB, PlateSpan? plateB,
        IEnumerable<EndProfileCompatibilityOverride>? overrides = null,
        FitTolerances? tolerances = null,
        LayoutRails? rails = null,
        IReadOnlyCollection<RailSystem>? railSystemsA = null,
        IReadOnlyCollection<RailSystem>? railSystemsB = null)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        tolerances ??= FitTolerances.Default;
        // A faces B: mirrored, and so is its plate, and moved so that the tracks meet. Where the plates meet is where both are.
        var fullB = b.Oriented(orientationB);
        var mirroredA = a.Oriented(orientationA).MirroredX();
        var offset = MiddleOfTracks(fullB) - MiddleOfTracks(mirroredA);
        var fullA = Moved(mirroredA, offset);
        var movedPlateA = plateA?.MirroredX() is { } span ? new PlateSpan(span.From + offset, span.To + offset) : default(PlateSpan?);
        var meeting = PlateSpan.Intersect(movedPlateA, plateB);
        var facingA = fullA.ClippedTo(meeting);
        var endB = fullB.ClippedTo(meeting);

        var differences = EndProfileComparison.CompareTracks(facingA.Tracks, endB.Tracks, tolerances.Joint);
        railSystemsA ??= [];
        railSystemsB ??= [];
        if (!LayoutRails.CanJoin(railSystemsA, railSystemsB) || (rails is not null && !(rails.Allows(railSystemsA) && rails.Allows(railSystemsB))))
            differences |= FitDifferences.RailSystem;

        IReadOnlyList<int> unmatchedA = [];
        IReadOnlyList<int> unmatchedB = [];
        // Only mandatory joint bolt holes can be relied on: a module may be built without the optional ones.
        var boltsA = MandatoryJointBoltIndexes(facingA);
        var boltsB = MandatoryJointBoltIndexes(endB);
        if (boltsA.Count > 0 && boltsB.Count > 0)
        {
            var match = EndProfileComparison.MatchScrewHoles([.. boltsA.Select(i => facingA.ScrewHoles[i])], [.. boltsB.Select(i => endB.ScrewHoles[i])], tolerances.Joint);
            unmatchedA = [.. match.UnmatchedFirst.Select(i => boltsA[i])];
            unmatchedB = [.. match.UnmatchedSecond.Select(i => boltsB[i])];
            if (match.Pairs.Count < tolerances.MinimumBoltedScrewHoles)
                differences |= FitDifferences.ScrewHoles;
        }
        else if (!string.IsNullOrWhiteSpace(a.ScrewHolePattern) && !string.IsNullOrWhiteSpace(b.ScrewHolePattern))
        {
            if (!string.Equals(a.ScrewHolePattern.Trim(), b.ScrewHolePattern.Trim(), StringComparison.OrdinalIgnoreCase))
                differences |= FitDifferences.ScrewHoles;
        }
        else
        {
            differences |= FitDifferences.ScrewHolesUnknown;
        }

        var groundLineDeviation = default(ShapeDeviation?);
        if (facingA.GroundLine is not null && endB.GroundLine is not null)
        {
            groundLineDeviation = EndProfileComparison.CompareGroundLines(facingA.GroundLine, endB.GroundLine, tolerances.Landscape / 4);
            if (groundLineDeviation is not { } deviation || !deviation.IsWithin(tolerances.Landscape) || !IsOneWithinTheOther(Extent(fullA, movedPlateA), Extent(fullB, plateB), tolerances.Landscape))
                differences |= FitDifferences.GroundLine;
        }
        else
        {
            differences |= FitDifferences.GroundLineUnknown;
        }

        if (facingA.Outline is not null && endB.Outline is not null &&
            !ShapeComparison.IsWithin(facingA.Outline.Tessellate(), endB.Outline.Tessellate(), tolerances.Joint, tolerances.Joint / 2))
            differences |= FitDifferences.Outline;

        var ruleFit =
            (differences & FitDifferences.Tracks) != 0 ? JointFit.Incompatible :
            (differences & (FitDifferences.ScrewHoles | FitDifferences.ScrewHolesUnknown)) != 0 ? JointFit.FitsWithClamps :
            (differences & (FitDifferences.GroundLine | FitDifferences.GroundLineUnknown)) != 0 ? JointFit.FitsWithMismatch :
            JointFit.Fits;

        var applied = overrides?.FirstOrDefault(o => o.Applies(a.Id, b.Id));
        return new()
        {
            Fit = applied?.Fit ?? ruleFit,
            RuleFit = ruleFit,
            Differences = differences,
            Override = applied,
            UnmatchedScrewHolesA = unmatchedA,
            UnmatchedScrewHolesB = unmatchedB,
            GroundLineDeviation = groundLineDeviation,
        };
    }

    /// <summary>The middle between the outermost tracks; 0 without tracks.</summary>
    private static double MiddleOfTracks(EndProfile profile) =>
        profile.Tracks.Count == 0 ? 0 : (profile.Tracks.Min(t => t.Offset) + profile.Tracks.Max(t => t.Offset)) / 2;

    private static EndProfile Moved(EndProfile profile, double offset)
    {
        if (Math.Abs(offset) < Tolerance.Length) return profile;
        var movement = new Transform(Angle.Zero, new Vector(offset, 0));
        PathDrawing? MovedPath(PathDrawing? path) => path is null ? null : PathDrawing.From(path.ToPath().Transformed(movement));
        return profile.With(p =>
        {
            p.Plate = null;
            p.Outline = MovedPath(profile.Outline);
            p.GroundLine = MovedPath(profile.GroundLine);
            p.Tracks = [.. profile.Tracks.Select(t => t.With(m => m.Offset = t.Offset + offset))];
            p.ScrewHoles = [.. profile.ScrewHoles.Select(h => h with { Center = movement.Apply(h.Center) })];
        });
    }

    /// <summary>From side to side of an end, as far as it is on its end plate; null when its shape isn't drawn.</summary>
    private static PlateSpan? Extent(EndProfile profile, PlateSpan? plate)
    {
        if ((profile.Outline ?? profile.GroundLine)?.Tessellate().Bounds is not { IsEmpty: false } bounds) return null;
        var extent = new PlateSpan(bounds.Min.X, bounds.Max.X);
        return plate is { } given ? extent.Intersect(given) : extent;
    }

    private static bool IsOneWithinTheOther(PlateSpan? first, PlateSpan? second, double tolerance) =>
        first is not { } a || second is not { } b || a.From >= b.From - tolerance && a.To <= b.To + tolerance || b.From >= a.From - tolerance && b.To <= a.To + tolerance;

    /// <summary>The indexes in <see cref="EndProfile.ScrewHoles"/> of the mandatory joint bolt holes of <paramref name="profile"/>.</summary>
    private static List<int> MandatoryJointBoltIndexes(EndProfile profile) =>
        [.. profile.ScrewHoles.Select((hole, index) => (hole, index)).Where(h => h.hole.IsMandatoryJointBolt).Select(h => h.index)];
}
