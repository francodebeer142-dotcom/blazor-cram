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

public class AdminChecks
{
    [Check("An admin sees Delete")]
    public void Admin()
    {
        using var ctx = new BunitContext();
        var auth = ctx.AddAuthorization();
        auth.SetAuthorized("Ada");
        auth.SetRoles("Admin");
        Expect.Equal(1, ctx.Render<UserCode.Orders>().FindAll("button").Count, "Delete buttons for an admin");
    }

    [Check("A signed-in user who isn't an admin doesn't")]
    public void User()
    {
        using var ctx = new BunitContext();
        ctx.AddAuthorization().SetAuthorized("Bob");
        Expect.Equal(0, ctx.Render<UserCode.Orders>().FindAll("button").Count, "Delete buttons for Bob");
    }

    [Check("Someone signed out doesn't")]
    public void Anonymous()
    {
        using var ctx = new BunitContext();
        ctx.AddAuthorization();
        Expect.Equal(0, ctx.Render<UserCode.Orders>().FindAll("button").Count, "Delete buttons when signed out");
    }
}
