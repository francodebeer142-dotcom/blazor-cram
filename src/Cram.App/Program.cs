using System.IO;
using System.Text;

namespace Cram.App;

/// <summary>
/// One program, two jobs. Started normally it is the app. Started with the runner switch it is
/// the runner: the separate process that compiles and runs the learner's programs and checks,
/// so code that never ends or crashes can be stopped without touching the app.
/// </summary>
public static class Program
{
    public const string RunnerSwitch = "--runner";

    [STAThread]
    public static int Main(string[] args)
    {
        if (args is [RunnerSwitch])
        {
            var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
            var protocol = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
            Cram.Runner.RunnerLoop.Run(input, protocol);
            return 0;
        }

        var app = new App();
        app.InitializeComponent();
        return app.Run();
    }
}
