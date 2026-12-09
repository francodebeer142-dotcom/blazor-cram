using System.Windows;
using Cram.Content;
using Cram.Engine;
using Microsoft.AspNetCore.Components.WebView;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Web.WebView2.Core;

namespace Cram.App;

public partial class MainWindow : Window
{
    /// <summary>
    /// Set only by the automated Windows check: opens a debugging port on the app's
    /// web view so Playwright can drive the real app. Never set in normal use.
    /// </summary>
    const string TestPortVariable = "BLAZORCRAM_TEST_PORT";

    /// <summary>Set only by the automated Windows check: where to keep progress.</summary>
    const string ProgressPathVariable = "BLAZORCRAM_PROGRESS_PATH";

    public MainWindow()
    {
        InitializeComponent();
        FitToScreen();

        var services = new ServiceCollection();
        services.AddWpfBlazorWebView();
        services.AddSingleton<ContentLibrary>();
        services.AddSingleton(TimeProvider.System);
        // The automated Windows check points progress at its own file; normal use keeps the default.
        services.AddSingleton(_ => new ProgressStore(Environment.GetEnvironmentVariable(ProgressPathVariable) is { Length: > 0 } p ? p : null));
        services.AddSingleton<StudyState>();
#if DEBUG
        services.AddBlazorWebViewDeveloperTools();
#endif
        Resources.Add("services", services.BuildServiceProvider());
        webView.BlazorWebViewInitializing += OnWebViewInitializing;

        // Load the compiler in the background so the first Run is fast.
        Task.Run(SnippetCompiler.Warm);
    }

    void FitToScreen()
    {
        var area = SystemParameters.WorkArea;
        if (Width > area.Width || Height > area.Height)
        {
            Width = Math.Min(Width, area.Width);
            Height = Math.Min(Height, area.Height);
            WindowState = WindowState.Maximized;
        }
    }

    static void OnWebViewInitializing(object? sender, BlazorWebViewInitializingEventArgs e)
    {
        if (int.TryParse(Environment.GetEnvironmentVariable(TestPortVariable), out var port))
            e.EnvironmentOptions = new CoreWebView2EnvironmentOptions($"--remote-debugging-port={port}");
    }
}
