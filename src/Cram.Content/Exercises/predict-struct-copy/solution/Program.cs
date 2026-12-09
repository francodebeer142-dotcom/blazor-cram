var p = new Point { X = 1 };
var q = p;
q.X = 5;
Console.WriteLine($"{p.X} {q.X}");

struct Point { public int X; }
