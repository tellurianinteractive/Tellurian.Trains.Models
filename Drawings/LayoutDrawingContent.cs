using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Tellurian.Trains.Models.Drawings;

/// <summary>
/// A layout as it is drawn in a layout drawing (<c>ModelSurfaceAnalysis.md</c> 5): the operating <see cref="Layout"/>, and
/// what it is made of: the modules with their drawings, the lines that order them, the joints, and the end profiles,
/// standards and overrides the modules need, so that it is complete without the locality. The planner takes only the
/// result (<see cref="LineStretches.ToLayout"/>): locations, tracks and stretches with what was measured.
/// </summary>
/// <remarks>
/// In a layout drawing file it is written as one object, <c>content.layout</c>: the operating layout's properties with the
/// drawn ones beside them (<see cref="ToBlock"/>, <see cref="FromBlock"/>).
/// </remarks>
public sealed class LayoutDrawingContent
{
    /// <summary>The operating layout: locations, tracks, stretches and what is decided for them.</summary>
    public Layout Layout { get; set; } = new();

    /// <summary>
    /// The module standard that the layout drawing is made for, which also tells its scale. Modules of another standard can
    /// be part of the layout. Null when not stated.
    /// </summary>
    public ModuleStandard? PreferredStandard { get; set; }

    /// <summary>Every module of the layout drawing, also the plain-line ones.</summary>
    public ICollection<PlacedModule> Modules { get; set; } = [];

    /// <summary>
    /// The lines that order the <see cref="Modules"/>, end to end (HP-3). A line without <see cref="Line.StartAt"/> is a
    /// main line; it and the branches from it are one connected group.
    /// </summary>
    public ICollection<Line> Lines { get; set; } = [];

    /// <summary>The joints the planner has decided something for (HP-11); the other joints follow the rules.</summary>
    public ICollection<Joint> Joints { get; set; } = [];

    /// <summary>The modules that belong together under a name and are moved as one piece (HP-25).</summary>
    public ICollection<ModuleGroup> ModuleGroups { get; set; } = [];

    /// <summary>Every end profile that the <see cref="Modules"/> use, each once.</summary>
    public ICollection<EndProfile> EndProfiles { get; set; } = [];

    /// <summary>
    /// The standards of the layout and of its modules, each once, with all their properties: rail-top height, fouling
    /// distance, clearance. A module's own <see cref="Module.Standard"/> may name its standard only.
    /// </summary>
    public ICollection<ModuleStandard> Standards { get; set; } = [];

    /// <summary>The compatibility overrides that apply to pairs of the <see cref="EndProfiles"/>.</summary>
    public ICollection<EndProfileCompatibilityOverride> Overrides { get; set; } = [];

    /// <summary>The tolerances that decide whether two module ends fit; null for <see cref="FitTolerances.Default"/>.</summary>
    public FitTolerances? FitTolerances { get; set; }

    /// <summary>The rail system the layout is run with; two-rail unless stated.</summary>
    public RailSystem RailSystem { get; set; }

    /// <summary>
    /// For a two-rail layout: whether module ends wired for both two- and three-rail (<see cref="ModuleExit.RailSystems"/>)
    /// are permitted; not unless stated, since most meetings forbid them.
    /// </summary>
    public bool PermitsTwoRailCompatibleModules { get; set; }

    /// <summary>Which tracks the layout takes, from its <see cref="RailSystem"/> and <see cref="PermitsTwoRailCompatibleModules"/>.</summary>
    [JsonIgnore]
    public LayoutRails Rails => new(RailSystem, RailSystem == RailSystem.TwoRail && PermitsTwoRailCompatibleModules);

    /// <summary>The scale of the layout: that of its preferred standard. Null when not stated.</summary>
    public Scale? Scale => PreferredStandard?.Scale;

    /// <summary>Sets the references the JSON form leaves out: the layout's own, and each module's location.</summary>
    public void RestoreReferences()
    {
        Layout.RestoreReferences();
        var locations = Layout.OperationLocations.GroupBy(l => l.Id).ToDictionary(g => g.Key, g => g.First());
        foreach (var module in Modules.Select(m => m.Module))
        {
            if (module.OperationLocation is not null || module.OperationLocationId is not int id || locations.GetValueOrDefault(id) is not { } location) continue;
            module.OperationLocation = location;
        }
    }

    /// <summary>A copy through the JSON form, with its references restored.</summary>
    public LayoutDrawingContent Copy() => FromBlock(ToBlock());

    /// <summary>The layout block of a layout drawing file: the operating layout's properties with the drawn ones beside them.</summary>
    public JsonObject ToBlock()
    {
        var block = JsonSerializer.SerializeToNode(Layout, LayoutTypeInfo)!.AsObject();
        block.Remove(ModulesProperty); // the module summaries are the planner's; the block has the modules themselves
        block.Remove(TrackPlansProperty); // worked out from the drawings whenever the layout is read
        Add(block, "preferredStandard", PreferredStandard);
        Add(block, ModulesProperty, Modules);
        Add(block, "lines", Lines);
        Add(block, "joints", Joints);
        if (ModuleGroups.Count > 0) Add(block, ModuleGroupsProperty, ModuleGroups);
        Add(block, "endProfiles", EndProfiles);
        Add(block, "standards", Standards);
        Add(block, "overrides", Overrides);
        Add(block, "fitTolerances", FitTolerances);
        if (RailSystem != RailSystem.TwoRail) block[RailSystemProperty] = RailSystem.ToString();
        if (PermitsTwoRailCompatibleModules) block[PermitsTwoRailCompatibleModulesProperty] = true;
        return block;
    }

