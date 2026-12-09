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

public class SizeChecks
{
    [Check("Starts as Size: Small")]
    public void Starts()
    {
        using var ctx = new BunitContext();
        Expect.Text("Size: Small", ctx.Render<UserCode.SizePick>().Find("p").TextContent, "At first");
    }

    [Check("There is an option for each size")]
    public void Options()
    {
        using var ctx = new BunitContext();
        var options = ctx.Render<UserCode.SizePick>().FindAll("option").Select(o => o.TextContent.Trim());
        Expect.Equal("Small, Medium, Large", string.Join(", ", options), "The options");
    }

    [Check("Choosing Medium shows Size: Medium")]
    public void Picks()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.SizePick>();
        try { cut.Find("select").Change("Medium"); }
        catch (MissingEventHandlerException) { throw new CheckFailedException("Choosing does nothing yet: bind the select."); }
        Expect.Text("Size: Medium", cut.Find("p").TextContent, "After choosing Medium");
    }
}
