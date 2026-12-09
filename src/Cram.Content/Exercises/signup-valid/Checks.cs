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

public class SignupChecks
{
    [Check("An empty form shows a message and no thanks")]
    public void Empty()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Signup>();
        cut.Find("form").Submit();
        Expect.Equal("", cut.Find("p").TextContent.Trim(), "The text after submitting an empty form");
        Expect.True(cut.FindAll(".validation-message").Count == 1, "There is no validation message for the empty email.");
    }

    [Check("ada@example.com shows Thanks, ada@example.com")]
    public void Valid()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Signup>();
        cut.Find("input").Change("ada@example.com");
        cut.Find("form").Submit();
        Expect.Text("Thanks, ada@example.com", cut.Find("p").TextContent, "After a valid submit");
    }
}
