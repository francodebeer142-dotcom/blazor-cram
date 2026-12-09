var text = "The cat and the hat and THE bat";
var counts = text.Split(' ')
    .GroupBy(w => w.⟦ToLowerInvariant()⟧)
    .Select(g => $"{g.Key}: {⟦g.Count()⟧}");
foreach (var line in counts)
    Console.WriteLine(line);
