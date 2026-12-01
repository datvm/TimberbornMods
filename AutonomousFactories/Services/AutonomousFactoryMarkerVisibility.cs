namespace AutonomousFactories.Services;

[BindSingleton]
public class AutonomousFactoryMarkerVisibility
{
    public bool Visible => focus > 0;

    public event Action? Changed;

    int focus;

    public void Focus(bool on)
    {
        var next = Math.Max(0, focus + (on ? 1 : -1));
        if (next == focus)
        {
            return;
        }

        focus = next;
        Changed?.Invoke();
    }
}
