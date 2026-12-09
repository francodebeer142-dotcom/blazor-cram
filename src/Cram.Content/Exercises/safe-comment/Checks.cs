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

public class SafeChecks
{
    [Check("Hello shows Hello")]
    public void Plain()
    {
        using var ctx = new BunitContext();
        Expect.Text("Hello", ctx.Render(Make.Comp<UserCode.Comment>(("Text", "Hello"))).Find("p").TextContent, "The comment");
    }

    [Check("<b>hi</b> is shown as text, not as bold")]
    public void Encoded()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.Comment>(("Text", "<b>hi</b>")));
        Expect.Equal(0, cut.FindAll("p b").Count, "Bold elements made from the user's text");
        Expect.Text("<b>hi</b>", cut.Find("p").TextContent, "The comment");
    }
}
