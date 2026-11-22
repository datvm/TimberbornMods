namespace ConveyorBelt.Components;

[AddTemplateModule2(typeof(BuildingBeltTargetPortsSpec))]
public class BuildingBeltTargetPortMarkerDrawer(MarkerDrawerFactory markerDrawerFactory)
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
    BuildingBeltTargetPortsSpec? ports;
    MeshDrawer? entranceMarker;

    public void Awake()
    {
        block = GetComponent<BlockObject>();
        modelController = GetComponent<BlockObjectModelController>();
        if (TryGetComponent<BuildingBeltTargetPortsSpec>(out var spec))
        {
            ports = spec;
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
        if (entranceMarker is not { } marker)
        {
            return;
        }

        if (modelController is not null && !modelController.IsAnyModelShown)
        {
            return;
        }

        DrawPorts(marker);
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

    void DrawPorts(MeshDrawer marker)
    {
        if (ports is null)
        {
            return;
        }

        foreach (var port in ports.Inputs)
        {
            DrawPort(marker, port.Coordinates, port.Directions, input: true);
        }

        foreach (var port in ports.Outputs)
        {
            DrawPort(marker, port.Coordinates, port.Directions, input: false);
        }
    }

    void DrawPort(MeshDrawer marker, Vector3Int localCoordinates, Directions3D directions, bool input)
    {
        var coordinates = block.TransformCoordinates(localCoordinates);
        foreach (var direction in directions)
        {
            var outward = block.TransformDirection(direction);
            var rotation = MarkerRotation(outward, input);
            marker.DrawAtCoordinates(coordinates, MarkerYOffset, rotation);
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
