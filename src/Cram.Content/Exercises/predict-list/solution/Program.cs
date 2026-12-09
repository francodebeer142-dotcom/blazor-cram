var items = new List<string> { "a", "b" };
items.Add("c");
var text = string.Join("-", items);
Console.WriteLine($"{text.Length} {text}");
for (var i = items.Count - 1; i >= 0; i -= 2)
{
    Console.WriteLine(items[i]);
}
