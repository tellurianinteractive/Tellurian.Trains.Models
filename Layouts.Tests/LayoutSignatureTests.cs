namespace Tellurian.Trains.Models.Layouts.Tests;

/// <summary>
/// Covers whether a signature is already taken by an operation location of a layout.
/// </summary>
[TestClass]
public class LayoutSignatureTests
{
    [TestMethod]
    public void ASignatureAnotherLocationHasIsInUseWhateverItsCaseAndSpaces()
    {
        var layout = LayoutWith(out _, out _);

        Assert.IsTrue(layout.IsSignatureInUse(" g "));
    }

    [TestMethod]
    public void TheLocationBeingEditedMayKeepItsOwnSignature()
    {
        var layout = LayoutWith(out var göteborg, out _);

        Assert.IsFalse(layout.IsSignatureInUse("G", except: göteborg));
    }

    [TestMethod]
    public void AnotherLocationsSignatureIsInUseForTheOneBeingEdited()
    {
        var layout = LayoutWith(out _, out var bruket);

        Assert.IsTrue(layout.IsSignatureInUse("G", except: bruket));
    }

    [TestMethod]
    public void AFreeOrBlankSignatureIsNotInUse()
    {
        var layout = LayoutWith(out _, out _);

        Assert.IsFalse(layout.IsSignatureInUse("Snu"));
        Assert.IsFalse(layout.IsSignatureInUse("  "));
        Assert.IsFalse(layout.IsSignatureInUse(null));
    }

    private static Layout LayoutWith(out Station göteborg, out Station bruket)
    {
        var layout = new Layout();
        göteborg = new Station(1, "Göteborg", "G");
        bruket = new Station(2, "Bruket", "Bru");
        layout.OperationLocations.Add(göteborg);
        layout.OperationLocations.Add(bruket);
        return layout;
    }
}
