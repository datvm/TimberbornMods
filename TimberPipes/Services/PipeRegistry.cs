namespace TimberPipes.Services;

[BindSingleton]
public class PipeRegistry(EventBus eventBus) : ILoadableSingleton
{
    readonly Dictionary<Vector3Int, BuildingPipe> pipes = [];
    readonly Dictionary<PipePortDefinition, BuildingPipe> portOwners = [];
    readonly HashSet<PipeGraph> graphs = [];
    readonly List<ValvePipe> valves = [];
    readonly List<ExtractionPipe> extractions = [];
    readonly List<DischargePipe> discharges = [];
    readonly List<PipeTank> tanks = [];
    readonly List<HeadliftPipe> headlifts = [];

    public IReadOnlyCollection<PipeGraph> Graphs => graphs;
    public IReadOnlyList<ValvePipe> Valves => valves;
    public IReadOnlyList<ExtractionPipe> Extractions => extractions;
    public IReadOnlyList<DischargePipe> Discharges => discharges;
    public IReadOnlyList<PipeTank> Tanks => tanks;
    public IReadOnlyList<HeadliftPipe> Headlifts => headlifts;
    public IEnumerable<BuildingPipe> All => pipes.Values;

    public void Load() => eventBus.Register(this);

    public bool TryGetGraph(Vector3Int coordinates, [NotNullWhen(true)] out PipeGraph? graph)
    {
        if (TryGetPipe(coordinates, out var pipe))
        {
            graph = pipe.Graph;
            return graph is not null;
        }
        graph = null;
        return false;
    }

    public bool TryGetPipe(Vector3Int coordinates, [NotNullWhen(true)] out BuildingPipe? pipe)
        => pipes.TryGetValue(coordinates, out pipe);

    public bool TryGetConnectedBuilding(PipePort port, [NotNullWhen(true)] out BuildingPipe? other)
    {
        other = null;
        if (port.ConnectedPort is not { } otherPort)
        {
            return false;
        }

        return portOwners.TryGetValue(otherPort.Definition, out other);
    }

    internal void Register(BuildingPipe buildingPipe)
    {
        if (pipes.ContainsKey(buildingPipe.Coordinates))
        {
            throw new InvalidOperationException($"Another pipe already registered at {buildingPipe.Coordinates}");
        }

        if (buildingPipe.Ports is null)
        {
            throw new InvalidOperationException($"Cannot register pipe at {buildingPipe.Coordinates} before ports are initialized");
        }

        pipes[buildingPipe.Coordinates] = buildingPipe;
        buildingPipe.CacheModules();
        AddToBuckets(buildingPipe);
        IndexPorts(buildingPipe);
        RebuildGraph(buildingPipe, adding: true);
        DirtyConnectedGraphs(buildingPipe);
    }

    internal void Unregister(BuildingPipe buildingPipe)
    {
        if (!pipes.ContainsKey(buildingPipe.Coordinates))
        {
            throw new InvalidOperationException($"No pipe registered at {buildingPipe.Coordinates}");
        }

        DirtyConnectedGraphs(buildingPipe);
        RemoveFromBuckets(buildingPipe);
        pipes.Remove(buildingPipe.Coordinates);
        RebuildGraph(buildingPipe, adding: false);
        UnindexPorts(buildingPipe);
    }

    void AddToBuckets(BuildingPipe buildingPipe)
    {
        if (buildingPipe.Valve is { } valve)
        {
            valves.Add(valve);
        }

        if (buildingPipe.Extraction is { } extraction)
        {
            extractions.Add(extraction);
        }

        if (buildingPipe.Discharge is { } discharge)
        {
            discharges.Add(discharge);
        }

        if (buildingPipe.Tank is { } tank)
        {
            tanks.Add(tank);
        }

        if (buildingPipe.Headlift is { } headlift)
        {
            headlifts.Add(headlift);
        }
    }

