IEnumerable<int> Numbers()
{
    Console.Write("start ");
    yield return 1;
    Console.Write("middle ");
    yield return 2;
}

var numbers = Numbers();
Console.Write("before ");
foreach (var n in numbers) Console.Write($"{n} ");
