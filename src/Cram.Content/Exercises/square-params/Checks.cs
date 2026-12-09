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

public class SquareChecks
{
    [Check("N = 3 shows 3² = 9")]
    public void Three()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Square>(ps => ps.Add(p => p.N, 3));
        Expect.Text("3² = 9", cut.Find("p").TextContent, "With N = 3");
    }

    [Check("Changing N to 4 shows 4² = 16")]
    public void Changes()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Square>(ps => ps.Add(p => p.N, 3));
        cut.Render(ps => ps.Add(p => p.N, 4));
        Expect.Text("4² = 16", cut.Find("p").TextContent, "After N changes to 4");
    }
}
