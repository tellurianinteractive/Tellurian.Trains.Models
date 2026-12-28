using System.Text.Json.Nodes;
using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Layouts.Json;
using Tellurian.Trains.Models.Drawings.Geometry;

namespace Tellurian.Trains.Models.Drawings.Json.Tests;

/// <summary>
/// Module Draw's layout drawing files: a layout and where it stands in a locality (<c>LayoutsLayerSurvey.md</c> 2.8), with the
/// layout written as <c>content.layout</c> in its own form, which the planner reads.
/// </summary>
[TestClass]
public sealed class LayoutDrawingTests
{
    private static readonly LayoutDrawingExporter Exporter = new();

    private static string TestFile(string name) => File.ReadAllText(Path.Combine("TestData", name)).ReplaceLineEndings("\n");

    private static LayoutDrawing Read(string json)
    {
        var result = new LayoutDrawingImporter().Import(json);
        Assert.IsTrue(result.IsSuccess, string.Join(", ", result.Messages.Select(m => m.Text)));
        return result.Item;
    }

    /// <summary>Two copies of a station module and a plain one between them in a main line, and a branch from the second station.</summary>
    internal static LayoutDrawing Plan()
    {
        var locality = new LocalityDrawingImporter().Import(TestFile("club-hall.v1.hall.json")).Item;
        var content = new ModuleImporter().Import(TestFile("station-3-sections.module.json")).Item;
        var layout = new LayoutDrawingContent { PreferredStandard = new ModuleStandard { Id = Guid.Parse("5b6f0c1e-2a41-4d8e-9c3a-0f1d2e3a4b01"), ShortName = "FREMO/H0-RE" } };
        layout.Include(layout.PreferredStandard);
        foreach (var profile in content.EndProfiles) layout.Include(profile);
        var tellby = layout.Place(content.Module);
        var plain = layout.Place(new Module { Id = Guid.NewGuid(), Name = "Line", Drawing = content.Module.Drawing.Copy() });
        var ytterby = layout.Place(content.Module.With(m => m.Name = "Ytterby"));
        var branchEnd = layout.Place(new Module { Id = Guid.NewGuid(), Name = "Terminus" });
        var main = layout.Add(new Line { Name = "Main", Entries = [new() { ModuleId = tellby.Id }, new() { ModuleId = plain.Id, IsTurned = true, LegAdjustment = 5 }, new() { ModuleId = ytterby.Id }] });
        layout.Add(new Line { Entries = [new() { ModuleId = branchEnd.Id, Note = "Behind the curtain" }], StartAt = new(ytterby.Id, ExitSide.Right) });
        layout.Joints.Add(new Joint { First = new(tellby.Id, ExitSide.Right), Second = new(plain.Id, ExitSide.Right), JoinMethodOverride = JoinMethod.Clamped, NumberOfClamps = 3 });
        layout.FitTolerances = new() { Joint = 1 };
        var plan = new LayoutDrawing
        {
            Id = Guid.Parse("7a6f0c1e-2a41-4d8e-9c3a-0f1d2e3a4c01"),
            Name = "Club meeting",
            Locality = locality,
            Layout = layout,
            Anchors =
            [
                new()
                {
                    LineId = main.Id,
                    ModuleId = tellby.Id,
                    Pose = new(new Point(1000, 2000), Angle.Quarter),
                    IsLocked = true,
                    Dimensions = new() { ReferencePoint = AnchorReferencePoint.ExitCentre(ExitPlace.Left), First = LocalityElementReference.Wall(0), Second = LocalityElementReference.Obstacle(2), AngleWall = 0 },
                },
            ],
            Settings = new() { JointGap = 3, IsClearanceChecked = false },
        };
        plan.Add(new PublicArea { Area = PathDrawing.Rectangle(2000, 1000, Transform.Identity), Label = "Visitors" });
        plan.Add(new ReservedArea { Area = PathDrawing.Rectangle(new Point(5000, 5000), 3000, 2000, Angle.Zero), Label = "Other layout" });
        plan.Add(new WalkingPath { CentreLine = PathDrawing.Polyline([new(0, 0), new(3000, 0)]), Width = 800 });
        plan.Add(new WalkingPath { CentreLine = PathDrawing.Polyline([new(0, 500), new(3000, 500)]), Attachment = WalkingPathAttachment.AlongSide(tellby.Id, 1) });
        plan.Add(new Acknowledgement { FindingCode = "VA-12", ModuleIds = [tellby.Id, plain.Id], Fingerprint = "abc", Time = new DateTimeOffset(2026, 11, 22, 10, 0, 0, TimeSpan.Zero) });
        return plan;
    }

