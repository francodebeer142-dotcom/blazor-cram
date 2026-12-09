var ada = new Person("Ada", 36);
var older = ada;
Console.WriteLine(ada);
Console.WriteLine(older);

record Person(string Name, int Age);
