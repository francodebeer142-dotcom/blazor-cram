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

public class TemplateChecks
{
    [Check("ItemList is generic")]
    public void Generic() => Expect.True(typeof(UserCode.Names).Assembly.GetTypes().Any(t => t.Name == "ItemList`1"), "ItemList has no @typeparam.");

    [Check("Names shows <li><b>Ada</b></li><li><b>Grace</b></li>")]
    public void Shows()
    {
        using var ctx = new BunitContext();
        var bold = ctx.Render<UserCode.Names>().FindAll("li b").Select(b => b.TextContent.Trim());
        Expect.Equal("Ada, Grace", string.Join(", ", bold), "The bold names");
    }
}
