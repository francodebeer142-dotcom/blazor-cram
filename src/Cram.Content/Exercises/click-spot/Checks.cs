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

public class SpotChecks
{
    [Check("Starts as Not clicked yet")]
    public void Starts()
    {
        using var ctx = new BunitContext();
        Expect.Text("Not clicked yet", ctx.Render<UserCode.ClickSpot>().Find("p").TextContent, "Before a click");
    }

    [Check("A click at 10, 20 shows Clicked at 10, 20")]
    public void Clicks()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.ClickSpot>();
        try { cut.Find("div").Click(new MouseEventArgs { ClientX = 10, ClientY = 20 }); }
        catch (MissingEventHandlerException) { throw new CheckFailedException("Clicking does nothing yet: the div needs an @onclick."); }
        Expect.Text("Clicked at 10, 20", cut.Find("p").TextContent, "After the click");
    }
}
