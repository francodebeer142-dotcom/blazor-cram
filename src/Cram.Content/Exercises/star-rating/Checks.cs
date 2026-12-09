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

public class StarChecks
{
    [Check("Stars has a ValueChanged parameter of type EventCallback<int>")]
    public void HasCallback()
    {
        var property = typeof(UserCode.Stars).GetProperty("ValueChanged");
        Expect.True(property is not null, "Stars has no ValueChanged property yet.");
        Expect.Equal(typeof(EventCallback<int>), property!.PropertyType, "The type of ValueChanged");
    }

    [Check("Clicking the 4th star shows Rating: 4 and lights 4 stars")]
    public void Clicks()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.RatingPage>();
        try { cut.FindAll("button")[3].Click(); }
        catch (MissingEventHandlerException) { throw new CheckFailedException("Clicking a star does nothing yet: the buttons need an @onclick."); }
        Expect.Text("Rating: 4", cut.Find("p").TextContent, "After clicking the 4th star");
        Expect.Equal(4, cut.FindAll("button.on").Count, "Stars lit");
    }
}
