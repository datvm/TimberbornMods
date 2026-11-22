namespace TimberPipes.Components;

[AddTemplateModule2(typeof(ExtractionPipeSpec))]
public class ExtractionPipe(ValvePipeService service) : BaseComponent, IAwakableComponent, IInitializableEntity, IDeletableEntity, IPersistentEntity, IDuplicable<ExtractionPipe>
{
    static readonly ComponentKey SaveKey = new(nameof(ValvePipe));
    static readonly PropertyKey<bool> InletEnabledKey = new("InletEnabled");
    static readonly PropertyKey<bool> OutletEnabledKey = new("OutletEnabled");
    static readonly PropertyKey<string> OutletGoodIdKey = new("OutletGoodId");
    static readonly ListKey<string> PortsKey = new("Ports");
    static readonly PropertyKey<float> ExtractBufferKey = new("ExtractBuffer");
    static readonly PropertyKey<string> ExtractBufferGoodIdKey = new("ExtractBufferGoodId");

#nullable disable
    BuildingPipe pipe;
#nullable enable

    readonly Dictionary<ExtractionPortId, ExtractionPortChoice> choices = new();

    BlockableObject? blockable;
    List<PipeBuildingFace>? faceCache;
    bool legacyPending;
    bool legacyInlet;
    bool legacyOutlet;
    string? legacyGood;

    float extractBuffer;
    string? extractBufferGoodId;

    public BuildingPipe Pipe => pipe;

    public void Awake()
    {
        pipe = GetComponent<BuildingPipe>();
        blockable = this.GetComponentOrNull<BlockableObject>();
    }

    public void InitializeEntity() => service.Track(this);

    public void DeleteEntity() => service.Untrack(this);

    public ExtractionPortJob Job(ExtractionPortId id)
    {
        EnsureMigrated();
        return choices.TryGetValue(id, out var choice) ? choice.Job : ExtractionPortJob.None;
    }

    public string? GoodId(ExtractionPortId id)
    {
        EnsureMigrated();
        return choices.TryGetValue(id, out var choice) ? choice.GoodId : null;
    }

    public void SetChoice(ExtractionPortId id, ExtractionPortJob job, string? goodId)
    {
        EnsureMigrated();
        if (!choices.TryGetValue(id, out var current))
        {
            current = new(id, ExtractionPortJob.None, null);
        }

        var next = ExtractionPortIo.Choose(current, job, goodId);
        if (next.Job == ExtractionPortJob.None && next.GoodId is null)
        {
            choices.Remove(id);
        }
        else
        {
            choices[id] = next;
        }

        if (current.GoodId != next.GoodId)
        {
            extractBuffer = 0f;
            extractBufferGoodId = null;
        }

        this.GetComponentOrNull<ValvePipeModel>()?.Refresh();
    }

    public IReadOnlyList<PipeBuildingFace> BuildingFaces()
    {
        EnsureMigrated();
        faceCache ??= service.CollectFaces(pipe);
        return faceCache;
    }

    public List<ExtractionPortFace> LocalFaces()
    {
        List<ExtractionPortFace> faces = [];
        if (pipe.Ports is not { } ports)
        {
            return faces;
        }

        var block = GetComponent<BlockObject>();
        foreach (var port in ports.Values)
        {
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

            faces.Add(new(id, port.PortSpec.State));
        }

        return faces;
    }

    public ExtractionPortChoice[] CopyOfChoices()
    {
        EnsureMigrated();
        return [.. choices.Values];
    }

    public void InvalidateIoTargets()
    {
        faceCache = null;
        this.GetComponentOrNull<ValvePipeModel>()?.Refresh();
    }

    public void TryTransfer(int maxPackets)
    {
        if (maxPackets < 1 || blockable is { IsUnblocked: false })
        {
            return;
        }

        var faces = BuildingFaces();
        for (var i = 0; i < faces.Count; i++)
        {
            var face = faces[i];
            if (face.Fill is null || Job(face.Id) != ExtractionPortJob.Fill)
            {
                continue;
            }

            TryFill(face.Fill, maxPackets);
        }

        PourExtractBuffer();
        for (var i = 0; i < faces.Count; i++)
        {
            var face = faces[i];
            if (face.Extract is null || Job(face.Id) != ExtractionPortJob.Extract)
            {
                continue;
            }

            TryExtract(face, maxPackets);
        }
    }

    public List<string> GoodIds(ExtractionPortId id)
    {
        IBuildingPipeConnection? connection = null;
        var faces = BuildingFaces();
        for (var i = 0; i < faces.Count; i++)
        {
            if (faces[i].Id == id)
            {
                connection = faces[i].Extract;
                break;
            }
        }

        return service.ExtractDropdownGoods(connection, GoodId(id));
    }

