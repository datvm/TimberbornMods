namespace AutonomousFactories.Components;

[AddTemplateModule2(typeof(AutonomousFactorySpec))]
public class AutonomousFactoryPortMarkerDrawer(MarkerDrawerFactory markerDrawerFactory)
    : BaseComponent,
        IAwakableComponent,
        IInitializablePreview,
        IInitializableEntity,
        ILateUpdatableComponent,
        ISelectionListener,
        IPreviewSelectionListener,
        IPostPlacementChangeListener
{
    static readonly float MarkerYOffset = 0.2f;

    BlockObject block = null!;
    BlockObjectModelController? modelController;
    AutonomousFactoryMarkerPortsSpec? ports;
    MeshDrawer? entranceMarker;

    public void Awake()
    {
        block = GetComponent<BlockObject>();
        modelController = GetComponent<BlockObjectModelController>();
        if (TryGetComponent<AutonomousFactoryMarkerPortsSpec>(out var markers))
        {
            ports = markers;
        }

        DisableComponent();
    }

    public void InitializePreview()
    {
        entranceMarker = markerDrawerFactory.CreateEntranceMarkerDrawer();
    }

    public void InitializeEntity()
    {
        entranceMarker = markerDrawerFactory.CreateEntranceMarkerDrawer();
    }

    public void LateUpdate()
    {
        if (entranceMarker is null)
        {
            return;
        }

        if (modelController is not null && !modelController.IsAnyModelShown)
        {
            return;
        }

        DrawMarkerPorts();
    }

    public void OnSelect()
    {
        EnableComponent();
    }

    public void OnUnselect()
    {
        DisableComponent();
    }

    public void OnPreviewSelect()
    {
        EnableComponent();
    }

    public void OnPreviewUnselect()
    {
        DisableComponent();
    }

    public void OnPostPlacementChanged()
    {
    }

    void DrawMarkerPorts()
    {
        if (ports is null)
        {
            return;
        }

        DrawList(ports.Belts);
        DrawList(ports.Pipes);
    }

    void DrawList(ImmutableArray<AutonomousFactoryMarkerPortSpec> listed)
    {
        if (listed.IsDefaultOrEmpty)
        {
            return;
        }

        foreach (var port in listed)
        {
            DrawPort(port.Coordinates, port.Directions, port.Input);
        }
    }

    void DrawPort(Vector3Int localCoordinates, Directions3D directions, bool input)
    {
        var coordinates = block.TransformCoordinates(localCoordinates);
        foreach (var direction in directions)
        {
            var outward = block.TransformDirection(direction);
            var rotation = MarkerRotation(outward, input);
            entranceMarker!.DrawAtCoordinates(coordinates, MarkerYOffset, rotation);
        }
    }

    static Quaternion MarkerRotation(Direction3D outward, bool input)
    {
        var arrow = input ? outward.Across() : outward;
        if (arrow.IsHorizontal())
        {
            return Quaternion.AngleAxis(arrow.ToHorizontalAngle(), Vector3.up);
        }

        return arrow.ToRotation();
    }
}