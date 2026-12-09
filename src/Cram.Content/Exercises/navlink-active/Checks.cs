using Bunit;
using Cram.Sandbox;
using Bunit.TestDoubles;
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

public class MenuChecks
{
    static (string? Home, string? Counter) Classes(string page)
    {
        using var ctx = new BunitContext();
        ctx.Services.GetRequiredService<BunitNavigationManager>().NavigateTo(page);
        var links = ctx.Render<UserCode.Menu>().FindAll("a");
        return (links[0].GetAttribute("class"), links[1].GetAttribute("class"));
    }

    [Check("On /counter the Counter link is active")]
    public void CounterActive() => Expect.True(Classes("counter").Counter?.Contains("active") == true, "On /counter, the Counter link has no active class.");

    [Check("On /counter the Home link is not active")]
    public void HomeNot() => Expect.True(Classes("counter").Home?.Contains("active") != true, "On /counter, the Home link is active too.");

    [Check("On the home page the Home link is active")]
    public void HomeActive() => Expect.True(Classes("").Home?.Contains("active") == true, "On the home page, the Home link has no active class.");
}
