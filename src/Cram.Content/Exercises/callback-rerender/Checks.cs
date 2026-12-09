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

public class CallbackChecks
{
    [Check("Starts as Saved 0")]
    public void Starts()
    {
        using var ctx = new BunitContext();
        Expect.Text("Saved 0", ctx.Render<UserCode.Editor>().Find("p").TextContent, "At first");
    }

    [Check("A click shows Saved 1")]
    public void Clicks()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Editor>();
        try { cut.Find("button").Click(); }
        catch (MissingEventHandlerException) { throw new CheckFailedException("Clicking does nothing yet: the button needs an @onclick."); }
        Expect.Text("Saved 1", cut.Find("p").TextContent, "After a click");
    }
}
