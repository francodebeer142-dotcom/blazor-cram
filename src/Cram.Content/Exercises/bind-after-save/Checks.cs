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

public class AfterChecks
{
    [Check("Changing the name to Ada shows Name: Ada")]
    public void Name()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Settings>();
        cut.Find("input").Change("Ada");
        Expect.Text("Name: Ada", cut.FindAll("p")[0].TextContent, "After the change");
    }

    [Check("One change shows Saved 1 times")]
    public void Saved()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Settings>();
        cut.Find("input").Change("Ada");
        Expect.Text("Saved 1 times", cut.FindAll("p")[1].TextContent, "After one change");
    }
}
