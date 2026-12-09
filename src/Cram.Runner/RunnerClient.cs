using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Cram.Runner;

/// <summary>
/// The app's side of the runner: starts the runner process, sends it work, and enforces
/// the time limit. A run that goes over, or a runner that dies, is reported and the process
/// is replaced on the next run.
/// </summary>
public sealed class RunnerClient(Func<ProcessStartInfo> startInfo) : IDisposable
{
    /// <summary>Allowance for compiling (the first compile in a fresh runner loads the compiler).</summary>
    static readonly TimeSpan CompileLimit = TimeSpan.FromSeconds(60);

    readonly SemaphoreSlim gate = new(1, 1);
    Process? process;
    readonly StringBuilder stderr = new();

    /// <summary>Starts the runner and loads the compiler, so the first real run is quick.</summary>
    public Task WarmAsync() => RunAsync(new RunRequest(RunKind.Warm, []));

    public async Task<RunResult> RunAsync(RunRequest request, CancellationToken cancel = default)
    {
        await gate.WaitAsync(cancel);
        try
        {
            var p = await EnsureStartedAsync();
            await p.StandardInput.WriteLineAsync(JsonSerializer.Serialize(request, Wire.Json));
            await p.StandardInput.FlushAsync(cancel);

            var compiled = await ReadAsync(p, CompileLimit, cancel);
            if (compiled is null) return Lost("The runner stopped while compiling.");
            if (compiled == TimedOut) { Stop(); return RunResult.Failed(Outcome.TimedOut, "Compiling took too long and was stopped."); }

            var result = await ReadAsync(p, TimeSpan.FromMilliseconds(request.TimeoutMs), cancel);
            if (result is null) return Lost("Your code crashed the runner.");
            if (result == TimedOut)
            {
                Stop();
                return RunResult.Failed(Outcome.TimedOut,
                    $"Your code was still running after {request.TimeoutMs / 1000.0:0.#} seconds, so it was stopped. Look for a loop that never ends, or code waiting for input.");
            }
            return result.Result!;
        }
        finally
        {
            gate.Release();
        }
    }

    static readonly RunnerMessage TimedOut = new("timeout");

    static async Task<RunnerMessage?> ReadAsync(Process p, TimeSpan limit, CancellationToken cancel)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(limit);
        try
        {
            var line = await p.StandardOutput.ReadLineAsync(timeout.Token);
            return line is null ? null : JsonSerializer.Deserialize<RunnerMessage>(line, Wire.Json);
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            return TimedOut;
        }
    }

    RunResult Lost(string what)
    {
        Thread.Sleep(100); // let the last of stderr arrive
        string detail;
        lock (stderr) detail = stderr.ToString();
        Stop();
        var hint = detail.Contains("Stack overflow", StringComparison.OrdinalIgnoreCase)
            ? " It ran out of stack: recursion that never stops."
            : "";
        return RunResult.Failed(Outcome.Crashed, what + hint);
    }

    async Task<Process> EnsureStartedAsync()
    {
        if (process is { HasExited: false }) return process;
        Stop();
        var info = startInfo();
        info.RedirectStandardInput = info.RedirectStandardOutput = info.RedirectStandardError = true;
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.StandardOutputEncoding = info.StandardErrorEncoding = info.StandardInputEncoding = new UTF8Encoding(false);
        lock (stderr) stderr.Clear();
        var p = Process.Start(info) ?? throw new InvalidOperationException("The runner could not be started.");
        p.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (stderr) if (stderr.Length < 8000) stderr.AppendLine(e.Data); };
        p.BeginErrorReadLine();
        var ready = await ReadAsync(p, CompileLimit, CancellationToken.None);
        if (ready?.Type != "ready")
        {
            string detail;
            lock (stderr) detail = stderr.ToString();
            try { p.Kill(true); } catch (InvalidOperationException) { }
            throw new InvalidOperationException($"The runner did not start. {detail}".Trim());
        }
        process = p;
        return p;
    }

    void Stop()
    {
        if (process is null) return;
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) { }
        process.Dispose();
        process = null;
    }

    public void Dispose()
    {
        Stop();
        gate.Dispose();
    }
}
