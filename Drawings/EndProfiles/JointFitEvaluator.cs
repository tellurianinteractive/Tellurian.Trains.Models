using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// Classifies how two module ends fit (spec §3.2). End A's drawing, as built at its exit, is mirrored
/// about the centre line and laid over end B's, aligned on rail top and the centre line.
/// The rules are evaluated in order, the first match decides, and a catalogue override replaces the result.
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
        // A faces B: mirrored, and so is its plate. Where the plates meet is where both are.
        var meeting = PlateSpan.Intersect(plateA?.MirroredX(), plateB);
        var facingA = a.Oriented(orientationA).MirroredX().ClippedTo(meeting);
        var endB = b.Oriented(orientationB).ClippedTo(meeting);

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
            if (!match.IsComplete && match.Pairs.Count < tolerances.MinimumBoltedScrewHoles)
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
            if (groundLineDeviation is not { } deviation || !deviation.IsWithin(tolerances.Landscape))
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
            (differences & FitDifferences.ScrewHoles) != 0 ? JointFit.FitsWithClamps :
            (differences & FitDifferences.GroundLine) != 0 ? JointFit.FitsWithMismatch :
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

    /// <summary>The indexes in <see cref="EndProfile.ScrewHoles"/> of the mandatory joint bolt holes of <paramref name="profile"/>.</summary>
    private static List<int> MandatoryJointBoltIndexes(EndProfile profile) =>
        [.. profile.ScrewHoles.Select((hole, index) => (hole, index)).Where(h => h.hole.IsMandatoryJointBolt).Select(h => h.index)];
}
