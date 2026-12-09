using Bunit;
using Cram.Sandbox;
using System.Net.Http;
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

sealed class FakeHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> answer) : HttpMessageHandler
{
    public List<string> Paths { get; } = [];
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Paths.Add(request.RequestUri!.AbsolutePath);
        return answer(request);
    }

    public static Task<HttpResponseMessage> Json(string json, System.Net.HttpStatusCode status = System.Net.HttpStatusCode.OK) =>
        Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") });
}

public class ErrorChecks
{
    static string Shown(Task<HttpResponseMessage> answer)
    {
        using var ctx = new BunitContext();
        ctx.Services.AddSingleton(new HttpClient(new FakeHandler(_ => answer)) { BaseAddress = new Uri("http://api/") });
        try
        {
            var cut = ctx.Render<UserCode.Weather>();
            return cut.Find("p").TextContent;
        }
        catch (Exception e) when (e is not CheckFailedException) { throw new CheckFailedException($"The page crashed: {e.GetType().Name}: {e.Message}"); }
    }

    [Check("A good answer shows the weather")]
    public void Good() => Expect.Text("Sunny", Shown(FakeHandler.Json("\"Sunny\"")), "The weather");

    [Check("A 500 error shows Could not load")]
    public void Bad() => Expect.Text("Could not load", Shown(FakeHandler.Json("", System.Net.HttpStatusCode.InternalServerError)), "After an error");
}
