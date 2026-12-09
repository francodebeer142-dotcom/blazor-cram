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

public class UsersChecks
{
    [Check("Shows Loading… while waiting")]
    public void Waiting()
    {
        using var ctx = new BunitContext();
        var never = new TaskCompletionSource<HttpResponseMessage>();
        ctx.Services.AddSingleton(new HttpClient(new FakeHandler(_ => never.Task)) { BaseAddress = new Uri("http://api/") });
        Expect.Text("Loading…", ctx.Render<UserCode.Users>().Find("p").TextContent, "While waiting");
    }

    [Check("Asks for /users and shows Ada and Grace")]
    public void Loads()
    {
        using var ctx = new BunitContext();
        var handler = new FakeHandler(r => r.RequestUri!.AbsolutePath == "/users"
            ? FakeHandler.Json("[{\"name\":\"Ada\"},{\"name\":\"Grace\"}]")
            : FakeHandler.Json("", System.Net.HttpStatusCode.NotFound));
        ctx.Services.AddSingleton(new HttpClient(handler) { BaseAddress = new Uri("http://api/") });
        IRenderedComponent<UserCode.Users>? cut = null;
        try { cut = ctx.Render<UserCode.Users>(); }
        catch (HttpRequestException e) { throw new CheckFailedException($"The request failed ({e.Message}). It asked for {string.Join(", ", handler.Paths)}."); }
        cut.WaitForAssertion(() => Expect.Equal("Ada, Grace", string.Join(", ", cut.FindAll("li").Select(l => l.TextContent.Trim())), "The names"), TimeSpan.FromSeconds(2));
    }
}
