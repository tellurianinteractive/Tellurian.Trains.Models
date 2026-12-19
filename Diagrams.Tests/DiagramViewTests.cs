using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Globalization;
using Tellurian.Trains.Models.Diagrams.Components;

namespace Tellurian.Trains.Models.Diagrams.Tests;

[TestClass]
public class DiagramViewTests
{
    private static async Task<string> RenderAsync(Diagram diagram)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            [nameof(DiagramView.Diagram)] = diagram,
            [nameof(DiagramView.ChildContent)] = (RenderFragment)(builder => builder.AddMarkupContent(0, "<g id=\"on-top\"></g>")),
            ["class"] = "overview",
        });
        return await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<DiagramView>(parameters)).ToHtmlString());
    }

    // Swedish has a comma as decimal separator, which SVG would read as two numbers.
    [TestMethod]
    public async Task EveryKindOfShapeIsDrawnInOrderInAnyLanguage()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");
        var diagram = new Diagram(new DiagramFrame(-1.5, 0, 100, 50), "#fff",
        [
            new DiagramLine(0, 1.5, 10, 1.5, "red", 4) { Dashes = "5 11", DashOffset = 8 },
            new DiagramCircle(5, 5, 2.5, "white", "black", 2),
            new DiagramRectangle(new DiagramFrame(1, 2, 3, 4), "none", "grey", 1),
            new DiagramText(7, 8, "Aby", DiagramTextAnchor.End, 12, "green") { Angle = -45, FontWeight = 700 },
        ]);

        var html = await RenderAsync(diagram);

        string[] expected =
        [
            "viewBox=\"-1.5 0 100 50\"", "class=\"overview\"", "fill=\"#fff\"",
            "<line x1=\"0\" y1=\"1.5\"", "stroke-dasharray=\"5 11\" stroke-dashoffset=\"8\"",
            "<circle", "r=\"2.5\"",
            "<rect x=\"1\" y=\"2\" width=\"3\" height=\"4\"",
            "<text x=\"7\" y=\"8\" text-anchor=\"end\" transform=\"rotate(-45 7 8)\"", "font-weight=\"700\"", ">Aby</text>",
            "id=\"on-top\"",
        ];
        var positions = expected.Select(part => html.IndexOf(part, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, positions, html);
        Assert.AreSequenceEqual(positions.Order(), positions);
    }
}
