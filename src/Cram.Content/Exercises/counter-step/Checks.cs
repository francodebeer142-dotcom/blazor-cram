using Bunit;
using Cram.Sandbox;

public class CounterStepChecks
{
    [Check("Starts at Count: 0")]
    public void StartsAtZero()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Counter>();
        Expect.Text("Count: 0", cut.Find("p").TextContent, "Before any click");
    }

    [Check("Without a Step, each click adds 1")]
    public void DefaultStep()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Counter>();
        cut.Find("button").Click();
        Expect.Text("Count: 1", cut.Find("p").TextContent, "After one click");
    }

    [Check("With Step = 3, two clicks show Count: 6")]
    public void CustomStep()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render(b =>
        {
            b.OpenComponent<UserCode.Counter>(0);
            b.AddAttribute(1, "Step", 3);
            b.CloseComponent();
        });
        cut.Find("button").Click();
        cut.Find("button").Click();
        Expect.Text("Count: 6", cut.Find("p").TextContent, "After two clicks");
    }
}
