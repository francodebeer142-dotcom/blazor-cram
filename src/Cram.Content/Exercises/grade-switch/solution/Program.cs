foreach (var score in new[] { 95, 85, 72, 40 })
{
    var grade = score switch
    {
        ⟦>= 90⟧ => "A",
        ⟦>= 80⟧ => "B",
        >= 70 => "C",
        ⟦_⟧ => "F",
    };
    Console.WriteLine($"{score}: {grade}");
}
