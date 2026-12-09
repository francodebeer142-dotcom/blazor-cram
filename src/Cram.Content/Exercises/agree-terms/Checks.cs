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

public class TermsChecks
{
    [Check("The box starts unticked")]
    public void Unticked()
    {
        using var ctx = new BunitContext();
        Expect.True(!ctx.Render<UserCode.Terms>().Find("input").HasAttribute("checked"), "The box starts ticked.");
    }

    [Check("Join is disabled at first")]
    public void Disabled()
    {
        using var ctx = new BunitContext();
        Expect.True(ctx.Render<UserCode.Terms>().Find("button").HasAttribute("disabled"), "Join can be clicked before agreeing.");
    }

    [Check("Ticking the box enables Join")]
    public void Enables()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Terms>();
        try { cut.Find("input").Change(true); }
        catch (MissingEventHandlerException) { throw new CheckFailedException("Ticking does nothing yet: bind the checkbox."); }
        Expect.True(!cut.Find("button").HasAttribute("disabled"), "Join is still disabled after agreeing.");
    }
}
