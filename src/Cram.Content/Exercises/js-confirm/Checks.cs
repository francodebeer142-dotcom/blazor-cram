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

public class ConfirmChecks
{
    static string After(bool answer)
    {
        using var ctx = new BunitContext();
        ctx.JSInterop.Setup<bool>("confirm", "Delete?").SetResult(answer);
        var cut = ctx.Render<UserCode.Confirm>();
        try { cut.Find("button").Click(); }
        catch (MissingEventHandlerException) { throw new CheckFailedException("Clicking does nothing yet: the button needs an @onclick."); }
        catch (JSRuntimeUnhandledInvocationException) { throw new CheckFailedException("It did not call confirm(\"Delete?\") as asked."); }
        return cut.Find("p").TextContent;
    }

    [Check("Starts as Nothing yet")]
    public void Starts()
    {
        using var ctx = new BunitContext();
        Expect.Text("Nothing yet", ctx.Render<UserCode.Confirm>().Find("p").TextContent, "Before a click");
    }

    [Check("confirm returns true: Deleted")]
    public void Yes() => Expect.Text("Deleted", After(true), "After confirming");

    [Check("confirm returns false: Kept")]
    public void No() => Expect.Text("Kept", After(false), "After cancelling");
}
