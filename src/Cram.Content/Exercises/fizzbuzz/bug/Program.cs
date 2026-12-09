for (var i = 1; i <= 15; i++)
{
    if (i % 3 == 0) Console.WriteLine("Fizz");
    else if (i % 5 == 0) Console.WriteLine("Buzz");
    else if (i % 15 == 0) Console.WriteLine("FizzBuzz");
    else Console.WriteLine(i);
}
