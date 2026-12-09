public class CartState
{
    public List<string> Items { get; } = [];
    public event Action? Changed;

    public void Add(string item)
    {
        Items.Add(item);
        ⟦Changed?.Invoke()⟧;
    }
}
