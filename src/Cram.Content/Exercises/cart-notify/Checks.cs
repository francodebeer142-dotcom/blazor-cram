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

public class CartChecks
{
    [Check("Adding twice puts two items in CartState")]
    public void Adds()
    {
        using var ctx = new BunitContext();
        var cart = new CartState();
        ctx.Services.AddSingleton(cart);
        var cut = ctx.Render<UserCode.Shop>();
        cut.Find("button").Click();
        cut.Find("button").Click();
        Expect.Equal(2, cart.Items.Count, "Items in the cart");
    }

    [Check("CartCount shows 2 items after two adds")]
    public void Shows()
    {
        using var ctx = new BunitContext();
        ctx.Services.AddSingleton(new CartState());
        var cut = ctx.Render<UserCode.Shop>();
        cut.Find("button").Click();
        cut.Find("button").Click();
        cut.WaitForAssertion(() => Expect.Text("2 items", cut.Find("p").TextContent, "The count"), TimeSpan.FromSeconds(2));
    }
}
