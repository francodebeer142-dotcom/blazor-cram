using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Cram.Content;

/// <summary>Light syntax colouring for Razor and C# samples; returns HTML with escaped text.</summary>
public static partial class CodeHighlighter
{
    [GeneratedRegex("""(//[^\n]*|@\*[\s\S]*?\*@|"(?:[^"\\\n]|\\.)*"|@[A-Za-z]+|\b(?:public|private|protected|internal|class|void|int|string|bool|double|var|new|return|async|await|Task|ValueTask|if|else|foreach|for|in|null|true|false|override|using|static|readonly|partial|get|set|this|event|default|is|not|record|typeof)\b|</?[A-Z][\w.]*)""")]
    private static partial Regex Token();

    public static string ToHtml(string code)
    {
        var sb = new StringBuilder();
        var last = 0;
        foreach (Match m in Token().Matches(code))
        {
            sb.Append(WebUtility.HtmlEncode(code[last..m.Index]));
            var t = m.Value;
            var cls = t.StartsWith("//") || t.StartsWith("@*") ? "c" : t[0] == '"' ? "s" : t[0] == '<' ? "t" : "k";
            sb.Append("<span class=\"").Append(cls).Append("\">").Append(WebUtility.HtmlEncode(t)).Append("</span>");
            last = m.Index + m.Length;
        }
        return sb.Append(WebUtility.HtmlEncode(code[last..])).ToString();
    }
}
