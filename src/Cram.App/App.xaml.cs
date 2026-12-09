using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace Cram.App;

public partial class App : Application
{
    /// <summary>Where a crash is written, so a failed start can be read afterwards.</summary>
    public static string CrashLog { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BlazorCram", "crash.log");

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) => Write(args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Write(args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) => Write(args.Exception);
        base.OnStartup(e);
    }

    static void Write(Exception? ex)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CrashLog)!);
            File.AppendAllText(CrashLog, $"{DateTime.UtcNow:u}\n{ex}\n\n");
        }
        catch
        {
            // Nothing more can be done if the log itself cannot be written.
        }
    }
}