    /// <summary>
    /// The drawn layout of a layout block (<see cref="ToBlock"/>), with its references restored. The block is not
    /// changed.
    /// </summary>
    /// <exception cref="JsonException">The block can't be read.</exception>
    public static LayoutDrawingContent FromBlock(JsonObject block)
    {
        ArgumentNullException.ThrowIfNull(block);
        var rest = (JsonObject)block.DeepClone();
        var drawn = new LayoutDrawingContent
        {
            PreferredStandard = Take<ModuleStandard>(rest, "preferredStandard"),
            Modules = Take<ICollection<PlacedModule>>(rest, ModulesProperty) ?? [],
            Lines = Take<ICollection<Line>>(rest, "lines") ?? [],
            Joints = Take<ICollection<Joint>>(rest, "joints") ?? [],
            ModuleGroups = Take<ICollection<ModuleGroup>>(rest, ModuleGroupsProperty) ?? [],
            EndProfiles = Take<ICollection<EndProfile>>(rest, "endProfiles") ?? [],
            Standards = Take<ICollection<ModuleStandard>>(rest, "standards") ?? [],
            Overrides = Take<ICollection<EndProfileCompatibilityOverride>>(rest, "overrides") ?? [],
            FitTolerances = Take<FitTolerances>(rest, "fitTolerances"),
            RailSystem = TakeRailSystem(rest),
            PermitsTwoRailCompatibleModules = TakeFlag(rest, PermitsTwoRailCompatibleModulesProperty),
        };
        drawn.Layout = rest.Deserialize(LayoutTypeInfo) ?? new();
        drawn.RestoreReferences();
        return drawn;
    }

    private const string ModulesProperty = "modules";

    /// <summary>The operating layout's track plans, which a layout drawing file doesn't have.</summary>
    internal const string TrackPlansProperty = "trackPlans";
    private const string ModuleGroupsProperty = "moduleGroups";
    private const string RailSystemProperty = "railSystem";
    private const string PermitsTwoRailCompatibleModulesProperty = "permitsTwoRailCompatibleModules";

    private static RailSystem TakeRailSystem(JsonObject block)
    {
        if (!block.TryGetPropertyValue(RailSystemProperty, out var node)) return RailSystem.TwoRail;
        block.Remove(RailSystemProperty);
        return node is JsonValue value && value.TryGetValue<string>(out var text) && Enum.TryParse<RailSystem>(text, ignoreCase: true, out var system) && Enum.IsDefined(system)
            ? system
            : throw new JsonException($"The layout's {RailSystemProperty} isn't TwoRail or ThreeRail.");
    }

    private static bool TakeFlag(JsonObject block, string name)
    {
        if (!block.TryGetPropertyValue(name, out var node)) return false;
        block.Remove(name);
        return node is JsonValue value && value.TryGetValue<bool>(out var flag) ? flag : throw new JsonException($"The layout's {name} isn't true or false.");
    }

    // The operating layout is written with the layout's own metadata, generated where its internal members are visible.
    private static readonly JsonTypeInfo<Layout> LayoutTypeInfo = (JsonTypeInfo<Layout>)Layout.JsonSerializerOptions.GetTypeInfo(typeof(Layout));

    private static void Add<T>(JsonObject block, string name, T? value)
    {
        if (value is null) return;
        block[name] = JsonSerializer.SerializeToNode(value, TypeInfo<T>());
    }

    private static T? Take<T>(JsonObject block, string name)
    {
        if (!block.TryGetPropertyValue(name, out var node)) return default;
        block.Remove(name);
        return node is null ? default : node.Deserialize(TypeInfo<T>());
    }

    private static JsonTypeInfo<T> TypeInfo<T>() =>
        (JsonTypeInfo<T>)(LayoutDrawingContentJsonContext.Default.GetTypeInfo(typeof(T)) ?? throw new InvalidOperationException($"{typeof(T)} is not in the drawn layout's JSON context."));

    /// <inheritdoc/>
    public override string ToString() => Layout.ToString();
}

/// <summary>
/// Writes and reads a <see cref="LayoutDrawingContent"/> as the layout block of a layout drawing file (<see cref="LayoutDrawingContent.ToBlock"/>),
/// with the layout's own options and metadata whatever options the layout drawing around it has. A layout drawing is serialised
/// by this package's own JSON contexts only.
/// </summary>
internal sealed class LayoutDrawingContentJsonConverter : JsonConverter<LayoutDrawingContent>
{
    /// <inheritdoc/>
    public override LayoutDrawingContent? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        JsonNode.Parse(ref reader) is JsonObject block ? LayoutDrawingContent.FromBlock(block) : throw new JsonException("The layout block is not an object.");

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, LayoutDrawingContent value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        value.ToBlock().WriteTo(writer);
    }
}
