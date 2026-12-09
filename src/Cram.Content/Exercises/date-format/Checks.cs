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

public class DateChecks
{
    [Check("Starts on Wednesday")]
    public void Starts()
    {
        using var ctx = new BunitContext();
        Expect.Text("Wednesday", ctx.Render<UserCode.DayPick>().Find("p").TextContent, "The first day");
    }

    [Check("The box shows 2026-12-09")]
    public void Shows()
    {
        using var ctx = new BunitContext();
        Expect.Equal("2026-12-09", ctx.Render<UserCode.DayPick>().Find("input").GetAttribute("value"), "The box");
    }

    [Check("Picking 2026-12-25 shows Friday")]
    public void Picks()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.DayPick>();
        try { cut.Find("input").Change("2026-12-25"); }
        catch (MissingEventHandlerException) { throw new CheckFailedException("Picking a date does nothing yet: bind the box."); }
        Expect.Text("Friday", cut.Find("p").TextContent, "After picking 2026-12-25");
    }
}