    [TestMethod]
    public void ALayoutDrawingReadsBackAndWritesTheSame()
    {
        var plan = Plan();
        var written = Exporter.Write(plan, ExportOptions.Default);

        var read = Read(written);

        Assert.AreEqual(written, Exporter.Write(read, ExportOptions.Default));
        Assert.AreEqual(plan.Anchors[0].Pose, read.Anchors[0].Pose);
        Assert.AreEqual(2, read.Anchors[0].Dimensions!.Second.ObstacleId);
        Assert.AreEqual(plan.Acknowledgements[0].Time, read.Acknowledgements[0].Time);
        CollectionAssert.AreEqual(new[] { 1, 2 }, read.Acknowledgements[0].ModuleIds);
        Assert.AreEqual(3, read.Settings.JointGap);
        Assert.IsFalse(read.Settings.IsClearanceChecked);
        Assert.AreEqual(1, read.PublicAreas[0].Id);
        Assert.AreEqual("Other layout", read.ReservedAreas.Single().Label);
        Assert.IsNull(read.WalkingPaths[0].Attachment);
        Assert.AreEqual(WalkingPathAttachment.AlongSide(1, 1), read.WalkingPaths[1].Attachment);
    }

    [TestMethod]
    public void AModuleLabelIsReadBackAsPlacedAndWrittenOnlyWhenSet()
    {
        var plan = Plan();
        var tellby = plan.Layout.FindModule(1)!;
        tellby.LabelPlacement = ModuleLabelPlacement.Floating;
        tellby.LabelPosition = new(600, -400);
        plan.Settings = plan.Settings with { LabelSize = 80 };

        var written = Exporter.Write(plan, ExportOptions.Default);
        var read = Read(written);

        Assert.AreEqual(ModuleLabelPlacement.Floating, read.Layout.FindModule(1)!.LabelPlacement);
        Assert.AreEqual(new Point(600, -400), read.Layout.FindModule(1)!.LabelPosition);
        Assert.AreEqual(80, read.Settings.LabelSize);
        Assert.AreEqual(ModuleLabelPlacement.Automatic, read.Layout.FindModule(2)!.LabelPlacement);
        Assert.IsNull(read.Layout.FindModule(2)!.LabelPosition);
        Assert.AreEqual(1, Count(written, "\"labelPlacement\""), "Written only for the module where it is set.");
    }

    [TestMethod]
    public void AModuleWithAnotherLabelSharesItsModuleAndLeavesTheOriginalAsItWas()
    {
        var placed = Plan().Layout.FindModule(1)!;
        var changed = placed.WithLabel(ModuleLabelPlacement.Floating, new(1, 2));
        Assert.AreSame(placed.Module, changed.Module);
        Assert.AreEqual(placed.Id, changed.Id);
        Assert.AreEqual(new Point(1, 2), changed.LabelPosition);
        Assert.AreEqual(ModuleLabelPlacement.Automatic, placed.LabelPlacement);
        Assert.IsNull(placed.LabelPosition);
    }

