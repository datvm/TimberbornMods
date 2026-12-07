namespace ConveyorBelt.Components.Connections;

sealed class InventoryConnection(
    BlockObject block,
    BlockableObject? blockable,
    Inventories inventories,
    BeltGoodService goods,
    ConveyorBeltExtractFilter? filter) : ISimLink, ISimSource, ISimTarget
{
    bool Filling => blockable is not { IsUnblocked: false };

    public bool CanTarget(string goodId) => Filling;

    public bool TryGetTarget(string goodId, out ISimTarget found)
    {
        found = this;
        return Filling;
    }

    public bool CanAccept(string goodId) => Filling;

    public bool TryAccept(string goodId, float leftoverHours, float spentHours)
        => Filling && goods.TryGive(block, inventories, goodId);

    public void Commit()
    {
    }

    public void CollectDownstream(List<SimBelt> into)
    {
    }

    public bool TryTake(out string goodId) => goods.TryTake(block, inventories, out goodId, filter);
}
