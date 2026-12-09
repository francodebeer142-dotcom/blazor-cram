using System.Text;

var protocol = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
Cram.Runner.RunnerLoop.Run(input, protocol);
