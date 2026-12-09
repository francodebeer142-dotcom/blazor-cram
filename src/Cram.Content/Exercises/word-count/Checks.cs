using Cram.Sandbox;

public class WordCountChecks
{
    [Check("Prints the: 3 / cat: 1 / and: 2 / hat: 1 / bat: 1")]
    public void Lines() => Expect.Lines(["the: 3", "cat: 1", "and: 2", "hat: 1", "bat: 1"], ProgramRun.Output);
}
