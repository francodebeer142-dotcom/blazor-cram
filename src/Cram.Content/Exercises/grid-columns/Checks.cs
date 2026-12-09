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

public class GridChecks
{
    static List<string> Rows(BunitContext ctx)
    {
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = ctx.Render<UserCode.People>();
        return cut.FindAll("tbody tr").Select(tr => string.Join(" ", tr.QuerySelectorAll("td").Select(td => td.TextContent.Trim()))).Where(s => s.Length > 0).ToList();
    }

    [Check("There is a table with a row per person")]
    public void Count()
    {
        using var ctx = new BunitContext();
        Expect.Equal(2, Rows(ctx).Count, "Rows");
    }

    [Check("The rows read Ada 36 and Grace 85")]
    public void Cells()
    {
        using var ctx = new BunitContext();
        Expect.Equal("Ada 36 | Grace 85", string.Join(" | ", Rows(ctx)), "The rows");
    }
}
