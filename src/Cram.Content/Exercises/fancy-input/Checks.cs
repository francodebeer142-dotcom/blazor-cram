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

public class FancyChecks
{
    [Check("placeholder and id reach the input")]
    public void Passes()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.FancyInput>(("placeholder", "Name"), ("id", "n")));
        var input = cut.Find("input");
        Expect.Equal("Name", input.GetAttribute("placeholder"), "The placeholder");
        Expect.Equal("n", input.GetAttribute("id"), "The id");
    }

    [Check("Without a class it stays fancy")]
    public void Default()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.FancyInput>(("placeholder", "Name")));
        Expect.Equal("fancy", cut.Find("input").GetAttribute("class"), "The class");
    }

    [Check("class=\"big\" from the parent wins")]
    public void ParentWins()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.FancyInput>(("class", "big")));
        Expect.Equal("big", cut.Find("input").GetAttribute("class"), "The class");
    }
}
