using System.Text.RegularExpressions;

namespace Cram.Content;

/// <summary>One file of a lesson's code sample. Razor and C# files are compiled by the tests.</summary>
public sealed record SampleFile(string Name, string Text)
{
    public bool IsCSharp => Name.EndsWith(".razor", StringComparison.Ordinal) || Name.EndsWith(".cs", StringComparison.Ordinal);
}

/// <summary>
/// A lesson's code is one or more files, each starting with a line that names it:
/// <c>@* Counter.razor *@</c>, <c>// Program.cs</c>, <c>/* Card.razor.css */</c>,
/// <c>&lt;!-- MainWindow.xaml --&gt;</c> or <c># Terminal</c>.
/// </summary>
public static partial class Samples
{
    [GeneratedRegex(@"^(?:@\* (?<n>[\w./]+\.razor) \*@|// (?<n>[\w./]+\.(?:cs|js))|/\* (?<n>[\w./]+\.css) \*/|<!-- (?<n>[\w./]+\.\w+) -->|# (?<n>Terminal))$")]
    private static partial Regex Header();

    public static IReadOnlyList<SampleFile> Split(string code)
    {
        var files = new List<SampleFile>();
        string? name = null;
        var lines = new List<string>();
        void Flush()
        {
            if (name is not null) files.Add(new SampleFile(name, string.Join('\n', lines).Trim('\n') + "\n"));
            lines.Clear();
        }
        foreach (var line in code.Replace("\r\n", "\n").Split('\n'))
        {
            var m = Header().Match(line);
            if (m.Success)
            {
                Flush();
                name = m.Groups["n"].Value;
            }
            else if (name is null && line.Trim().Length > 0)
                throw new FormatException($"A code sample must start with a line naming its file, not \"{line}\".");
            else lines.Add(line);
        }
        Flush();
        return files;
    }
}
