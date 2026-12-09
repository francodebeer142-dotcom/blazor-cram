using Cram.Sandbox;

public class FizzBuzzChecks
{
    [Check("Prints the 15 lines in order")]
    public void Lines() => Expect.Lines(
        ["1", "2", "Fizz", "4", "Buzz", "Fizz", "7", "8", "Fizz", "Buzz", "11", "Fizz", "13", "14", "FizzBuzz"],
        ProgramRun.Output);
}
