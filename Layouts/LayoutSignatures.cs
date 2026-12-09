namespace Tellurian.Trains.Models.Layouts;

/// <summary>
/// Whether a signature is already taken by an operation location of a layout.
/// </summary>
/// <remarks>
/// Locations are told apart by their signatures (<see cref="OperationLocation.Equals(OperationLocation?)"/>), so
/// two sharing one would be one and the same location wherever they are compared. Signatures are compared as a
/// person reads them: without the surrounding spaces and regardless of case.
/// </remarks>
public static class LayoutSignatureExtensions
{
    extension(Layout layout)
    {
        /// <summary>
        /// Whether an operation location other than <paramref name="except"/> already has
        /// <paramref name="signature"/>. A blank signature is never in use: it is missing, not repeated.
        /// </summary>
        /// <param name="signature">The signature to look for.</param>
        /// <param name="except">The location being given the signature, which may already have it; null when
        /// the signature is for a location not yet in the layout.</param>
        public bool IsSignatureInUse(string? signature, OperationLocation? except = null)
        {
            var wanted = signature?.Trim();
            if (string.IsNullOrEmpty(wanted)) return false;
            return layout.OperationLocations.Any(location =>
                !ReferenceEquals(location, except) &&
                wanted.Equals(location.Signature.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }
}
