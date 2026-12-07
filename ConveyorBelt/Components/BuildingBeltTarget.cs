namespace ConveyorBelt.Components;

[AddTemplateModule2(typeof(BuildingSpec))]
public class BuildingBeltTarget(BeltGoodService goods, IBlockService blocks) : BaseComponent, IBeltConnectionProvider, IAwakableComponent
{
    BlockObject block = null!;
    BlockableObject? blockable;

    public int Priority => BeltConnectionPriority.Building;

    public void Awake()
    {
        block = GetComponent<BlockObject>();
        blockable = this.GetComponentOrNull<BlockableObject>();
    }

    public bool TryProvide(BeltApproach approach, SimBelt? upstream, out ISimLink link)
    {
        link = SimLinks.None;
        if (upstream is { Plain: false })
        {
            return false;
        }

        if (BeltBlocks.HostsBelt(this))
        {
            return false;
        }

        if (this.GetComponentOrNull<Inventories>() is not { } inventories)
        {
            return false;
        }

        var extract = upstream is null;
        if (TryGetComponent<BuildingBeltTargetPortsSpec>(out var ports)
            && !BeltTargetPorts.Accepts(
                ports,
                extract,
                approach.To,
                approach.From,
                cell => block.TransformCoordinates(cell),
                direction => block.TransformDirection(direction)))
        {
            return false;
        }

        ConveyorBeltExtractFilter? filter = null;
        if (extract)
        {
            filter = FilterAt(approach.From);
        }

        link = new InventoryConnection(block, blockable, inventories, goods, filter);
        return true;
    }

    ConveyorBeltExtractFilter? FilterAt(Vector3Int cell)
    {
        foreach (var obj in blocks.GetObjectsAt(cell))
        {
            if (!obj || obj.IsPreview)
            {
                continue;
            }

            if (obj.GetComponent<ConveyorBeltExtractFilter>() is { } filter)
            {
                return filter;
            }
        }

        return null;
    }
}
