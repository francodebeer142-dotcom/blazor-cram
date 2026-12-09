using Cram.Content;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<ContentLibrary>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(_ => new ProgressStore(
    Environment.GetEnvironmentVariable("BLAZORCRAM_PROGRESS_PATH") is { Length: > 0 } p ? p
        : Path.Combine(Path.GetTempPath(), "blazorcram-dev", "progress.db")));
builder.Services.AddSingleton<StudyState>();

var app = builder.Build();
app.MapStaticAssets();
app.UseAntiforgery();
app.MapRazorComponents<Cram.DevHost.App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(Cram.UI.Main).Assembly);
app.Run();
