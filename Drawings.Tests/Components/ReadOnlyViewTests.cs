using static Tellurian.Trains.Models.Layouts.LayoutPartCopying;
using System.Text.RegularExpressions;
using Tellurian.Trains.Models.Drawings.Tests;
using Views = Tellurian.Trains.Models.Drawings.Components;

namespace Tellurian.Trains.Models.Drawings.Components.Tests;

/// <summary>EX-8, NF-10: the read-only views render statically, without any JS, from the model or from a file.</summary>
[TestClass]
public sealed partial class ReadOnlyViewTests
{
    private static Catalogue Catalogue => SampleCatalogue.Instance;

    /// <summary>A plain-line module named Station, made by Module Draw's straight-and-curve template, with a public side.</summary>
    private static Module Station()
    {
        var module = TestModules.TemplateStation();
        var drawing = module.Drawing;
        var publicSide = new PublicSide { Attachment = new() { SideIndex = 0, From = 100, To = 600 } };
        return module.With(c => c.Drawing = drawing.With(edited => edited.PublicSides = [publicSide]));
    }

    private static int Count(string html, string cssClass) => ClassPattern(cssClass).Matches(html).Count;

    /// <summary>A class attribute that contains <paramref name="cssClass"/> as a whole class name.</summary>
    private static Regex ClassPattern(string cssClass) => new($"class=\"(?:[^\"]* )?{Regex.Escape(cssClass)}(?: [^\"]*)?\"");

    [TestMethod]
    public async Task EndProfileView()
    {
        var profile = Catalogue.FindEndProfile("FREMO-H0-B96", "H0")!;
        var html = await StaticRendering.RenderAsync<EndProfileView>(new Dictionary<string, object?>
        {
            [nameof(Views.EndProfileView.Profile)] = profile,
            [nameof(Views.EndProfileView.RailTopText)] = "RÖK",
        });
        Assert.AreEqual(1, Count(html, "ep-outline"));
        Assert.AreEqual(profile.Tracks.Count * 2, Count(html, "ep-rail"));
        Assert.AreEqual(profile.Tracks.Count, Count(html, "ep-sleeper"));
        Assert.AreEqual(profile.ScrewHoles.Count, Count(html, "ep-screw-hole"));
        Assert.AreEqual(1, Count(html, "ep-rail-top"));
        StringAssert.Contains(html, ">RÖK</text>");
        StringAssert.Contains(html, "aria-label=\"FREMO-H0-B96\"");
    }

    [TestMethod]
    public async Task EndProfileViewFromAFileWithLayersTurnedOff()
    {
        var json = DrawingFileSerializer.Serialize(Catalogue.FindEndProfile("FREMO-H0-B96", "H0")!);
        var html = await StaticRendering.RenderAsync<EndProfileView>(new Dictionary<string, object?>
        {
            [nameof(Views.EndProfileView.Json)] = json,
            [nameof(Views.EndProfileView.Layers)] = EndProfileLayers.Outline | EndProfileLayers.Tracks,
        });
        Assert.AreEqual(1, Count(html, "ep-outline"));
        Assert.AreEqual(0, Count(html, "ep-screw-hole"));
        Assert.AreEqual(0, Count(html, "ep-rail-top"));
    }

    [TestMethod]
    public async Task UnreadableFileShowsTheError()
    {
        var html = await StaticRendering.RenderAsync<EndProfileView>(new Dictionary<string, object?>
        {
            [nameof(Views.EndProfileView.Json)] = "{",
            [nameof(Views.EndProfileView.Error)] = "Kan inte visas.",
        });
        StringAssert.Contains(html, "Kan inte visas.");
        Assert.AreEqual(0, Count(html, "drawing-canvas"));
    }

