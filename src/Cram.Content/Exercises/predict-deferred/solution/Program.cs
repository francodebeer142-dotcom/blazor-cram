var numbers = new List<int> { 1, 2, 3 };
var big = numbers.Where(n => n > 1);
numbers.Add(10);
Console.WriteLine(big.Count());
