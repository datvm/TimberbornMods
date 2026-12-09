namespace TimberPipes.Components;

[AddTemplateModule2(typeof(ExtractionPipeSpec))]
public class ExtractionPipe(ValvePipeService service, PipeRegistry pipes) : BaseComponent, IAwakableComponent, IInitializableEntity, IDeletableEntity, IPersistentEntity, IDuplicable<ExtractionPipe>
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
    BlockObject? blockObject;
    BuildingPipeSpec? pipeSpec;
    GameObject? curveTemplate;
    readonly List<GameObject> curveCopies = [];
    List<PipeBuildingFace>? faceCache;
    bool legacyPending;
    bool legacyInlet;
    bool legacyOutlet;
    string? legacyGood;
    List<ExtractionPortChoice>? pendingExclusive;

    float extractBuffer;
    string? extractBufferGoodId;

    public BuildingPipe Pipe => pipe;

    public void Awake()
    {
        pipe = GetComponent<BuildingPipe>();
        blockable = this.GetComponentOrNull<BlockableObject>();
        blockObject = GetComponent<BlockObject>();
        pipeSpec = GetComponent<BuildingPipeSpec>();
        var finished = Transform.Find("#Finished");
        if (!finished)
        {
            return;
        }

        List<GameObject> extras = [];
        for (var i = 0; i < finished.childCount; i++)
        {
            var child = finished.GetChild(i);
            if (!child.name.StartsWith("#BuildingCurve"))
            {
                continue;
            }

            child.gameObject.SetActive(false);
            if (curveTemplate is null)
            {
                curveTemplate = child.gameObject;
                continue;
            }

            extras.Add(child.gameObject);
        }

        foreach (var extra in extras)
        {
            UnityEngine.Object.Destroy(extra);
        }
    }

    public void InitializeEntity()
    {
        service.Track(this);
        RefreshCurves();
    }

    public void DeleteEntity() => service.Untrack(this);

    public ExtractionPortJob Job(ExtractionPortId id)
    {
        EnsureMigrated();
        if (!choices.TryGetValue(id, out var choice))
        {
            return ExtractionPortJob.None;
        }

        if (ExtractionPortIo.HasFill(choice.Job) && ExtractionPortIo.HasExtract(choice.Job))
        {
            return ExtractionPortJob.None;
        }

        return choice.Job;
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

        if (ExtractionPortIo.HasFill(job))
        {
            ClearJob(id, ExtractionPortJob.Fill);
        }

        if (ExtractionPortIo.HasExtract(job))
        {
            ClearJob(id, ExtractionPortJob.Extract);
        }

        Store(id, ExtractionPortIo.Choose(current, job, goodId));
    }

    public void SetFill(ExtractionPortId id, bool on)
    {
        EnsureMigrated();
        if (on)
        {
            ClearJob(id, ExtractionPortJob.Fill);
        }

        if (!choices.TryGetValue(id, out var current))
        {
            current = new(id, ExtractionPortJob.None, null);
        }

        Store(id, ExtractionPortIo.WithFill(current, on));
    }

    public void SetExtract(ExtractionPortId id, bool on, string? goodId)
    {
        EnsureMigrated();
        if (on)
        {
            ClearJob(id, ExtractionPortJob.Extract);
        }

        if (!choices.TryGetValue(id, out var current))
        {
            current = new(id, ExtractionPortJob.None, null);
        }

        Store(id, ExtractionPortIo.WithExtract(current, on, goodId));
    }

    public void SetGood(ExtractionPortId id, string goodId)
    {
        EnsureMigrated();
        if (!choices.TryGetValue(id, out var current) || !ExtractionPortIo.HasExtract(current.Job))
        {
            return;
        }

        Store(id, current with { GoodId = goodId });
    }

    public void NormalizeStored(ExtractionPortId id, bool canFill, bool canExtract)
    {
        EnsureMigrated();
        if (!choices.TryGetValue(id, out var current))
        {
            return;
        }

        if (!ExtractionPortIo.HasFill(current.Job) || !ExtractionPortIo.HasExtract(current.Job))
        {
            return;
        }

        var legal = ExtractionPortIo.LegalJob(current.Job, canFill, canExtract);
        if (legal == current.Job)
        {
            return;
        }

        if (ExtractionPortIo.HasFill(legal))
        {
            SetFill(id, true);
            return;
        }

        if (ExtractionPortIo.HasExtract(legal))
        {
            SetExtract(id, true, current.GoodId);
            return;
        }

        SetFill(id, false);
        if (choices.TryGetValue(id, out var left) && ExtractionPortIo.HasExtract(left.Job))
        {
            SetExtract(id, false, left.GoodId);
        }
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
            NormalizeStored(faces[i].Id, faces[i].CanFill, faces[i].CanExtract);
        }

        for (var i = 0; i < faces.Count; i++)
        {
            var face = faces[i];
            if (face.Fill is null || !ExtractionPortIo.HasFill(Job(face.Id)))
            {
                continue;
            }

            TryFill(face.Fill, maxPackets);
        }

        PourExtractBuffer();
        for (var i = 0; i < faces.Count; i++)
        {
            var face = faces[i];
            if (face.Extract is null || !ExtractionPortIo.HasExtract(Job(face.Id)))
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
            List<ExtractionPortChoice> decoded = [];
            foreach (var row in s.Get(PortsKey))
            {
                if (!ExtractionPortIo.TryDecode(row, out var choice))
                {
                    continue;
                }

                decoded.Add(choice);
            }

            var offers = CurrentOffers();
            pendingExclusive = offers is null && HasBothJobs(decoded) ? decoded : null;
            choices.Clear();
            foreach (var choice in ExtractionPortIo.Collapse(decoded, offers))
            {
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
            if (ExtractionPortIo.HasExtract(choice.Job) && choice.GoodId is { Length: > 0 } id)
            {
                return id;
            }
        }

        return null;
    }

    void EnsureMigrated()
    {
        if (legacyPending && pipe is not null && pipe.Ports is not null)
        {
            ApplyLegacy();
        }

        ReplayExclusive();
    }

    void ApplyLegacy()
    {
        if (!legacyPending || pipe is null || pipe.Ports is null)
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
        pendingExclusive = null;
    }

    void ReplayExclusive()
    {
        if (pendingExclusive is not { } source || CurrentOffers() is not { } offers)
        {
            return;
        }

        pendingExclusive = null;
        choices.Clear();
        foreach (var choice in ExtractionPortIo.Collapse(source, offers))
        {
            choices[choice.Id] = choice;
        }
    }

    List<FaceJobOffer>? CurrentOffers()
    {
        if (pipe is not { } ready || ready.Ports is null)
        {
            return null;
        }

        var faces = LocalFaces();
        List<FaceJobOffer> offers = [];
        foreach (var face in faces)
        {
            offers.Add(new(
                face.Id,
                (face.State & PipePortState.OpenOut) != 0,
                (face.State & PipePortState.OpenIn) != 0));
        }

        return offers;
    }

    static bool HasBothJobs(IReadOnlyList<ExtractionPortChoice> decoded)
    {
        foreach (var choice in decoded)
        {
            if (ExtractionPortIo.HasFill(choice.Job) && ExtractionPortIo.HasExtract(choice.Job))
            {
                return true;
            }
        }

        return false;
    }

    public void DuplicateFrom(ExtractionPipe source)
    {
        CopySettings(source.CopyOfChoices());
    }

    public void CopySettings(IReadOnlyList<ExtractionPortChoice> source)
    {
        choices.Clear();
        legacyPending = false;
        pendingExclusive = null;
        foreach (var choice in ExtractionPortIo.Collapse(source, CurrentOffers()))
        {
            choices[choice.Id] = choice;
        }

        extractBuffer = 0f;
        extractBufferGoodId = null;
        faceCache = null;
        RefreshCurves();
    }

    void ClearJob(ExtractionPortId keep, ExtractionPortJob job)
    {
        List<ExtractionPortId> ids = [.. choices.Keys];
        foreach (var id in ids)
        {
            if (id == keep || (choices[id].Job & job) == 0)
            {
                continue;
            }

            var cleared = job == ExtractionPortJob.Fill
                ? ExtractionPortIo.WithFill(choices[id], false)
                : ExtractionPortIo.WithExtract(choices[id], false, null);
            if (cleared.Job == ExtractionPortJob.None && cleared.GoodId is null)
            {
                choices.Remove(id);
            }
            else
            {
                choices[id] = cleared;
            }
        }
    }

    void Store(ExtractionPortId id, ExtractionPortChoice next)
    {
        choices.TryGetValue(id, out var current);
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

        RefreshCurves();
    }

    bool FacesTank(Vector3Int coordinates, Direction3D direction)
    {
        if (blockObject is null || pipe.Ports is not { } ports)
        {
            return false;
        }

        var definition = new PipePortDefinition(
            blockObject.TransformCoordinates(coordinates),
            blockObject.TransformDirection(direction));
        if (!ports.TryGetValue(definition, out var port))
        {
            return false;
        }

        return pipes.TryGetConnectedBuilding(port, out var other) && other.Tank is not null;
    }

    internal void RefreshCurves()
    {
        if (!curveTemplate || pipeSpec is null)
        {
            return;
        }

        var faces = BuildingFaces();
        List<Direction3D> ends = [];
        foreach (var port in pipeSpec.Ports)
        {
            foreach (var direction in port.Directions)
            {
                if (!direction.IsHorizontal() || ends.Contains(direction))
                {
                    continue;
                }

                var id = new ExtractionPortId(port.Coordinates, direction);
                var canFill = false;
                var canExtract = false;
                for (var i = 0; i < faces.Count; i++)
                {
                    if (faces[i].Id != id)
                    {
                        continue;
                    }

                    canFill = faces[i].CanFill;
                    canExtract = faces[i].CanExtract;
                    break;
                }

                if (!PipeBuildingCurve.ShowDrop(
                    Job(id),
                    canFill,
                    canExtract,
                    FacesTank(port.Coordinates, direction)))
                {
                    continue;
                }

                ends.Add(direction);
            }
        }

        while (curveCopies.Count < ends.Count)
        {
            var copy = UnityEngine.Object.Instantiate(curveTemplate, curveTemplate.transform.parent);
            copy.name = "#BuildingCurve";
            curveCopies.Add(copy);
        }

        for (var i = 0; i < curveCopies.Count; i++)
        {
            if (i >= ends.Count)
            {
                curveCopies[i].SetActive(false);
                continue;
            }

            var pose = PipeBuildingCurve.Pose(ends[i]);
            curveCopies[i].transform.SetLocalPositionAndRotation(pose.Position, pose.Rotation);
            curveCopies[i].SetActive(true);
        }
    }

    bool PipeContaminated => pipe.IsContaminated || pipe.Graph is { Contaminated: true };
}
