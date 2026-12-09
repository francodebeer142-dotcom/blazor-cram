var n = 15;
var text = n switch
{
    var x when x > 5 => "medium",
    var x when x > 10 => "big",
    15 => "fifteen",
    _ => "small",
};
Console.WriteLine(text);
