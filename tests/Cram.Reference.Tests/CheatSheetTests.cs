using System.Reflection;
using System.Text.RegularExpressions;
using Cram.Content;
using Microsoft.AspNetCore.Components;

namespace Cram.Reference.Tests;

/// <summary>
/// The cheat sheet is complete: every built-in component and every DOM event that ASP.NET
/// Core 10 ships, every member of ComponentBase, and every Razor directive and directive
/// attribute a component can use. Components, events and members are read from the framework
/// itself, so a new one in a later version fails this test until the sheet has it.
/// </summary>
public class CheatSheetTests
{
    static readonly string Sheet = string.Join("\n", new ContentLibrary().CheatSheet.SelectMany(s => s.Rows).Select(r => r.Write));

    static bool Has(string name) => Regex.IsMatch(Sheet, $@"(?<![\w@]){Regex.Escape(name)}(?![\w])");

    /// <summary>The Razor syntax reference's directives and directive attributes for components.</summary>
    static readonly string[] Razor =
    [
        "@attribute", "@code", "@functions", "@implements", "@inherits", "@inject", "@layout", "@namespace",
        "@page", "@preservewhitespace", "@rendermode", "@typeparam", "@using",
        "@attributes", "@bind", "@bind:event", "@bind:format", "@bind:culture", "@bind:get", "@bind:set", "@bind:after",
        "@bind-Value", "@formname", "@key", "@ref", "@onclick:preventDefault", "@onclick:stopPropagation",
        "@if", "@switch", "@for", "@foreach", "@while", "@do", "@try", "@lock", "@*", "@@", "@:", "<text>",
    ];

    static readonly string[] Assemblies =
    [
        "Microsoft.AspNetCore.Components", "Microsoft.AspNetCore.Components.Web", "Microsoft.AspNetCore.Components.Forms",
        "Microsoft.AspNetCore.Components.Authorization", "Microsoft.AspNetCore.Components.Endpoints",
        "Microsoft.AspNetCore.Components.Server", "Microsoft.AspNetCore.Components.QuickGrid",
    ];

    [Fact]
    public void Every_directive_and_directive_attribute()
    {
        Assert.All(Razor, d => Assert.True(Sheet.Contains(d, StringComparison.Ordinal), $"{d} is missing"));
    }

    [Fact]
    public void Every_built_in_component()
    {
        var components = Assemblies.Select(Assembly.Load)
            .SelectMany(a => a.GetExportedTypes())
            .Where(t => typeof(IComponent).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface
                && t.Namespace?.EndsWith(".Infrastructure", StringComparison.Ordinal) != true)
            .Select(t => t.Name.Split('`')[0])
            .Distinct()
            .ToList();
        Assert.True(components.Count >= 40, $"only {components.Count} components found");
        Assert.All(components, c => Assert.True(Has(c), $"{c} is missing"));
    }

    [Fact]
    public void Every_event()
    {
        var events = Assembly.Load("Microsoft.AspNetCore.Components.Web").GetTypes()
            .Where(t => t.Name == "EventHandlers")
            .SelectMany(t => t.GetCustomAttributes<EventHandlerAttribute>())
            .Select(a => "@" + a.AttributeName)
            .ToList();
        Assert.True(events.Count > 90, $"only {events.Count} events found");
        Assert.All(events, e => Assert.True(Regex.IsMatch(Sheet, $@"{Regex.Escape(e)}(?![\w])"), $"{e} is missing"));
    }

    [Fact]
    public void Every_member_of_ComponentBase()
    {
        var members = typeof(ComponentBase)
            .GetMembers(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Where(m => m is MethodInfo { IsSpecialName: false } mi && (mi.IsFamily || mi.IsPublic)
                || m is PropertyInfo p && (p.GetMethod?.IsFamily == true || p.GetMethod?.IsPublic == true))
            .Select(m => m.Name)
            .Distinct()
            .ToList();
        Assert.Contains("OnAfterRenderAsync", members);
        Assert.All(members.Append("Dispose").Append("DisposeAsync"), m => Assert.True(Has(m), $"{m} is missing"));
    }
}
