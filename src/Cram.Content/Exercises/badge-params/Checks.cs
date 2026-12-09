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

public class BadgeChecks
{
    [Check("Text New shows New")]
    public void Text()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.Badge>(("Text", "New")));
        Expect.Text("New", cut.Find("span").TextContent, "The badge text");
    }

    [Check("Without a Color the class is badge grey")]
    public void DefaultColor()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.Badge>(("Text", "New")));
        Expect.Equal("badge grey", cut.Find("span").GetAttribute("class"), "The class");
    }

    [Check("Color red makes the class badge red")]
    public void Red()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.Badge>(("Text", "New"), ("Color", "red")));
        Expect.Equal("badge red", cut.Find("span").GetAttribute("class"), "The class");
    }
}
