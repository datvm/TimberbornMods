namespace AutonomousFactories.Components;

// One building has several ports. Illuminator stores a single color for the
// whole entity, and these factories have no workplace for it to read.
// Each hole keeps WindowsAtlas glass and gets the workplace-door colors:
// Default (beaver) yellow on inputs, Bot blue on outputs.
[AddTemplateModule2(typeof(AutonomousFactorySpec))]
public class AutonomousFactoryPortGlass(MaterialLightingEnabler lighting)
    : BaseComponent, IAwakableComponent, IInitializableEntity, IInitializablePreview,
        IDeletableEntity, IFinishedStateListener
{
    static readonly int LightingColorId = Shader.PropertyToID("_LightingColor");

    // IlluminationColor.Default — beaver workplace door
    static readonly Color PortInput = new(0.8509804f, 0.490196079f, 0.1254902f, 1f);
    // IlluminationColor.Bot — bot workplace door
    static readonly Color PortOutput = new(0.160784319f, 0.5882353f, 0.8f, 1f);

    BuildingModel? buildingModel;
    AutonomousFactoryMarkerPortsSpec? ports;
    readonly List<Material> createdMaterials = [];
    readonly List<UnityEngine.Mesh> createdMeshes = [];
    bool tinted;

    public void Awake()
    {
        if (TryGetComponent<BuildingModel>(out var model))
        {
            buildingModel = model;
        }

        if (TryGetComponent<AutonomousFactoryMarkerPortsSpec>(out var markers))
        {
            ports = markers;
        }
    }

    public void InitializePreview() => Tint();

    public void InitializeEntity() => Tint();

    public void OnEnterFinishedState()
    {
        tinted = false;
        Tint();
    }

    public void OnExitFinishedState() => Release();

    public void DeleteEntity() => Release();

    void Tint()
    {
        if (tinted || ports is null || buildingModel is null || !buildingModel.FinishedModel)
        {
            return;
        }

        var faces = Faces();
        if (faces.Count == 0)
        {
            return;
        }

        var renderers = buildingModel.FinishedModel.GetComponentsInChildren<MeshRenderer>(true);
        foreach (var renderer in renderers)
        {
            TintRenderer(renderer, faces);
        }

        tinted = true;
    }

    void TintRenderer(MeshRenderer renderer, List<GlassPort> faces)
    {
        // Belt/pipe covers only. Hull or #Pane.* WindowsAtlas stays default.
        if (!renderer.gameObject.name.StartsWith("#Cover"))
        {
            return;
        }

        var filter = renderer.GetComponent<MeshFilter>();
        if (!filter || !filter.sharedMesh)
        {
            return;
        }

        var shared = renderer.sharedMaterials;
        var window = WindowSlot(shared);
        if (window < 0)
        {
            return;
        }

        var source = filter.sharedMesh;
        var mesh = UnityEngine.Object.Instantiate(source);
        var buckets = Buckets(mesh, window, faces);
        var kept = mesh.subMeshCount - 1;
        var used = 0;
        for (var i = 0; i < buckets.Length; i++)
        {
            if (buckets[i].Count > 0)
            {
                used++;
            }
        }

        var oldIndices = new int[mesh.subMeshCount][];
        for (var i = 0; i < oldIndices.Length; i++)
        {
            if (i == window)
            {
                continue;
            }

            oldIndices[i] = mesh.GetIndices(i);
        }

        var slotCount = kept + used;
        mesh.subMeshCount = slotCount;
        var materials = new Material[slotCount];
        var slot = 0;
        for (var i = 0; i < oldIndices.Length; i++)
        {
            if (i == window)
            {
                continue;
            }

            mesh.SetIndices(oldIndices[i], MeshTopology.Triangles, slot);
            materials[slot] = shared[i];
            slot++;
        }

        var glass = shared[window];
        List<Material> added = [];
        for (var i = 0; i < buckets.Length; i++)
        {
            if (buckets[i].Count == 0)
            {
                continue;
            }

            mesh.SetIndices(buckets[i].ToArray(), MeshTopology.Triangles, slot);
            var material = new Material(glass);
            material.SetColor(LightingColorId, faces[i].Color);
            createdMaterials.Add(material);
            added.Add(material);
            materials[slot] = material;
            slot++;
        }

        mesh.RecalculateBounds();
        filter.sharedMesh = mesh;
        renderer.sharedMaterials = materials;
        createdMeshes.Add(mesh);
        lighting.EnableLighting(renderer.gameObject, 1f);
        if (TryGetComponent<EntityMaterials>(out var entityMaterials))
        {
            foreach (var material in added)
            {
                entityMaterials.AddMaterial(renderer.transform, material);
            }
        }
    }

    static List<int>[] Buckets(UnityEngine.Mesh mesh, int window, List<GlassPort> faces)
    {
        var indices = mesh.GetIndices(window);
        var vertices = mesh.vertices;
        var buckets = new List<int>[faces.Count];
        for (var i = 0; i < buckets.Length; i++)
        {
            buckets[i] = [];
        }

        for (var i = 0; i < indices.Length; i += 3)
        {
            var a = indices[i];
            var b = indices[i + 1];
            var c = indices[i + 2];
            var centroid = (vertices[a] + vertices[b] + vertices[c]) / 3f;
            var port = Nearest(centroid, faces);
            buckets[port].Add(a);
            buckets[port].Add(b);
            buckets[port].Add(c);
        }

        return buckets;
    }

    static int Nearest(Vector3 centroid, List<GlassPort> faces)
    {
        var best = 0;
        var bestDistance = float.MaxValue;
        for (var i = 0; i < faces.Count; i++)
        {
            var dx = centroid.x - faces[i].X;
            var dz = centroid.z - faces[i].Z;
            var distance = (dx * dx) + (dz * dz);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }

    List<GlassPort> Faces()
    {
        List<GlassPort> faces = [];
        Collect(faces, ports!.Belts, false);
        Collect(faces, ports.Pipes, true);
        return faces;
    }

    static void Collect(List<GlassPort> faces, ImmutableArray<AutonomousFactoryMarkerPortSpec> listed, bool pipe)
    {
        if (listed.IsDefaultOrEmpty)
        {
            return;
        }

        foreach (var port in listed)
        {
            var color = ColorFor(pipe, port.Input);
            foreach (var direction in port.Directions)
            {
                var outward = CoordinateSystem.GridToWorld(direction.ToOffset());
                var x = port.Coordinates.x + 0.5f + (outward.x * 0.5f);
                var z = port.Coordinates.y + 0.5f + (outward.z * 0.5f);
                faces.Add(new GlassPort(x, z, color));
            }
        }
    }

    static Color ColorFor(bool pipe, bool input)
    {
        if (input)
        {
            return PortInput;
        }

        return PortOutput;
    }

    static int WindowSlot(Material[] materials)
    {
        for (var i = 0; i < materials.Length; i++)
        {
            if (materials[i] && materials[i].name.Contains("WindowsAtlas"))
            {
                return i;
            }
        }

        return -1;
    }

    void Release()
    {
        foreach (var material in createdMaterials)
        {
            if (material)
            {
                UnityEngine.Object.Destroy(material);
            }
        }

        foreach (var mesh in createdMeshes)
        {
            if (mesh)
            {
                UnityEngine.Object.Destroy(mesh);
            }
        }

        createdMaterials.Clear();
        createdMeshes.Clear();
        tinted = false;
    }

    readonly record struct GlassPort(float X, float Z, Color Color);
}
