using Cram.Sandbox;

public class NullDefaultsChecks
{
    [Check("Prints Hello, Ada (3) / Hello, guest (0) / Hello, Grace (5)")]
    public void Lines() => Expect.Lines(["Hello, Ada (3)", "Hello, guest (0)", "Hello, Grace (5)"], ProgramRun.Output);
}
