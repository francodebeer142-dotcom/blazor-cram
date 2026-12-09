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

public class QuoteChecks
{
    sealed class Counting : QuoteService
    {
        public int Calls;
        public override Task<string> GetAsync() { Calls++; return Task.FromResult("Be kind."); }
    }

    [Check("Shows the quote from the service")]
    public void Shows()
    {
        using var ctx = new BunitContext();
        ctx.Services.AddSingleton<QuoteService>(new Counting());
        var cut = ctx.Render<UserCode.Quote>();
        Expect.Text("Be kind.", cut.Find("p").TextContent, "After loading");
    }

    [Check("Asks the service once")]
    public void Once()
    {
        using var ctx = new BunitContext();
        var service = new Counting();
        ctx.Services.AddSingleton<QuoteService>(service);
        ctx.Render<UserCode.Quote>();
        Expect.Equal(1, service.Calls, "Calls to the service");
    }
}
