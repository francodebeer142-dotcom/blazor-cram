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

public class ThemeChecks
{
    [Check("Inside ThemeRoot the button's class is dark")]
    public void Dark()
    {
        using var ctx = new BunitContext();
        Expect.Equal("dark", ctx.Render<UserCode.ThemeRoot>().Find("button").GetAttribute("class"), "The class");
    }

    [Check("On its own the button's class is light")]
    public void Light()
    {
        using var ctx = new BunitContext();
        Expect.Equal("light", ctx.Render<UserCode.ThemedButton>().Find("button").GetAttribute("class"), "The class");
    }
}
