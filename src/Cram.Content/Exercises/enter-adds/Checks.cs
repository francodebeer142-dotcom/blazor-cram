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

public class EnterChecks
{
    static void Key(IRenderedComponent<UserCode.TodoInput> cut, string key)
    {
        try { cut.Find("input").KeyDown(new KeyboardEventArgs { Key = key }); }
        catch (MissingEventHandlerException) { throw new CheckFailedException("Pressing a key does nothing yet: the input needs an @onkeydown."); }
    }

    [Check("Typing Milk and pressing Enter adds Milk")]
    public void Adds()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.TodoInput>();
        cut.Find("input").Input("Milk");
        Key(cut, "Enter");
        Expect.Equal("Milk", string.Join(", ", cut.FindAll("li").Select(l => l.TextContent.Trim())), "The list");
    }

    [Check("Enter empties the box")]
    public void Clears()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.TodoInput>();
        cut.Find("input").Input("Milk");
        Key(cut, "Enter");
        Expect.Equal("", cut.Find("input").GetAttribute("value") ?? "", "The box after Enter");
    }

    [Check("Other keys add nothing")]
    public void OtherKeys()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.TodoInput>();
        cut.Find("input").Input("Milk");
        Key(cut, "a");
        Expect.Equal(0, cut.FindAll("li").Count, "Items after pressing a");
    }
}
