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

public class PageChecks
{
    static IRenderedComponent<UserCode.Pages> Render(BunitContext ctx)
    {
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx.Render<UserCode.Pages>();
    }

    [Check("The first page starts with Ada")]
    public void First()
    {
        using var ctx = new BunitContext();
        var cut = Render(ctx);
        Expect.Text("Ada", cut.FindAll("tbody tr td").First().TextContent, "The first row");
    }

    [Check("The first page shows 2 rows")]
    public void Two()
    {
        using var ctx = new BunitContext();
        var rows = Render(ctx).FindAll("tbody tr").Count(tr => tr.TextContent.Trim().Length > 0);
        Expect.Equal(2, rows, "Rows on the first page");
    }

    [Check("There is a paginator")]
    public void Paginator()
    {
        using var ctx = new BunitContext();
        Expect.True(Render(ctx).FindAll(".paginator").Count == 1, "There is no Paginator.");
    }
}
