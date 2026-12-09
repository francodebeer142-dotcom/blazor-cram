using System.Diagnostics;
using Cram.Content;
using Cram.Runner;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<ContentLibrary>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(_ => new ProgressStore(
    Environment.GetEnvironmentVariable("BLAZORCRAM_PROGRESS_PATH") is { Length: > 0 } p ? p
        : Path.Combine(Path.GetTempPath(), "blazorcram-dev", "progress.db")));
builder.Services.AddSingleton<StudyState>();
// The runner is tools/Cram.RunnerHost, built beside this host.
var runnerDll = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Cram.RunnerHost", "bin",
    AppContext.BaseDirectory.Contains("Release") ? "Release" : "Debug", "net10.0", "Cram.RunnerHost.dll"));
builder.Services.AddSingleton(_ => new RunnerClient(() => new ProcessStartInfo("dotnet") { ArgumentList = { runnerDll } }));

var app = builder.Build();
app.MapStaticAssets();
app.UseAntiforgery();
app.MapRazorComponents<Cram.DevHost.App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(Cram.UI.Main).Assembly);
app.Run();
