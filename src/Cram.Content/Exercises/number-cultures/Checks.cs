using Cram.Sandbox;

public class CultureChecks
{
    [Check("Prints 1,234.50 then 1.234,50")]
    public void Lines() => Expect.Lines(["1,234.50", "1.234,50"], ProgramRun.Output);
}
