using System.Globalization;

var price = 1234.5m;
Console.WriteLine(price.ToString(⟦"N2"⟧, CultureInfo.GetCultureInfo("en-US")));
Console.WriteLine(price.ToString("N2", ⟦CultureInfo.GetCultureInfo("de-DE")⟧));
