using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddSingleton<Hits>();
services.AddTransient<Other>();
var provider = services.BuildServiceProvider();

provider.GetRequiredService<Hits>().Count++;
provider.GetRequiredService<Hits>().Count++;
provider.GetRequiredService<Other>().Count++;
provider.GetRequiredService<Other>().Count++;

Console.WriteLine($"{provider.GetRequiredService<Hits>().Count} {provider.GetRequiredService<Other>().Count}");

class Hits { public int Count; }
class Other { public int Count; }
