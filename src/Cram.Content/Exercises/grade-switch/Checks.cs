using Cram.Sandbox;

public class GradeChecks
{
    [Check("Prints 95: A, 85: B, 72: C, 40: F")]
    public void Lines() => Expect.Lines(["95: A", "85: B", "72: C", "40: F"], ProgramRun.Output);
}
