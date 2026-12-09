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

public class BoundaryChecks
{
    static IRenderedComponent<UserCode.Dashboard> Render(BunitContext ctx)
    {
        try { return ctx.Render<UserCode.Dashboard>(); }
        catch (InvalidOperationException) { throw new CheckFailedException("The chart's error crashed the whole page."); }
    }

    [Check("Shows Chart unavailable")]
    public void Message()
    {
        using var ctx = new BunitContext();
        Expect.Text("Chart unavailable", Render(ctx).Find("p.error").TextContent, "The error content");
    }

    [Check("The footer still shows")]
    public void Footer()
    {
        using var ctx = new BunitContext();
        Expect.Equal(1, Render(ctx).FindAll("footer").Count, "Footers");
    }
}
