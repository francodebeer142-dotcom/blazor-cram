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

public class HelloChecks
{
    [Check("The heading says Hello, Ada!")]
    public void Heading()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Hello>();
        Expect.Text("Hello, Ada!", cut.Find("h1").TextContent, "The heading");
    }
}
