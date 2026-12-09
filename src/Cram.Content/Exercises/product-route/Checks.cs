using Bunit;
using Cram.Sandbox;
using System.Reflection;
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

public class RouteChecks
{
    [Check("The route is /product/{Id:int}")]
    public void Route()
    {
        var routes = typeof(UserCode.Product).GetCustomAttributes<RouteAttribute>().Select(r => r.Template).ToList();
        Expect.True(routes.Count > 0, "Product has no @page yet.");
        Expect.Equal("/product/{Id:int}", routes[0], "The route");
    }

    [Check("Id 42 shows Product 42")]
    public void Shows()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.Product>(("Id", 42)));
        Expect.Text("Product 42", cut.Find("h1").TextContent, "The heading");
    }
}