    public void Save(IEntitySaver entitySaver)
    {
        var s = entitySaver.GetComponent(SaveKey);
        if (legacyPending && pipe.Ports is null)
        {
            s.Set(InletEnabledKey, legacyInlet);
            s.Set(OutletEnabledKey, legacyOutlet);
            s.Set(OutletGoodIdKey, legacyGood ?? "");
            s.Set(ExtractBufferKey, extractBuffer);
            s.Set(ExtractBufferGoodIdKey, extractBufferGoodId ?? "");
            return;
        }

        EnsureMigrated();
        List<string> rows = [];
        foreach (var choice in choices.Values)
        {
            if (choice.Job == ExtractionPortJob.None && choice.GoodId is null)
            {
                continue;
            }

            rows.Add(ExtractionPortIo.Encode(choice));
        }

        s.Set(PortsKey, rows);
        s.Set(ExtractBufferKey, extractBuffer);
        s.Set(ExtractBufferGoodIdKey, extractBufferGoodId ?? "");
    }

    public void Load(IEntityLoader entityLoader)
    {
        if (!entityLoader.TryGetComponent(SaveKey, out var s))
        {
            return;
        }

        if (s.Has(PortsKey))
        {
            choices.Clear();
            foreach (var row in s.Get(PortsKey))
            {
                if (!ExtractionPortIo.TryDecode(row, out var choice))
                {
                    continue;
                }

                if (choice.Job == ExtractionPortJob.None && choice.GoodId is null)
                {
                    continue;
                }

                choices[choice.Id] = choice;
            }

            legacyPending = false;
        }
        else
        {
            legacyPending = s.Has(InletEnabledKey) || s.Has(OutletEnabledKey);
            if (s.Has(InletEnabledKey))
            {
                legacyInlet = s.Get(InletEnabledKey);
            }

            if (s.Has(OutletEnabledKey))
            {
                legacyOutlet = s.Get(OutletEnabledKey);
            }

            if (s.Has(OutletGoodIdKey))
            {
                var id = s.Get(OutletGoodIdKey);
                legacyGood = id is { Length: > 0 } ? id : null;
            }
        }

        if (s.Has(ExtractBufferKey))
        {
            extractBuffer = s.Get(ExtractBufferKey);
        }

        if (s.Has(ExtractBufferGoodIdKey))
        {
            var id = s.Get(ExtractBufferGoodIdKey);
            extractBufferGoodId = id is { Length: > 0 } ? id : null;
        }
    }

    void TryFill(IBuildingPipeConnection target, int maxPackets)
    {
        var remaining = maxPackets;
        while (remaining > 0
            && ValvePipeIo.CanInlet(true, false, PipeContaminated, pipe.FluidHeight, pipe.NetworkGoodId)
            && pipe.NetworkGoodId is { } goodId
            && target.TryTransfer(goodId, 1))
        {
            pipe.RemoveFluid(PipeFluids.PacketVolume);
            remaining--;
        }
    }

    void TryExtract(PipeBuildingFace face, int maxPackets)
    {
        var goodId = GoodId(face.Id);
        var remaining = maxPackets;
        while (remaining > 0
            && ValvePipeIo.CanOutlet(true, false, PipeContaminated, pipe.FreeSpace, goodId)
            && extractBuffer <= PipeFluids.MoveEpsilon
            && face.Extract is { } target
            && goodId is not null
            && target.TryTransfer(goodId, 1))
        {
            extractBuffer += PipeFluids.PacketVolume;
            extractBufferGoodId = goodId;
            PourExtractBuffer();
            remaining--;
        }
    }

    void PourExtractBuffer()
    {
        if (!ValvePipeIo.CanPourExtractBuffer(false, extractBuffer, pipe.FreeSpace))
        {
            return;
        }

        var goodId = extractBufferGoodId ?? FirstExtractGood();
        if (goodId is null || goodId.Length == 0)
        {
            return;
        }

        var amount = ValvePipeIo.ExtractPourAmount(extractBuffer, pipe.FreeSpace);
        if (amount <= 0f)
        {
            return;
        }

        pipe.AddFluid(goodId, amount);
        extractBuffer -= amount;
        if (extractBuffer <= PipeFluids.MoveEpsilon)
        {
            extractBuffer = 0f;
            extractBufferGoodId = null;
        }
    }

    string? FirstExtractGood()
    {
        foreach (var choice in choices.Values)
        {
            if (choice.Job == ExtractionPortJob.Extract && choice.GoodId is { Length: > 0 } id)
            {
                return id;
            }
        }

        return null;
    }

    void EnsureMigrated()
    {
        if (!legacyPending || pipe.Ports is null)
        {
            return;
        }

        var migrated = ExtractionPortIo.Migrate(LocalFaces(), legacyInlet, legacyOutlet, legacyGood);
        choices.Clear();
        foreach (var choice in migrated)
        {
            choices[choice.Id] = choice;
        }

        legacyPending = false;
    }

    public void DuplicateFrom(ExtractionPipe source)
    {
        CopySettings(source.CopyOfChoices());
    }

    public void CopySettings(IReadOnlyList<ExtractionPortChoice> source)
    {
        choices.Clear();
        legacyPending = false;
        foreach (var choice in source)
        {
            if (choice.Job == ExtractionPortJob.None && choice.GoodId is null)
            {
                continue;
            }

            choices[choice.Id] = choice;
        }

        extractBuffer = 0f;
        extractBufferGoodId = null;
        faceCache = null;
        this.GetComponentOrNull<ValvePipeModel>()?.Refresh();
    }

    bool PipeContaminated => pipe.IsContaminated || pipe.Graph is { Contaminated: true };
}
