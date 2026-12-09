public class Clock
{
    public event Action? Tick;
    public void Raise() => Tick?.Invoke();
    public int Listeners => Tick?.GetInvocationList().Length ?? 0;
}