    [TestMethod]
    public async Task ModuleViewDrawsATurntableAsACircle()
    {
        var module = Station();
        var withTurntable = module.With(m => m.Drawing = m.Drawing.With(d => d.TrackElements = [.. d.TrackElements, new Turntable { Center = new(500, 300), Diameter = 260, TrackAngles = [0, 90, 180] }]));
        var html = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = withTurntable,
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
            [nameof(Views.ModuleView.Standard)] = Catalogue.FindStandard("FREMO/H0-RE"),
        });
        Assert.AreEqual(1, Count(html, "md-turntable"));
        Assert.AreEqual(3, Count(html, "md-turntable-track-angle"), "A mark at each of its places for tracks.");
        StringAssert.Contains(html, "r=\"130\"");
    }

    [TestMethod]
    public async Task ModuleView()
    {
        var module = Station();
        var drawing = module.Drawing;
        var html = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = module,
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
            [nameof(Views.ModuleView.Standard)] = Catalogue.FindStandard("FREMO/H0-RE"),
        });
        Assert.AreEqual(drawing.Sections.Count, Count(html, "md-section"));
        // The end profile's short name is drawn at each exit; exit labels aren't.
        Assert.AreEqual(drawing.Exits.Count, Count(html, "md-profile-name"));
        StringAssert.Contains(html, ">B96</text>");
        Assert.AreEqual(0, Count(html, "md-exit-label"));
        // Every exit's end profile is shown by shading inside the module (ModuleDrawing §9.1).
        Assert.IsGreaterThanOrEqualTo(drawing.Exits.Count, Count(html, "md-profile"));
        Assert.AreEqual(drawing.Exits.Count, Count(html, "md-end-plate"));
        Assert.AreEqual(drawing.TrackElements.Sum(t => t.Routes().Count), Count(html, "md-track"));
        Assert.AreEqual(1, Count(html, "md-public-side"));
        StringAssert.Contains(html, "aria-label=\"Station\"");
    }

    // An editor's restored view is shown instead of the module fitted to the view.
    [TestMethod]
    public async Task ModuleViewShowsTheInitialViewInsteadOfFitting()
    {
        var module = Station();
        var view = new Viewport { Center = new(123, 45), Scale = 2.5, Width = 800, Height = 400 };
        var parameters = new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = module,
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
        };
        var fitted = await StaticRendering.RenderAsync<ModuleView>(parameters);
        var restored = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>(parameters) { [nameof(Views.ModuleView.InitialView)] = view });

        StringAssert.Contains(restored, $"viewBox=\"{view.ViewBox}\"");
        Assert.DoesNotContain($"viewBox=\"{view.ViewBox}\"", fitted);
    }

    // Text sizes in a module of a few metres: markers there are 3 % of its extent, which is too large for track
    // designations, tracks being as close as 46 mm, and for end profile names, which mustn't be wider than the profile.
    [TestMethod]
    public async Task TrackDesignationsAndEndProfileNamesKeepToTheirSizes()
    {
        var station = StationTrackList.WithGeneratedTrackList(Station().With(c => c.OperationLocation = new Tellurian.Trains.Models.Layouts.Station { Name = "Tellby", Signature = "Tby" }));
        var html = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = station,
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
        });

        static IEnumerable<(double Size, string Text)> Texts(string html, string cssClass) =>
            new Regex($"<text class=\"[^\"]*{Regex.Escape(cssClass)}[^\"]*\"[^>]*font-size=\"([0-9.]+)\"[^>]*>([^<]*)</text>").Matches(html)
                .Select(m => (double.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), m.Groups[2].Value));

        var designations = Texts(html, "md-track-designation").ToList();
        var names = Texts(html, "md-profile-name").ToList();
        Assert.IsNotEmpty(designations);
        Assert.IsNotEmpty(names);
        Assert.IsTrue(designations.All(d => d.Size <= 40 + Precision), string.Join(", ", designations.Select(d => d.Size)));
        Assert.IsTrue(names.All(n => n.Text.Length * EndProfileLabel.CharacterWidth * n.Size <= 200 + Precision), string.Join(", ", names.Select(n => $"{n.Text} {n.Size}")));
    }

    [TestMethod]
    public async Task ModuleViewWritesTheDesignationsOfTheStationTracks()
    {
        var station = Station().With(c => c.OperationLocation = new Tellurian.Trains.Models.Layouts.Station { Name = "Tellby", Signature = "Tby" });
        station = StationTrackList.WithGeneratedTrackList(station);
        station = station.With(c => c.Tracks = [.. station.Tracks.Select(t => t.With(r => r.Designation = "1a"))]);
        var parameters = new Dictionary<string, object?> { [nameof(Views.ModuleView.Module)] = station };

        var html = await StaticRendering.RenderAsync<ModuleView>(parameters);
        var hidden = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>(parameters) { [nameof(Views.ModuleView.Layers)] = ModuleLayers.All & ~ModuleLayers.TrackDesignations });

        Assert.AreEqual(station.Tracks.Count, Count(html, "md-track-designation"));
        StringAssert.Contains(html, ">1a</text>");
        Assert.AreEqual(0, Count(hidden, "md-track-designation"));
        Assert.AreEqual(0, Count(await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?> { [nameof(Views.ModuleView.Module)] = Station() }), "md-track-designation"), "Plain line has no station tracks.");
    }

    [TestMethod]
    public async Task ModuleViewWritesTheFremoDesignationUnderTheNameInsteadOfTheOwner()
    {
        var module = Station().With(c => { c.Number = 7900; c.Prefix = "SFjä"; c.ModuleOwners = "Stefan Fjällemark"; });
        var html = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = module,
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
        });
        StringAssert.Contains(html, ">Station</text>");
        StringAssert.Contains(html, ">SFjä 7900</text>");
        Assert.DoesNotContain(">Stefan Fjällemark</text>", html, "The prefix says who owns the module.");
        Assert.AreEqual(1, Count(html, "md-module-name"));
        Assert.AreEqual(1, Count(html, "md-module-owner"));
    }

    [TestMethod]
    public async Task ModuleViewWritesTheOwnersUnderANameWithoutPrefix()
    {
        var owned = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?> { [nameof(Views.ModuleView.Module)] = Station().With(c => c.ModuleOwners = "Module Club") });
        StringAssert.Contains(owned, ">Module Club</text>");
    }

    [TestMethod]
    public async Task ModuleViewWritesTheNameWithoutOwner()
    {
        var html = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?> { [nameof(Views.ModuleView.Module)] = Station() });
        StringAssert.Contains(html, ">Station</text>");
        Assert.AreEqual(0, Count(html, "md-module-owner"));
    }

    [TestMethod]
    public async Task ModuleViewFromAFileUsesItsEmbeddedEndProfiles()
    {
        var module = Station();
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, Catalogue.FindEndProfile));
        var html = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Json)] = json,
            [nameof(Views.ModuleView.Layers)] = ModuleLayers.Sections | ModuleLayers.EndPlates,
        });
        Assert.AreEqual(module.Drawing.Exits.Count, Count(html, "md-end-plate"));
        Assert.AreEqual(0, Count(html, "md-track"));
    }

    [TestMethod]
    public async Task ModuleViewRendersAPrintSheetOnlyWithAPrintTitle()
    {
        var module = Station();
        var plain = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = module,
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
        });
        Assert.AreEqual(0, Count(plain, "print-sheet"));

        var printable = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = module,
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
            [nameof(Views.ModuleView.PrintTitle)] = "Station Nord",
        });
        Assert.AreEqual(1, Count(printable, "print-sheet"));
        Assert.AreEqual(1, Count(printable, "md-print-title"));
        StringAssert.Contains(printable, ">Station Nord</text>");
        // The drawing is in both the canvas and the sheet.
        Assert.AreEqual(2 * module.Drawing.Sections.Count, Count(printable, "md-section"));
    }

    // The app passes the current catalogue: a short name set after the module was drawn shows, although the
    // module file embeds the profile as it was.
    [TestMethod]
    public async Task ModuleViewFromAFilePrefersTheGivenEndProfiles()
    {
        var module = Station();
        var json = DrawingFileSerializer.Serialize(ModuleFileContent.Create(module, Catalogue.FindEndProfile));
        var html = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Json)] = json,
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)(id => Catalogue.FindEndProfile(id) is { } p ? p.With(edited => { edited.ShortName = "NEW"; }) : null),
        });
        StringAssert.Contains(html, ">NEW</text>");
    }

    [TestMethod]
    public async Task ModuleViewDrawsTheEndProfilesBesideThePlatesOnlyWhenAsked()
    {
        var parameters = new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = Station(),
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
            [nameof(Views.ModuleView.PrintTitle)] = "Station",
        };
        var plain = await StaticRendering.RenderAsync<ModuleView>(parameters);
        parameters[nameof(Views.ModuleView.ShowEndProfiles)] = true;
        var shown = await StaticRendering.RenderAsync<ModuleView>(parameters);

        Assert.AreEqual(0, Count(plain, "ep-outline"));
        // On screen and on the print sheet.
        Assert.AreEqual(2 * Station().Drawing.Exits.Count, Count(shown, "ep-outline"));
        StringAssert.Contains(shown, "transform=\"matrix(");
    }

    [TestMethod]
    public async Task ModuleViewMarksAPlateWithoutAnEndProfile()
    {
        var plate = new ModuleEndPlate { Id = 1, Pose = new(new Point(1000, 0), Angle.Zero), Width = 500 };
        var module = Station().With(m => m.Drawing = m.Drawing.With(d => d.EndPlates = [plate]));
        var html = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = module,
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
            [nameof(Views.ModuleView.ShowEndProfiles)] = true,
            [nameof(Views.ModuleView.MissingEndProfileText)] = "Ändprofil saknas",
        });

        Assert.AreEqual(1, Count(html, "md-missing-profile"));
        StringAssert.Contains(html, ">Ändprofil saknas</text>");
    }

    [TestMethod]
    public async Task ModuleViewDrawsTheMeasuresOnlyWhenAsked()
    {
        var parameters = new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = Station(),
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
        };
        var plain = await StaticRendering.RenderAsync<ModuleView>(parameters);
        var measured = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>(parameters)
        {
            [nameof(Views.ModuleView.Layers)] = ModuleLayers.All | ModuleLayers.Measures,
            [nameof(Views.ModuleView.Measures)] = new ModuleMeasures { Radius = 2000, Angle = 15 },
        });

        Assert.AreEqual(0, Count(plain, "md-measures"));
        Assert.AreEqual(1, Count(measured, "md-measures"));
        Assert.AreEqual(2, Count(measured, "dimension-line"), "The baseboard's length and depth.");
        StringAssert.Contains(measured, ">R 2000 · 15°</text>");
    }

    [TestMethod]
    public async Task ModuleViewWorksOutTheMeasuresWhenNotGiven()
    {
        var html = await StaticRendering.RenderAsync<ModuleView>(new Dictionary<string, object?>
        {
            [nameof(Views.ModuleView.Module)] = Station(),
            [nameof(Views.ModuleView.EndProfiles)] = (Func<Guid, EndProfile?>)Catalogue.FindEndProfile,
            [nameof(Views.ModuleView.Layers)] = ModuleLayers.Sections | ModuleLayers.Measures,
        });
        Assert.AreEqual(2, Count(html, "dimension-line"));
    }

    [TestMethod]
    public async Task EndProfileSheetViewDimensionsTheProfile()
    {
        var profile = Catalogue.FindEndProfile("FREMO-H0-B96", "H0")!;
        var html = await StaticRendering.RenderAsync<EndProfileSheetView>(new Dictionary<string, object?>
        {
            [nameof(Views.EndProfileSheetView.Json)] = DrawingFileSerializer.Serialize(profile),
            [nameof(Views.EndProfileSheetView.RailTopText)] = "RÖK",
        });
        Assert.AreEqual(1, Count(html, "end-profile-sheet"));
        Assert.AreEqual(1, Count(html, "ep-outline"));
        Assert.IsGreaterThan(0, Count(html, "dimension-line"));
        Assert.AreEqual(1, Count(html, "end-profile-sheet-title"));
        StringAssert.Contains(html, ">RÖK</text>");
    }

    [TestMethod]
    public async Task EndProfileSheetViewShowsTheErrorForAnUnreadableFile()
    {
        var html = await StaticRendering.RenderAsync<EndProfileSheetView>(new Dictionary<string, object?>
        {
            [nameof(Views.EndProfileSheetView.Json)] = "{",
            [nameof(Views.EndProfileSheetView.Error)] = "Kan inte visas.",
        });
        StringAssert.Contains(html, "Kan inte visas.");
        Assert.AreEqual(0, Count(html, "end-profile-sheet"));
    }

    [TestMethod]
    public async Task DimensionLineShowsTheValueOrItsText()
    {
        var dimension = Dimension.Place(new(0, 0), new(1234.4, 0), new(600, 100));
        var html = await StaticRendering.RenderAsync<Views.DimensionLine>(new Dictionary<string, object?> { [nameof(Views.DimensionLine.Dimension)] = dimension });
        Assert.AreEqual(2, Count(html, "dimension-extension"));
        Assert.AreEqual(2, Count(html, "dimension-tick"));
        StringAssert.Contains(html, ">1234</text>");

        var labelled = await StaticRendering.RenderAsync<Views.DimensionLine>(new Dictionary<string, object?> { [nameof(Views.DimensionLine.Dimension)] = dimension with { Text = "c/c" } });
        StringAssert.Contains(labelled, ">c/c</text>");
    }

    [TestMethod]
    public void DimensionValuesAreWrittenInTheUiCulture()
    {
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en");
            Assert.AreEqual("45.3", Views.DimensionLine.Value(45.26));
            Assert.AreEqual("1234", Views.DimensionLine.Value(1234.4));
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("sv");
            Assert.AreEqual("45,3", Views.DimensionLine.Value(45.26));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = culture;
        }
    }

    [TestMethod]
    public async Task LocalityDrawingView()
    {
        var locality = LocalityDrawing.Rectangle("Club locality", 12000, 8000).With(h =>
        {
            h.Add(Obstacle.RoundPillar(new(4000, 4000), 400).With(o => o.Label = "P1"));
            h.Add(new Door { Position = new(new(1500, 0), new(90)), Width = 1000, Kind = DoorKind.EmergencyExit });
            h.Add(new Door { Position = new(new(6000, 0), new(90)), Width = 2000, IsModuleEntrance = true });
            h.Add(new NoGoZone { Area = PathDrawing.Rectangle(new(6000, 7800), 800, 400, Angle.Zero), Reason = "Fire hose" });
        });
        var html = await StaticRendering.RenderAsync<LocalityDrawingView>(new Dictionary<string, object?> { [nameof(Views.LocalityDrawingView.Json)] = DrawingFileSerializer.Serialize(locality) });
        Assert.AreEqual(1, Count(html, "ld-walls"));
        Assert.AreEqual(1, Count(html, "pillar"));
        Assert.AreEqual(1, Count(html, "ld-keep-free emergency"), "One of the two doors is an emergency exit.");
        Assert.AreEqual(1, Count(html, "ld-door emergency"));
        Assert.AreEqual(1, Count(html, "emergency-exit-sign"));
        Assert.AreEqual(1, Count(html, "ld-module-entrance"));
        Assert.AreEqual(1, Count(html, "ld-no-go"));
        StringAssert.Contains(html, ">Fire hose</text>");
        StringAssert.Contains(html, ">P1</text>");
    }
}
