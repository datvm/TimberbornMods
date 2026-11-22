namespace TimberPipes.Services;

[BindSingleton]
public class ValvePipeService(IBlockService blockService, IGoodService goods, EventBus eventBus) : ILoadableSingleton
{
    public readonly IGoodService Goods = goods;

    readonly List<ExtractionPipe> extractions = [];
    HashSet<string>? liquidIds;

    public HashSet<string> LiquidIds => liquidIds ??= CollectLiquidIds(Goods);

    public void Load() => eventBus.Register(this);

    public void Track(ExtractionPipe extraction)
    {
        if (!extractions.Contains(extraction))
        {
            extractions.Add(extraction);
        }
    }

    public void Untrack(ExtractionPipe extraction) => extractions.Remove(extraction);

    [OnEvent]
    public void OnEnteredUnfinishedState(EnteredUnfinishedStateEvent _) => InvalidateIoTargets();

    [OnEvent]
    public void OnExitedUnfinishedState(ExitedUnfinishedStateEvent _) => InvalidateIoTargets();

    [OnEvent]
    public void OnEnteredFinishedState(EnteredFinishedStateEvent _) => InvalidateIoTargets();

    [OnEvent]
    public void OnExitedFinishedState(ExitedFinishedStateEvent _) => InvalidateIoTargets();

    [OnEvent]
    public void OnEntityDeleted(EntityDeletedEvent _) => InvalidateIoTargets();

    public void InvalidateIoTargets()
    {
        foreach (var extraction in extractions)
        {
            extraction.InvalidateIoTargets();
        }
    }

    static HashSet<string> CollectLiquidIds(IGoodService goods)
    {
        HashSet<string> ids = [];
        foreach (var id in goods.GetGoodsForType(PipeFluids.LiquidGoodType))
        {
            if (goods.HasGood(id))
            {
                ids.Add(id);
            }
        }

        return ids;
    }

    public List<PipeBuildingFace> CollectFaces(BuildingPipe pipe)
    {
        List<PipeBuildingFace> faces = [];
        if (pipe.Ports is not { } ports)
        {
            return faces;
        }

        var block = pipe.GetComponent<BlockObject>();
        foreach (var port in ports.Values)
        {
            var state = port.PortSpec.State;
            if ((state & (PipePortState.OpenIn | PipePortState.OpenOut)) == 0)
            {
                continue;
            }

            var approach = port.GetOppositePortDefinition();
            var fill = (state & PipePortState.OpenOut) != 0
                ? ConnectionAt(pipe, approach, give: true)
                : null;
            var extract = (state & PipePortState.OpenIn) != 0
                ? ConnectionAt(pipe, approach, give: false)
                : null;
            var offer = ExtractionPortIo.Offer(state, fill is not null, extract is not null);
            if (!offer.Fill && !offer.Extract)
            {
                continue;
            }

            if (!ExtractionPortIo.TryLocalId(
                port.PortSpec.Coordinates,
                port.PortSpec.Directions,
                port.Coordinates,
                port.Direction,
                block.TransformCoordinates,
                block.TransformDirection,
                out var id))
            {
                continue;
            }

            faces.Add(new(id, offer.Fill ? fill : null, offer.Extract ? extract : null));
        }

        faces.Sort(static (a, b) =>
        {
            var byDirection = a.Id.Direction.CompareTo(b.Id.Direction);
            if (byDirection != 0)
            {
                return byDirection;
            }

            var byX = a.Id.Coordinates.x.CompareTo(b.Id.Coordinates.x);
            if (byX != 0)
            {
                return byX;
            }

            var byY = a.Id.Coordinates.y.CompareTo(b.Id.Coordinates.y);
            if (byY != 0)
            {
                return byY;
            }

            return a.Id.Coordinates.z.CompareTo(b.Id.Coordinates.z);
        });
        return faces;
    }

    public bool FacesVisualBuilding(BuildingPipe pipe, Vector3Int coordinates, Direction3D outward, bool give)
    {
        var approach = new PipePortDefinition(coordinates + outward.ToOffset(), outward.Across());
        return ConnectionAt(pipe, approach, give) is not null;
    }

    IBuildingPipeConnection? ConnectionAt(BuildingPipe pipe, PipePortDefinition approach, bool give)
    {
        foreach (var obj in blockService.GetObjectsAt(approach.Coordinates))
        {
            if (obj.Overridable)
            {
                continue;
            }

            var target = obj.GetComponent<BuildingPipeTarget>();
            if (!target)
            {
                continue;
            }

            if (target.TryConnecting(pipe, approach, give) is { } connection)
            {
                return connection;
            }
        }

        return null;
    }

    public List<string> ExtractDropdownGoods(IBuildingPipeConnection? connection, string? storedGoodId)
    {
        if (connection is null)
        {
            return [];
        }

        List<string> known = [.. connection.GetLiquidIds()];
        return ValvePipeIo.ExtractDropdownGoods(known, LiquidIds, storedGoodId);
    }
}
