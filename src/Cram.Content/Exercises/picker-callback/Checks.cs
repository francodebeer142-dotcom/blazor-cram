using Bunit;
using Cram.Sandbox;

public class PickerCallbackChecks
{
    [Check("Starts as You picked: nothing")]
    public void Starts()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Chosen>();
        Expect.Text("You picked: nothing", cut.Find("p").TextContent, "Before any click");
    }

    [Check("Picker has an OnPicked parameter of type EventCallback<string>")]
    public void HasParameter()
    {
        var property = typeof(UserCode.Picker).GetProperty("OnPicked");
        Expect.True(property is not null, "Picker has no OnPicked property yet.");
        Expect.Equal(typeof(Microsoft.AspNetCore.Components.EventCallback<string>), property!.PropertyType, "The type of OnPicked");
    }

    [Check("Clicking Green shows You picked: Green")]
    public void Picks()
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Chosen>();
        var green = cut.FindAll("button").FirstOrDefault(b => b.TextContent.Trim() == "Green");
        Expect.True(green is not null, "There is no Green button.");
        try { green!.Click(); }
        catch (Bunit.MissingEventHandlerException)
        {
            throw new CheckFailedException("Clicking an option does nothing yet: the buttons need an @onclick.");
        }
        Expect.Text("You picked: Green", cut.Find("p").TextContent, "After clicking Green");
    }
}
