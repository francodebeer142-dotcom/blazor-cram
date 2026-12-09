var ada = new Person("Ada", 36);
var older = ada with { Age = ada.Age };
Console.WriteLine(ada);
Console.WriteLine(older);

record Person(string Name, int Age);
