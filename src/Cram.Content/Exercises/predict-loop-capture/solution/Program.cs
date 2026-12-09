var actions = new List<Action>();
for (var i = 0; i < 3; i++)
    actions.Add(() => Console.Write(i));

foreach (var a in actions) a();
