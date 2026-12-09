using Cram.Sandbox;

public class TallyChecks
{
    [Check("Prints 2, then 0")]
    public void Lines() => Expect.Lines(["2", "0"], ProgramRun.Output);
}
