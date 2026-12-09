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

public class LayoutChecks
{
    static readonly RenderFragment Page = b => b.AddMarkupContent(0, "<p>Page</p>");

    [Check("The header says My app")]
    public void Header()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.MainLayout>(("Body", Page)));
        Expect.Text("My app", cut.Find("header").TextContent, "The header");
    }

    [Check("The page appears inside <main>")]
    public void Body()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.MainLayout>(("Body", Page)));
        Expect.Equal(1, cut.FindAll("main p").Count, "Pages inside <main>");
    }
}
