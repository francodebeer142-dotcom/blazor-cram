var scores = new Dictionary<string, int> { ["Ada"] = 91, ["Bob"] = 78, ["Cy"] = 85, ["Di"] = 99, ["Ed"] = 60 };

foreach (var (name, score) in scores.⟦OrderByDescending(s => s.Value)⟧.⟦Take(3)⟧)
    Console.WriteLine($"{name}: {score}");
