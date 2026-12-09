Shape[] shapes = [new Circle(1), new Rect(2, 3)];

foreach (var s in shapes)
    Console.WriteLine(s);

abstract record Shape;
record Circle(double R) : Shape;
record Rect(double W, double H) : Shape;
