using Bunit;
using Cram.Sandbox;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

static class Make
{
    /// <summary>Renders a component with parameters set by name, so the checks compile before the learner adds them.</summary>
    public static RenderFragment Comp<T>(params (string Name, object? Value)[] ps) where T : IComponent => b =>
    {
        b.OpenComponent<T>(0);
        var seq = 1;
        foreach (var (name, value) in ps) b.AddAttribute(seq++, name, value);
        b.CloseComponent();
    };
}

public class EmptyChecks
{
    static readonly RenderFragment None = b => b.AddMarkupContent(0, "<p>None</p>");

    [Check("With no items it shows the Empty content")]
    public void Empty()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.Results>(("Items", new List<string>()), ("Empty", None)));
        Expect.Equal(1, cut.FindAll("p").Count, "Empty content shown");
    }

    [Check("With items it lists them and not the Empty content")]
    public void Items()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.Results>(("Items", new List<string> { "a" }), ("Empty", None)));
        Expect.Equal("a", string.Join(", ", cut.FindAll("li").Select(l => l.TextContent.Trim())), "The list");
        Expect.Equal(0, cut.FindAll("p").Count, "Empty content shown");
    }
}
