namespace TimberPipes.Components;

[AddTemplateModule2(typeof(DirectedPipeSpec))]
public class PipeFlowArrow(PipeArrowRepository arrows)
    : BaseComponent, IAwakableComponent, IPreviewSelectionListener, ISelectionListener, IPostPlacementChangeListener, IDeletableEntity
{
    static readonly Vector3 ArrowScale = new(0.7f, 0.4f, 1f);

    BlockObject block = null!;
    BuildingPipeSpec spec = null!;
    bool keepFlow;
    GameObject? arrowRoot;
    bool focused;

    public void Awake()
    {
        block = GetComponent<BlockObject>();
        spec = GetComponent<BuildingPipeSpec>();
        keepFlow = TryGetComponent<DirectedPipeSpec>(out var directed) && directed.KeepFlowWhenFlipped;
    }

    public void OnPreviewSelect() => SetFocused(true);

    public void OnPreviewUnselect() => SetFocused(false);

    public void OnSelect() => SetFocused(true);

    public void OnUnselect() => SetFocused(false);

    public void OnPostPlacementChanged()
    {
        if (!focused)
        {
            return;
        }

        Rebuild();
    }

    public void DeleteEntity() => SetFocused(false);

    void SetFocused(bool value)
    {
        focused = value;
        if (!value)
        {
            if (arrowRoot)
            {
                arrowRoot.SetActive(false);
            }

            return;
        }

        EnsureRoot();
        Rebuild();
        arrowRoot!.SetActive(true);
    }

    void EnsureRoot()
    {
        if (arrowRoot)
        {
            return;
        }

        arrowRoot = new GameObject("FlowArrow");
        arrowRoot.transform.SetParent(Transform, false);
    }

    void Rebuild()
    {
        if (!arrowRoot || spec is null || !arrows.ArrowMesh)
        {
            return;
        }

        for (var i = arrowRoot.transform.childCount - 1; i >= 0; i--)
        {
            Object.Destroy(arrowRoot.transform.GetChild(i).gameObject);
        }

        Direction3D? inflow = null;
        Direction3D? outflow = null;
        foreach (var port in spec.Ports)
        {
            var state = DirectedPipeOrient.State(port, block.FlipMode.IsFlipped, keepFlow);
            foreach (var direction in port.Directions)
            {
                if (inflow is null && (state & PipePortState.OpenIn) != 0)
                {
                    inflow = direction;
                }

                if (outflow is null && (state & PipePortState.OpenOut) != 0)
                {
                    outflow = direction;
                }
            }
        }

        if (outflow is not { } outDir)
        {
            return;
        }

        var outward = PipeFlowDirection.Flow(outDir);
        if (inflow is { } inDir && PipeFlowDirection.IsBend(PipeFlowDirection.Flow(inDir), outward))
        {
            var inlet = PipeFlowDirection.Inlet(inDir);
            var outlet = PipeFlowDirection.Outlet(outDir);
            Render("In", inlet.Position, inlet.Flow);
            Render("Out", outlet.Position, outlet.Flow);
            return;
        }

        Render("Flow", PipeFlowDirection.Center, outward);
    }

    void Render(string name, Vector3 position, Vector3 flow)
    {
        if (flow.sqrMagnitude < 0.01f || !arrowRoot)
        {
            return;
        }

        flow.Normalize();
        var normal = Vector3.up;
        if (Mathf.Abs(Vector3.Dot(flow, Vector3.up)) > 0.9f)
        {
            normal = Vector3.back;
            position = new(0.72f, 0.55f, 0.5f);
        }

        var arrow = new GameObject(name);
        arrow.transform.SetParent(arrowRoot.transform, false);
        arrow.transform.SetLocalPositionAndRotation(position, Quaternion.LookRotation(normal, flow));
        arrow.transform.localScale = ArrowScale;
        arrow.AddComponent<MeshFilter>().sharedMesh = arrows.ArrowMesh;
        arrow.AddComponent<MeshRenderer>().sharedMaterial = arrows.ArrowMaterial;
    }
}
