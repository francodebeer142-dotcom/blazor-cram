for (var i = 1; i <= 15; i++)
{
    var line = ⟦(i % 3, i % 5)⟧ switch
    {
        ⟦(0, 0)⟧ => "FizzBuzz",
        ⟦(0, _)⟧ => "Fizz",
        ⟦(_, 0)⟧ => "Buzz",
        _ => i.ToString(),
    };
    Console.WriteLine(line);
}
