string?[] names = ["Ada", null, "Grace"];

foreach (var name in names)
    Console.WriteLine($"Hello, {name ?? ""} ({name?.Length ?? 0})");
