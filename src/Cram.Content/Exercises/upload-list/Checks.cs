using Bunit;
using Cram.Sandbox;
using Microsoft.AspNetCore.Components.Forms;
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

public class UploadChecks
{
    static string Chosen(params InputFileContent[] files)
    {
        using var ctx = new BunitContext();
        var cut = ctx.Render<UserCode.Upload>();
        try { cut.FindComponent<InputFile>().UploadFiles(files); }
        catch (Exception e) when (e is not CheckFailedException) { throw new CheckFailedException($"Choosing files failed: {e.GetType().Name}: {e.Message}"); }
        return string.Join(", ", cut.FindAll("li").Select(l => l.TextContent.Trim()));
    }

    [Check("One file: a.txt (5 bytes)")]
    public void One() => Expect.Equal("a.txt (5 bytes)", Chosen(InputFileContent.CreateFromText("hello", "a.txt")), "The list");

    [Check("Two files are both listed")]
    public void Two() => Expect.Equal("a.txt (5 bytes), b.txt (2 bytes)",
        Chosen(InputFileContent.CreateFromText("hello", "a.txt"), InputFileContent.CreateFromText("hi", "b.txt")), "The list");
}
