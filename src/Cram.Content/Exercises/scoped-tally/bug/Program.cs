using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddSingleton<Tally>();
using var provider = services.BuildServiceProvider();

using (var scope = provider.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<Tally>().Add();
    scope.ServiceProvider.GetRequiredService<Tally>().Add();
    Console.WriteLine(scope.ServiceProvider.GetRequiredService<Tally>().Count);
}
using (var scope = provider.CreateScope())
{
    Console.WriteLine(scope.ServiceProvider.GetRequiredService<Tally>().Count);
}

class Tally
{
    public int Count { get; private set; }
    public void Add() => Count++;
}