    void RemoveFromBuckets(BuildingPipe buildingPipe)
    {
        if (buildingPipe.Valve is { } valve)
        {
            valves.Remove(valve);
        }

        if (buildingPipe.Extraction is { } extraction)
        {
            extractions.Remove(extraction);
        }

        if (buildingPipe.Discharge is { } discharge)
        {
            discharges.Remove(discharge);
        }

        if (buildingPipe.Tank is { } tank)
        {
            tanks.Remove(tank);
        }

        if (buildingPipe.Headlift is { } headlift)
        {
            headlifts.Remove(headlift);
        }
    }

    void DirtyConnectedGraphs(BuildingPipe pipe)
    {
        if (pipe.Graph is { } graph)
        {
            graph.Flow.Dirty = true;
        }

        if (pipe.Ports is not { } ports)
        {
            return;
        }

        foreach (var port in ports.Values)
        {
            if (!TryGetConnectedBuilding(port, out var other) || other.Graph is not { } otherGraph)
            {
                continue;
            }

            otherGraph.Flow.Dirty = true;
        }
    }

    void RebuildGraph(BuildingPipe pipe, bool adding)
    {
        if (adding)
        {
            ConnectPorts(pipe);
            if (pipe.IsTransportPipe)
            {
                AssignMergedGraph(pipe);
            }
            return;
        }

        var oldGraph = pipe.Graph;
        DisconnectPorts(pipe);
        pipe.Graph = null;
        pipe.RefreshContaminationStatus();

        if (!pipe.IsTransportPipe || oldGraph is null)
        {
            return;
        }

        graphs.Remove(oldGraph);
        List<BuildingPipe> remaining = [];
        foreach (var other in oldGraph.Pipes.Values)
        {
            if (other == pipe)
            {
                continue;
            }

            other.Graph = null;
            remaining.Add(other);
        }

        AssignComponents(remaining, oldGraph.Contaminated ? oldGraph.Cause : null);
    }

    void ConnectPorts(BuildingPipe pipe)
    {
        if (pipe.Ports is not { } ports)
        {
            return;
        }

        List<BuildingPipe> linked = [];
        foreach (var port in ports.Values)
        {
            if (port.IsConnected)
            {
                continue;
            }

            var opposite = port.GetOppositePortDefinition();
            if (!TryGetOwnedPort(opposite, out var neighborPipe, out var neighborPort))
            {
                continue;
            }

            if (neighborPipe == pipe)
            {
                continue;
            }

            if (neighborPort.IsConnected)
            {
                throw new InvalidOperationException(
                    $"Port {opposite} on {neighborPipe.Coordinates} is already connected while matching {port.Definition} on {pipe.Coordinates}");
            }

            var connection = new PipePortConnection(port, neighborPort);
            port.Connection = connection;
            neighborPort.Connection = connection;
            if (!linked.Contains(neighborPipe))
            {
                linked.Add(neighborPipe);
            }
        }

        RefreshCurves(pipe);
        foreach (var neighbor in linked)
        {
            RefreshCurves(neighbor);
        }
    }

    void DisconnectPorts(BuildingPipe pipe)
    {
        if (pipe.Ports is not { } ports)
        {
            return;
        }

        List<BuildingPipe> linked = [];
        foreach (var port in ports.Values)
        {
            if (port.Connection is not { } connection)
            {
                continue;
            }

            if (TryGetConnectedBuilding(port, out var neighbor) && !linked.Contains(neighbor))
            {
                linked.Add(neighbor);
            }

            var other = connection.GetOther(port);
            other.Connection = null;
            port.Connection = null;
        }

        RefreshCurves(pipe);
        foreach (var neighbor in linked)
        {
            RefreshCurves(neighbor);
        }
    }

    static void RefreshCurves(BuildingPipe pipe) => pipe.Extraction?.RefreshCurves();

    void AssignMergedGraph(BuildingPipe pipe)
    {
        var component = FloodFillTransport(pipe);

        PipeContaminationCause? inherited = null;
        HashSet<PipeGraph> oldGraphs = [];
        foreach (var member in component)
        {
            if (member.Graph is { } graph)
            {
                oldGraphs.Add(graph);
                if (graph.Contaminated)
                {
                    inherited ??= graph.Cause;
                }
            }

            if (member.ContaminationCause.HasPair)
            {
                inherited ??= member.ContaminationCause;
            }

            member.Graph = null;
        }

        foreach (var old in oldGraphs)
        {
            graphs.Remove(old);
        }

        CreateGraph(component, inherited);
    }

