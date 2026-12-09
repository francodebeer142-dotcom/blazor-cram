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

public class GreeterChecks
{
    sealed class French : IGreeter { public string Greet(string name) => $"Bonjour, {name}"; }

    [Check("EnglishGreeter says Hello, Ada")]
    public void English() => Expect.Equal("Hello, Ada", new EnglishGreeter().Greet("Ada"), "EnglishGreeter");

    [Check("With a French IGreeter registered, it shows Bonjour, Ada")]
    public void Uses()
    {
        using var ctx = new BunitContext();
        ctx.Services.AddSingleton<IGreeter, French>();
        try
        {
            var cut = ctx.Render<UserCode.Greeting>();
            Expect.Text("Bonjour, Ada", cut.Find("p").TextContent, "The greeting");
        }
        catch (InvalidOperationException e) { throw new CheckFailedException(e.Message); }
    }
}
