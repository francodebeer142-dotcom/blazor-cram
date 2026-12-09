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

public class SectionChecks
{
    [Check("Editor's text shows")]
    public void Text()
    {
        using var ctx = new BunitContext();
        Expect.Text("Editing", ctx.Render<UserCode.Shell>().Find("p").TextContent, "The editor");
    }

    [Check("The Save button is in the header")]
    public void InHeader()
    {
        using var ctx = new BunitContext();
        Expect.Equal(1, ctx.Render<UserCode.Shell>().FindAll("header button").Count, "Buttons in the header");
    }
}
