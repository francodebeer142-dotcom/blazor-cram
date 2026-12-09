using Cram.Sandbox;

public class RecordWithChecks
{
    [Check("Prints Person { Name = Ada, Age = 36 } / Person { Name = Ada, Age = 37 }")]
    public void Lines() => Expect.Lines(["Person { Name = Ada, Age = 36 }", "Person { Name = Ada, Age = 37 }"], ProgramRun.Output);
}