    [TestMethod]
    public void ThePersonWhoBringsAModuleIsReadBackAndWrittenOnlyWhenKnown()
    {
        var plan = Plan();
        var tellby = plan.Layout.FindModule(1)!;
        var changed = tellby.WithResponsiblePerson(" Anna Andersson ");
        plan.Layout.Modules = [.. plan.Layout.Modules.Select(m => m.Id == 1 ? changed : m)];

        var written = Exporter.Write(plan, ExportOptions.Default);
        var read = Read(written);

        Assert.AreEqual("Anna Andersson", read.Layout.FindModule(1)!.ResponsiblePerson);
        Assert.IsNull(read.Layout.FindModule(2)!.ResponsiblePerson);
        Assert.AreEqual(1, Count(written, "\"responsiblePerson\""), "Written only for the module where it is known.");
        Assert.AreSame(tellby.Module, changed.Module);
        Assert.IsNull(tellby.ResponsiblePerson, "The original is as it was.");
        Assert.IsNull(changed.WithResponsiblePerson(" ").ResponsiblePerson);
    }

    private static int Count(string text, string part) => (text.Length - text.Replace(part, "", StringComparison.Ordinal).Length) / part.Length;

    [TestMethod]
    public void TheLayoutIsReadWithItsReferencesRestored()
    {
        var read = Read(Exporter.Write(Plan(), ExportOptions.Default));
        var layout = read.Layout;

        Assert.HasCount(4, layout.Modules);
        Assert.HasCount(2, layout.Layout.OperationLocations);
        var ytterby = layout.FindModule(3)!.Module;
        Assert.AreSame(layout.Layout.OperationLocations.Single(l => l.Id == 2), ytterby.OperationLocation);
        Assert.AreSame(layout.Layout, ytterby.OperationLocation!.Layout);
        Assert.AreEqual("Ytterby", ytterby.Name);
        Assert.IsTrue(ytterby.HasDrawing);
        Assert.HasCount(2, layout.Lines);
        Assert.IsTrue(layout.Lines.ElementAt(1).IsBranch);
        Assert.IsTrue(layout.FindEntry(2)!.IsTurned);
        Assert.AreEqual(5, layout.FindEntry(2)!.LegAdjustment);
        Assert.AreEqual(3, layout.Joints.Single().NumberOfClamps);
        Assert.AreEqual(JoinMethod.Clamped, layout.Joints.Single().JoinMethodOverride);
        Assert.AreEqual(1, layout.EffectiveFitTolerances.Joint);
        Assert.IsNotNull(layout.FindEndProfile(Guid.Parse("5b6f0c1e-2a41-4d8e-9c3a-0f1d2e3a4d01")));
        Assert.AreEqual("FREMO/H0-RE", read.PrimaryStandard!.ShortName);
        Assert.IsTrue(read.IsAccepted(read.PrimaryStandard.Id!.Value));
    }

    [TestMethod]
    public void ThePlannerReadsTheLayoutAsWritten()
    {
        var plan = Plan();
        plan.Revision = 4;
        var written = Exporter.Write(plan, ExportOptions.Default);

        var drawn = LayoutDrawingFile.ReadLayoutDrawingContent(written);
        var layout = LayoutDrawingFile.ReadLayout(written);

        Assert.AreEqual(plan.Id, layout.SourceId);
        Assert.AreEqual(4, layout.SourceRevision);
        Assert.AreEqual("Club meeting", layout.Name, "a layout without a name of its own has the layout drawing's");
        Assert.HasCount(2, drawn.Lines);
        Assert.AreSame(drawn.Layout.OperationLocations.Single(l => l.Id == 2), drawn.FindModule(3)!.Module.OperationLocation);
        Assert.HasCount(4, layout.Modules, "the planner's layout has the modules without their drawings");
        Assert.AreEqual(2, layout.Modules.Single(m => m.Id == 3).OperationLocationId);
        Assert.AreEqual("FREMO/H0-RE", layout.StandardName);
        var module = JsonNode.Parse(written)!["content"]!["layout"]!["modules"]![2]!["module"]!;
        Assert.AreEqual(2, (int)module["operationLocationId"]!, "in a layout a module refers to its location by id");
        Assert.IsNull(module["operationLocation"]);
        Assert.IsNull(plan.Layout.Layout.SourceId, "the layout drawing given is not changed");
    }

