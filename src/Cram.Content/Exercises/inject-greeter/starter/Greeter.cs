public interface IGreeter
{
    string Greet(string name);
}

public class EnglishGreeter : IGreeter
{
    public string Greet(string name) => $"Hello, {name}";
}
