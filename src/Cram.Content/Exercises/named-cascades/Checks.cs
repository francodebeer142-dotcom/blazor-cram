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

public class NamedChecks
{
    [Check("Page shows Ada reads Blazor")]
    public void Both()
    {
        using var ctx = new BunitContext();
        Expect.Text("Ada reads Blazor", ctx.Render<UserCode.Page>().Find("p").TextContent, "The sentence");
    }

    [Check("On its own Reader shows nobody reads nothing")]
    public void Alone()
    {
        using var ctx = new BunitContext();
        Expect.Text("nobody reads nothing", ctx.Render<UserCode.Reader>().Find("p").TextContent, "The sentence");
    }
}