    [TestMethod]
    public void ARevisionCountsUpAndTheLayoutFollows()
    {
        var plan = Plan();

        var written = Read(Exporter.Write(plan, new ExportOptions(IsRevision: true, RevisedBy: "Stefan", Date: new DateOnly(2026, 11, 22))));

        Assert.AreEqual(1, written.Revision);
        Assert.AreEqual(1, written.Layout.Layout.SourceRevision);
        Assert.AreEqual("Stefan", written.RevisionLog[0].Name);
        Assert.AreEqual(0, plan.Revision);
        Assert.IsEmpty(plan.RevisionLog);
    }

    [TestMethod]
    public void LayoutDrawingFilesBeforeVersion2AreRefused()
    {
        const string json = """{ "format": "tellurian-drawing", "kind": "HallPlan", "schemaVersion": 1, "content": { "id": "7a6f0c1e-2a41-4d8e-9c3a-0f1d2e3a4c01", "name": "Old", "layouts": [] } }""";

        var result = new LayoutDrawingImporter().Import(json);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(FileErrorCode.MigrationMissing, result.Messages.Single().Code);
    }

    [TestMethod]
    public void LocalityDrawingsAndLayoutDrawingsAreNotTakenForEachOther()
    {
        var plan = Exporter.Write(Plan(), ExportOptions.Default);
        var locality = new LocalityDrawingExporter().Write(Plan().Locality, ExportOptions.Default);

        Assert.AreEqual(FileErrorCode.WrongKind, new LocalityDrawingImporter().Import(plan).Messages.Single().Code);
        Assert.AreEqual(FileErrorCode.WrongKind, new LayoutDrawingImporter().Import(locality).Messages.Single().Code);
        Assert.IsTrue(new LayoutDrawingImporter().CanImport("x.json", System.Text.Encoding.UTF8.GetBytes(plan)));
        Assert.IsFalse(new LayoutDrawingImporter().CanImport("x.json", System.Text.Encoding.UTF8.GetBytes(locality)));
    }

    [TestMethod]
    public void ACopyOwnsItsLayoutAndParts()
    {
        var plan = Plan();

        var copy = plan.Copy();
        copy.Layout.Lines.First().Entries[0].IsTurned = true;
        copy.Layout.FindModule(1)!.Module.Name = "Changed";
        copy.Anchors[0].IsLocked = false;
        copy.Locality.Name = "Other locality";
        copy.Acknowledgements[0].ModuleIds.Add(3);

        Assert.IsFalse(plan.Layout.Lines.First().Entries[0].IsTurned);
        Assert.AreNotEqual("Changed", plan.Layout.FindModule(1)!.Module.Name);
        Assert.IsTrue(plan.Anchors[0].IsLocked);
        Assert.AreNotEqual("Other locality", plan.Locality.Name);
        Assert.HasCount(2, plan.Acknowledgements[0].ModuleIds);
        Assert.AreSame(copy.Layout.Layout, copy.Layout.FindModule(3)!.Module.OperationLocation!.Layout);
    }

    [TestMethod]
    public void TheAddedAreasPathsAndAcknowledgementsGetIdsOfTheirOwn()
    {
        var plan = Plan();
        var second = plan.Add(new PublicArea { Area = PathDrawing.Rectangle(10, 10, Transform.Identity), Id = 1 });
        Assert.AreEqual(2, second.Id, "an id in use is replaced");
        Assert.AreEqual(1, plan.WalkingPaths[0].Id);
        Assert.AreEqual(800, plan.WalkingPaths[0].EffectiveWidth(plan.Settings));
        Assert.AreEqual(LayoutDrawingSettings.DefaultWalkingPathWidth, new WalkingPath { CentreLine = plan.WalkingPaths[0].CentreLine }.EffectiveWidth(plan.Settings));
    }
}
