Shape[] shapes = [new Circle(1), new Rect(2, 3)];

foreach (var s in shapes)
{
    var area = s switch
    {
        ⟦Circle c⟧ => Math.PI * c.R * c.R,
        Rect r => ⟦r.W * r.H⟧,
        _ => 0,
    };
    Console.WriteLine(area.ToString("F1"));
}

abstract record Shape;
record Circle(double R) : Shape;
record Rect(double W, double H) : Shape;
