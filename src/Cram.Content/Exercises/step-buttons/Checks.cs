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

public class StepsChecks
{
    [Check("Starts at Total: 0")]
    public void Starts()
    {
        using var ctx = new BunitContext();
        Expect.Text("Total: 0", ctx.Render<UserCode.Steps>().Find("p").TextContent, "Before a click");
    }

    [Check("+5 then +10 shows Total: 15")]
    public void Adds()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Steps>();
        try
        {
            cut.FindAll("button")[1].Click();
            cut.FindAll("button")[2].Click();
        }
        catch (MissingEventHandlerException) { throw new CheckFailedException("Clicking does nothing yet: the buttons need an @onclick."); }
        Expect.Text("Total: 15", cut.Find("p").TextContent, "After +5 and +10");
    }
}
