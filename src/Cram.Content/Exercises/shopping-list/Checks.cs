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

public class ShoppingChecks
{
    [Check("Each item is an <li>, in order")]
    public void Items()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Shopping>();
        Expect.Equal("Milk, Bread, Eggs", string.Join(", ", cut.FindAll("li").Select(li => li.TextContent.Trim())), "The list");
    }

    [Check("The <p> says 3 items")]
    public void Count()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Shopping>();
        var p = cut.FindAll("p");
        Expect.True(p.Count > 0, "There is no <p> yet.");
        Expect.Text("3 items", p[0].TextContent, "The count");
    }
}
