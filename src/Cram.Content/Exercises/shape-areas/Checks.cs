using Cram.Sandbox;

public class ShapeAreasChecks
{
    [Check("Prints 3.1 / 6.0")]
    public void Lines() => Expect.Lines(["3.1", "6.0"], ProgramRun.Output);
}
