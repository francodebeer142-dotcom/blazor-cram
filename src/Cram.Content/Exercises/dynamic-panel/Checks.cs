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

public class PanelChecks
{
    [Check("Shows Hello! at first")]
    public void Hello()
    {
        using var ctx = new BunitContext();
        var p = ctx.Render<UserCode.Panels>().FindAll("p");
        Expect.True(p.Count == 1, "No panel is shown.");
        Expect.Text("Hello!", p[0].TextContent, "The panel");
    }

    [Check("Choosing Bye shows Bye!")]
    public void Bye()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Panels>();
        cut.Find("select").Change("Bye");
        var p = cut.FindAll("p");
        Expect.True(p.Count == 1, "No panel is shown.");
        Expect.Text("Bye!", p[0].TextContent, "The panel");
    }
}
