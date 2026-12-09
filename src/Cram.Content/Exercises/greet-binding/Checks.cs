using Bunit;
using Cram.Sandbox;

public class GreetBindingChecks
{
    [Check("Empty box: Hello, stranger!")]
    public void Empty()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Greeting>();
        Expect.Text("Hello, stranger!", cut.Find("p").TextContent, "With nothing typed");
    }

    [Check("Typing updates the greeting at once (oninput)")]
    public void Typing()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Greeting>();
        try
        {
            cut.Find("input").Input("Ana");
        }
        catch (Bunit.MissingEventHandlerException)
        {
            throw new CheckFailedException("Typing in the box does nothing yet: it needs to update on every keystroke (the input event).");
        }
        Expect.Text("Hello, Ana!", cut.Find("p").TextContent, "After typing Ana");
    }

    [Check("Clearing the box goes back to stranger")]
    public void Clearing()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Greeting>();
        try
        {
            cut.Find("input").Input("Ana");
            cut.Find("input").Input("");
        }
        catch (Bunit.MissingEventHandlerException)
        {
            throw new CheckFailedException("Typing in the box does nothing yet.");
        }
        Expect.Text("Hello, stranger!", cut.Find("p").TextContent, "After clearing the box");
    }
}
