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

public class SaverChecks
{
    [Check("Starts as Not saved")]
    public void Starts()
    {
        using var ctx = new BunitContext();
        Expect.Text("Not saved", ctx.Render<UserCode.Saver>().Find("p").TextContent, "Before a click");
    }

    [Check("After the click it ends on Saved")]
    public void Saves()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Saver>();
        try { cut.Find("button").Click(); }
        catch (MissingEventHandlerException) { throw new CheckFailedException("Clicking does nothing yet: the button needs an @onclick."); }
        try { cut.WaitForAssertion(() => Expect.Text("Saved", cut.Find("p").TextContent, "After the save"), TimeSpan.FromSeconds(2)); }
        catch (Exception e) when (e is not CheckFailedException) { throw new CheckFailedException($"After the save: expected \"Saved\", got \"{cut.Find("p").TextContent}\"."); }
    }
}
