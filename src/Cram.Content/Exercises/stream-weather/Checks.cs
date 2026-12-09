using Bunit;
using Cram.Sandbox;
using System.Reflection;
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

public class StreamChecks
{
    [Check("The page has [StreamRendering]")]
    public void Streams() => Expect.True(typeof(UserCode.Weather).GetCustomAttribute<StreamRenderingAttribute>() is { Enabled: true }, "The page has no [StreamRendering].");

    [Check("Shows Loading…, then Sunny")]
    public void Shows()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Weather>();
        Expect.Text("Loading…", cut.Find("p").TextContent, "At first");
        cut.WaitForAssertion(() => Expect.Text("Sunny", cut.Find("p").TextContent, "After loading"), TimeSpan.FromSeconds(2));
    }
}
