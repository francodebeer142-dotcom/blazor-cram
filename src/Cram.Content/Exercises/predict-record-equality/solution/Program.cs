var a = new PointR(1, 2);
var b = new PointR(1, 2);
var c = new PointC { X = 1, Y = 2 };
var d = new PointC { X = 1, Y = 2 };
Console.WriteLine($"{a == b} {c == d}");

record PointR(int X, int Y);
class PointC { public int X; public int Y; }
