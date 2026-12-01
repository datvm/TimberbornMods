namespace AutonomousFactories.Components;

[AddTemplateModule2(typeof(AutonomousFactorySpec))]
public class AutonomousFactoryPortMarkerDrawer(
    AutonomousFactoryMarkerVisibility visibility,
    MarkerDrawerFactory markers
)
    : BaseComponent,
        IAwakableComponent,
        IInitializablePreview,
        IInitializableEntity,
        ILateUpdatableComponent,
        ISelectionListener,
        IPreviewSelectionListener,
        IDeletableEntity
{
    const float ArrowY = 0.2f;

    BlockObject block = null!;
    BlockObjectModelController? modelController;
    AutonomousFactoryMarkerPortsSpec? ports;
    MeshDrawer? entrance;
    bool listening;
    bool focused;

    public void Awake()
    {
        block = GetComponent<BlockObject>();
        if (TryGetComponent<BlockObjectModelController>(out var controller))
        {
            modelController = controller;
        }

        if (TryGetComponent<AutonomousFactoryMarkerPortsSpec>(out var markersSpec))
        {
            ports = markersSpec;
        }

        DisableComponent();
        visibility.Changed += OnVisibility;
        listening = true;
    }

    public void InitializePreview() => Prepare();

    public void InitializeEntity() => Prepare();

    public void LateUpdate()
    {
        if (entrance is not { } marker)
        {
            return;
        }

        if (modelController is not null && !modelController.IsAnyModelShown)
        {
            return;
        }

        DrawArrows(marker);
    }

    public void OnSelect() => SetFocused(true);

    public void OnUnselect() => SetFocused(false);

    public void OnPreviewSelect() => SetFocused(true);

    public void OnPreviewUnselect() => SetFocused(false);

    public void DeleteEntity()
    {
        SetFocused(false);
        if (!listening)
        {
            return;
        }

        listening = false;
        visibility.Changed -= OnVisibility;
    }

    void Prepare()
    {
        entrance ??= markers.CreateEntranceMarkerDrawer();
        Apply();
    }

    void SetFocused(bool value)
    {
        if (focused == value)
        {
            return;
        }

        focused = value;
        visibility.Focus(value);
    }

    void OnVisibility()
    {
        if (!this)
        {
            return;
        }

        Apply();
    }

    void Apply()
    {
        if (visibility.Visible)
        {
            EnableComponent();
            return;
        }

        DisableComponent();
    }

    void DrawArrows(MeshDrawer marker)
    {
        if (ports is null)
        {
            return;
        }

        DrawArrows(marker, ports.Belts);
        DrawArrows(marker, ports.Pipes);
    }

    void DrawArrows(MeshDrawer marker, ImmutableArray<AutonomousFactoryMarkerPortSpec> listed)
    {
        if (listed.IsDefaultOrEmpty)
        {
            return;
        }

        foreach (var port in listed)
        {
            var coordinates = block.TransformCoordinates(port.Coordinates);
            foreach (var direction in port.Directions)
            {
                var outward = block.TransformDirection(direction);
                var approach = coordinates + outward.ToOffset();
                var facing = port.Input ? outward.Across() : outward;
                marker.DrawAtCoordinates(approach, ArrowY, MarkerRotation(facing));
            }
        }
    }

    static Quaternion MarkerRotation(Direction3D facing)
    {
        if (facing.IsHorizontal())
        {
            return Quaternion.AngleAxis(facing.ToHorizontalAngle(), Vector3.up);
        }

        return facing.ToRotation();
    }
}
