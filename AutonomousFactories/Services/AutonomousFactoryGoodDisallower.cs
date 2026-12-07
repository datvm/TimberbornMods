namespace AutonomousFactories.Services;

class AutonomousFactoryGoodDisallower : IGoodDisallower
{
    readonly Dictionary<string, int> limits = [];

    public event EventHandler<DisallowedGoodsChangedEventArgs>? DisallowedGoodsChanged;

    public int AllowedAmount(string goodId) => limits.GetValueOrDefault(goodId);

    public void SetLimits(Dictionary<string, int> next)
    {
        HashSet<string> changed = [.. limits.Keys];
        foreach (var id in next.Keys)
        {
            changed.Add(id);
        }

        limits.Clear();
        foreach (var (id, amount) in next)
        {
            if (amount > 0)
            {
                limits[id] = amount;
            }
        }

        foreach (var id in changed)
        {
            DisallowedGoodsChanged?.Invoke(this, new(id));
        }
    }
}
