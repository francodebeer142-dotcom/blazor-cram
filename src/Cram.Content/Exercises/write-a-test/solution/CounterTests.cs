using Bunit;
using UserCode;

public class CounterTests
{
    public void Two_clicks_with_step_3_show_6()
    {
        using var ctx = new BunitContext();
        var cut = ctx.⟦Render<Counter>⟧(ps => ps.Add(p => p.Step, ⟦3⟧));

        cut.Find("button").⟦Click()⟧;
        cut.Find("button").Click();

        cut.Find("p").⟦MarkupMatches⟧("<p>Count: 6</p>");
    }
}
