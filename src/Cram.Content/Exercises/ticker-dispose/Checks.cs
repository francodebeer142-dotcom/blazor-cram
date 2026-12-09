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

public class TickerChecks
{
    [Check("A tick shows Ticks: 1")]
    public void Ticks()
    {
        using var ctx = new BunitContext();
        var clock = new Clock();
        ctx.Services.AddSingleton(clock);
        var cut = ctx.Render<UserCode.Ticker>();
        clock.Raise();
        cut.WaitForAssertion(() => Expect.Text("Ticks: 1", cut.Find("p").TextContent, "After one tick"), TimeSpan.FromSeconds(2));
    }

    [Check("Disposing the component unsubscribes it")]
    public async Task Unsubscribes()
    {
        using var ctx = new BunitContext();
        var clock = new Clock();
        ctx.Services.AddSingleton(clock);
        ctx.Render<UserCode.Ticker>();
        Expect.Equal(1, clock.Listeners, "Listeners while shown");
        await ctx.DisposeComponentsAsync();
        Expect.Equal(0, clock.Listeners, "Listeners after it is disposed");
    }
}
