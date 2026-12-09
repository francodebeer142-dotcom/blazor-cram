using Cram.Engine;
using Microsoft.Extensions.DependencyInjection;

namespace Cram.App;

public partial class MainWindow : System.Windows.Window
{
    public MainWindow()
    {
        InitializeComponent();
        var services = new ServiceCollection();
        services.AddWpfBlazorWebView();
#if DEBUG
        services.AddBlazorWebViewDeveloperTools();
#endif
        Resources.Add("services", services.BuildServiceProvider());

        // Load the compiler in the background so the first Run is fast.
        Task.Run(SnippetCompiler.Warm);
    }
}
