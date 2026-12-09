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

public class RecheckChecks
{
    static string Click(Action<BunitAuthorizationContext> who)
    {
        using var ctx = new BunitContext();
        who(ctx.AddAuthorization());
        var cut = ctx.Render<UserCode.Remove>();
        cut.Find("button").Click();
        return cut.Find("p").TextContent;
    }

    [Check("An admin can delete")]
    public void Admin() => Expect.Text("Deleted", Click(a => { a.SetAuthorized("Ada"); a.SetRoles("Admin"); }), "For an admin");

    [Check("A signed-in user who isn't an admin can't")]
    public void User() => Expect.Text("Not allowed", Click(a => a.SetAuthorized("Bob")), "For Bob");
}
