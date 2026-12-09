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

public class FocusChecks
{
    [Check("Renders the input")]
    public void Input()
    {
        using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        Expect.Equal(1, ctx.Render<UserCode.NameBox>().FindAll("input#name").Count, "Inputs");
    }

    [Check("Calls focusFirst once, even after three renders")]
    public void Once()
    {
        using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = ctx.Render<UserCode.NameBox>();
        cut.Render();
        cut.Render();
        Expect.Equal(1, ctx.JSInterop.Invocations.Count(i => i.Identifier == "focusFirst"), "Calls to focusFirst");
    }
}
