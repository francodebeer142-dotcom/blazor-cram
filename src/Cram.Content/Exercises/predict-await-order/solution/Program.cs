async Task Work()
{
    Console.Write("a ");
    await Task.Delay(50);
    Console.Write("c ");
}

var task = Work();
Console.Write("b ");
await task;
