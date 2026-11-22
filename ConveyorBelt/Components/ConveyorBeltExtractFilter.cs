namespace ConveyorBelt.Components;

[AddTemplateModule2(typeof(BeltCarrierSpec))]
public class ConveyorBeltExtractFilter(IGoodService goods, IBlockService blocks)
    : BaseComponent, IAwakableComponent, IInitializableEntity, IPersistentEntity, IDuplicable<ConveyorBeltExtractFilter>
{
    static readonly ComponentKey SaveKey = new(nameof(ConveyorBeltExtractFilter));
    static readonly ListKey<string> GoodsKey = new("Goods");

    readonly List<BeltPort> localPorts = [];
    readonly List<string> selected = [];

    BlockObject block = null!;
    BeltEnd input;

    public void Awake() => block = GetComponent<BlockObject>();

    public void InitializeEntity() => ReadInput();

    public IReadOnlyList<string> SelectedGoods => selected;

    public bool Allows(string goodId) => Allows(selected, goodId);

    public static bool Allows(IReadOnlyList<string> selected, string goodId)
    {
        if (selected.Count == 0)
        {
            return true;
        }

        for (var i = 0; i < selected.Count; i++)
        {
            if (selected[i] == goodId)
            {
                return true;
            }
        }

        return false;
    }

    public bool IsChecked(string goodId) => selected.Contains(goodId);

    public void SetChecked(string goodId, bool on)
    {
        var index = selected.IndexOf(goodId);
        if (on)
        {
            if (index < 0)
            {
                selected.Add(goodId);
            }

            return;
        }

        if (index >= 0)
        {
            selected.RemoveAt(index);
        }
    }

    public void Clear() => selected.Clear();

    public void DuplicateFrom(ConveyorBeltExtractFilter source) => CopySelection(source.selected);

    public void CopySelection(IReadOnlyList<string>? ids)
    {
        selected.Clear();
        if (ids is null)
        {
            return;
        }

        foreach (var id in ids)
        {
            if (!goods.HasGood(id) || selected.Contains(id))
            {
                continue;
            }

            selected.Add(id);
        }
    }

    public bool FacesExtractable()
    {
        ReadInput();
        foreach (var obj in blocks.GetObjectsAt(input.Target))
        {
            if (!obj || obj.IsPreview)
            {
                continue;
            }

            if (BeltBlocks.HostsBelt(obj))
            {
                continue;
            }

            if (obj.GetComponentOrNull<Inventories>() is null)
            {
                continue;
            }

            if (obj.TryGetComponent<BuildingBeltTargetPortsSpec>(out var ports)
                && !BeltTargetPorts.Accepts(
                    ports,
                    true,
                    input.Target,
                    input.Cell,
                    cell => obj.TransformCoordinates(cell),
                    direction => obj.TransformDirection(direction)))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    public void Save(IEntitySaver saver)
    {
        var s = saver.GetComponent(SaveKey);
        s.Set(GoodsKey, selected);
    }

    public void Load(IEntityLoader loader)
    {
        if (!loader.TryGetComponent(SaveKey, out var s) || !s.Has(GoodsKey))
        {
            selected.Clear();
            return;
        }

        CopySelection(s.Get(GoodsKey));
    }

    void ReadInput()
    {
        var spec = GetComponent<BeltCarrierSpec>();
        BeltLayout.FillCarrier((BeltForm)spec.Shape, localPorts);
        foreach (var port in localPorts)
        {
            if (!port.Incoming)
            {
                continue;
            }

            input = new(
                block.TransformCoordinates(Vector3Int.zero),
                block.TransformDirection(port.Direction.Game()));
            return;
        }
    }
}
