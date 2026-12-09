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

public class StockChecks
{
    [Check("Count 3 shows In stock: 3")]
    public void InStock()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.Stock>(("Count", 3)));
        Expect.Text("In stock: 3", cut.Find("p").TextContent, "With Count 3");
    }

    [Check("Count 0 shows Sold out")]
    public void SoldOut()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.Stock>(("Count", 0)));
        Expect.Text("Sold out", cut.Find("p").TextContent, "With Count 0");
    }
}
