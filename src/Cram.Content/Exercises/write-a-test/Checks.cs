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

public class TestChecks
{
    static Exception? Run(bool broken)
    {
        UserCode.Counter.Broken = broken;
        try { new CounterTests().Two_clicks_with_step_3_show_6(); return null; }
        catch (Exception e) { return e; }
        finally { UserCode.Counter.Broken = false; }
    }

    [Check("Your test passes on the real counter")]
    public void Passes()
    {
        var e = Run(broken: false);
        Expect.True(e is null, $"Your test failed on the real counter: {e?.Message}");
    }

    [Check("Your test fails on a broken counter")]
    public void Catches() => Expect.True(Run(broken: true) is not null, "Your test still passes when the counter is broken, so it checks nothing yet.");
}
