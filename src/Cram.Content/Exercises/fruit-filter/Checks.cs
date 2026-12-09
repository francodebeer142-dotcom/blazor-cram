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

public class FilterChecks
{
    static string Shown(IRenderedComponent<UserCode.Filter> cut) => string.Join(", ", cut.FindAll("li").Select(l => l.TextContent.Trim()));

    static void Type(IRenderedComponent<UserCode.Filter> cut, string text)
    {
        try { cut.Find("input").Input(text); }
        catch (MissingEventHandlerException) { throw new CheckFailedException("The list doesn't change while typing: bind on the input event."); }
    }

    [Check("Typing an shows Banana, Mango")]
    public void An()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Filter>();
        Type(cut, "an");
        Expect.Equal("Banana, Mango", Shown(cut), "After typing an");
    }

    [Check("Typing ch shows Cherry (case is ignored)")]
    public void Ch()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Filter>();
        Type(cut, "ch");
        Expect.Equal("Cherry", Shown(cut), "After typing ch");
    }
}
