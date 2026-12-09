using Bunit;
using Cram.Sandbox;
using Bunit.TestDoubles;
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

public class NavChecks
{
    [Check("The button says Open 42")]
    public void Text()
    {
        using var ctx = new BunitContext();
        Expect.Text("Open 42", ctx.Render<UserCode.Home>().Find("button").TextContent, "The button");
    }

    [Check("Clicking goes to /product/42")]
    public void Goes()
    {
        using var ctx = new BunitContext();
        var nav = ctx.Services.GetRequiredService<BunitNavigationManager>();
        var cut = ctx.Render<UserCode.Home>();
        try { cut.Find("button").Click(); }
        catch (MissingEventHandlerException) { throw new CheckFailedException("Clicking does nothing yet: the button needs an @onclick."); }
        Expect.Equal("/product/42", new Uri(nav.Uri).AbsolutePath, "The address after the click");
    }
}
