using System.Reflection;
using System.Runtime.Loader;
using Microsoft.AspNetCore.Components;

namespace Cram.Engine;

/// <summary>
/// One compiled run of the learner's code, loaded so it can be thrown away
/// (the next run loads fresh and this one is unloaded).
/// </summary>
public sealed class LoadedCode : IDisposable
{
    readonly AssemblyLoadContext context;

    public Assembly Assembly { get; }

    public LoadedCode(byte[] assemblyBytes)
    {
        context = new AssemblyLoadContext("usercode", isCollectible: true);
        using var stream = new MemoryStream(assemblyBytes);
        Assembly = context.LoadFromStream(stream);
    }

    /// <summary>The component the learner wrote, by class name (the .razor file name).</summary>
    public Type? FindComponent(string name) =>
        Assembly.GetTypes().FirstOrDefault(t =>
            typeof(IComponent).IsAssignableFrom(t) && !t.IsAbstract &&
            (t.Name == name || t.FullName == $"{SnippetCompiler.RootNamespace}.{name}"));

    public void Dispose() => context.Unload();
}
