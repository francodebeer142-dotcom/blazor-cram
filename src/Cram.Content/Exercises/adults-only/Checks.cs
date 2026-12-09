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

public class AdultChecks
{
    static IRenderedComponent<UserCode.Join> Submit(BunitContext ctx, string age)
    {
        var cut = ctx.Render<UserCode.Join>();
        cut.Find("input").Change(age);
        cut.Find("form").Submit();
        return cut;
    }

    [Check("Age 12 shows Adults only in the summary")]
    public void Child()
    {
        using var ctx = new BunitContext();
        var cut = Submit(ctx, "12");
        var items = cut.FindAll(".validation-errors li").Select(li => li.TextContent.Trim()).ToList();
        Expect.Equal("Adults only", string.Join(", ", items), "The summary");
        Expect.Equal(0, cut.FindAll("p").Count, "Welcome messages");
    }

    [Check("Age 30 shows Welcome")]
    public void Adult()
    {
        using var ctx = new BunitContext();
        Expect.Text("Welcome", Submit(ctx, "30").Find("p").TextContent, "After age 30");
    }
}
