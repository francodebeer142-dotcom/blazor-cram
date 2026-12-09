using Cram.Sandbox;

public class LinqTop3Checks
{
    [Check("Prints Di: 99 / Ada: 91 / Cy: 85")]
    public void Lines() => Expect.Lines(["Di: 99", "Ada: 91", "Cy: 85"], ProgramRun.Output);
}