    void AssignComponents(List<BuildingPipe> pipesToAssign, PipeContaminationCause? inherited)
    {
        HashSet<BuildingPipe> remaining = [.. pipesToAssign];
        while (remaining.Count > 0)
        {
            BuildingPipe? start = null;
            foreach (var candidate in remaining)
            {
                start = candidate;
                break;
            }

            var component = FloodFillTransport(start!);
            foreach (var member in component)
            {
                remaining.Remove(member);
            }

            CreateGraph(component, inherited);
        }
    }

    void CreateGraph(List<BuildingPipe> component, PipeContaminationCause? inherited)
    {
        Dictionary<Vector3Int, BuildingPipe> map = [];
        foreach (var member in component)
        {
            map[member.Coordinates] = member;
        }

        var graph = new PipeGraph(map.ToFrozenDictionary());
        graphs.Add(graph);

        foreach (var member in component)
        {
            member.Graph = graph;
        }

        if (MixCause(component) is { } mix)
        {
            graph.Contaminate(mix);
            return;
        }

        if (inherited is { } cause)
        {
            graph.Contaminate(cause);
            return;
        }

        foreach (var member in component)
        {
            graph.AdoptFluid(member.FluidGoodId);
            member.SyncNetworkGood();
        }

        graph.RefreshStatusIcons();
    }

    static PipeContaminationCause? MixCause(List<BuildingPipe> component)
    {
        string? seen = null;
        PipeContaminationCause? stamped = null;
        foreach (var member in component)
        {
            if (member.IsContaminated)
            {
                if (member.ContaminationCause.HasPair)
                {
                    return member.ContaminationCause;
                }

                stamped ??= new(null, null);
                continue;
            }

            if (member.FluidGoodId is null)
            {
                continue;
            }

            if (seen is null)
            {
                seen = member.FluidGoodId;
            }
            else if (seen != member.FluidGoodId)
            {
                return new(seen, member.FluidGoodId);
            }
        }

        return stamped;
    }

    List<BuildingPipe> FloodFillTransport(BuildingPipe start)
    {
        List<BuildingPipe> result = [];
        if (!start.IsTransportPipe)
        {
            return result;
        }

        Queue<BuildingPipe> queue = [];
        HashSet<BuildingPipe> visited = [];
        queue.Enqueue(start);
        visited.Add(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            result.Add(current);

            if (current.Ports is not { } ports)
            {
                continue;
            }

            foreach (var port in ports.Values)
            {
                if (port.ConnectedPort is not { } otherPort)
                {
                    continue;
                }

                if (!portOwners.TryGetValue(otherPort.Definition, out var otherPipe))
                {
                    continue;
                }

                // Internal buildings exchange fluid via ports but do not merge pipe graphs.
                if (!otherPipe.IsTransportPipe)
                {
                    continue;
                }

                if (visited.Add(otherPipe))
                {
                    queue.Enqueue(otherPipe);
                }
            }
        }

        return result;
    }

    bool TryGetOwnedPort(
        PipePortDefinition definition,
        [NotNullWhen(true)] out BuildingPipe? owner,
        [NotNullWhen(true)] out PipePort? port)
    {
        if (portOwners.TryGetValue(definition, out owner)
            && owner.Ports is { } ports
            && ports.TryGetValue(definition, out port))
        {
            return true;
        }

        owner = null;
        port = null;
        return false;
    }

    void IndexPorts(BuildingPipe buildingPipe)
    {
        if (buildingPipe.Ports is not { } ports)
        {
            return;
        }

        foreach (var def in ports.Keys)
        {
            if (!portOwners.TryAdd(def, buildingPipe))
            {
                throw new InvalidOperationException(
                    $"Port {def} is already owned by another building while registering {buildingPipe.Coordinates}");
            }
        }
    }

    void UnindexPorts(BuildingPipe buildingPipe)
    {
        if (buildingPipe.Ports is not { } ports)
        {
            return;
        }

        foreach (var def in ports.Keys)
        {
            portOwners.Remove(def);
        }
    }
}
