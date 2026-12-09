var actions = new List<Action>();
foreach (var i in new[] { 0, 1, 2 })
    actions.Add(() => Console.Write(i));

foreach (var a in actions) a();
