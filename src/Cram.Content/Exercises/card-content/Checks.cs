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

public class CardChecks
{
    [Check("The title Hi is in the <h3>")]
    public void Title()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.Card>(("Title", "Hi")));
        Expect.Text("Hi", cut.Find("div.card h3").TextContent, "The heading");
    }

    [Check("The content <p>Body</p> is inside the card")]
    public void Content()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(Make.Comp<UserCode.Card>(("Title", "Hi"), ("ChildContent", (RenderFragment)(b => b.AddMarkupContent(0, "<p>Body</p>")))));
        var p = cut.FindAll("div.card p");
        Expect.True(p.Count == 1, "The content is not inside the card.");
        Expect.Text("Body", p[0].TextContent, "The content");
    }
}
