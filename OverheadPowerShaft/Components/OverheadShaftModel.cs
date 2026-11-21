namespace OverheadPowerShaft.Components;

readonly record struct ArmPair(
    GameObject Link,
    GameObject Drop,
    Transform LinkSpin,
    Transform DropSpin,
    Transform DropCoupler);

enum ArmKind
{
    None,
    Link,
    Drop,
}

class OverheadShaftModel(
    IBlockService blockService,
    PreviewBlockService previewBlockService,
    NonlinearAnimationManager nonlinearAnimationManager,
    EventBus eventBus)
    : BaseComponent, IAwakableComponent, IInitializablePreview, IPostInitializableEntity,
        IPrePlacementChangeListener, IPostPlacementChangeListener, IPreviewSelectionListener,
        IFinishedStateListener, IModelUpdater, IMechanicalModelUpdater, IUpdatableComponent
{
    // Same full-turn rate as the vanilla axle node animation (3.6 degrees per frame at 24 fps).
    const float DegreesPerSecond = 86.4f;

    static readonly Direction3D[] Horizontal =
    [
        Direction3D.Up,
        Direction3D.Right,
        Direction3D.Down,
        Direction3D.Left,
    ];

    // Up false, Right true, Down true, Left false. Adjacent arms then mesh, and a straight pair shares one spin.
    static readonly bool[] CanonicalReversed = [false, true, true, false];

    BlockObject blockObject = null!;
    MechanicalNode mechanicalNode = null!;
    Dictionary<Direction3D, ArmPair> arms = [];
    readonly Vector3Int[] neighbors = new Vector3Int[Horizontal.Length];
    readonly bool[] connected = new bool[Horizontal.Length];
    readonly float[] signs = [1f, -1f, -1f, 1f];
    float spinAngle;
    bool hasNeighbors;
    bool listening;

    public void Awake()
    {
        blockObject = GetComponent<BlockObject>();
        mechanicalNode = GetComponent<MechanicalNode>();
        GameObject finished = GameObject.FindChild("#Finished");
        foreach (Direction3D direction in Horizontal)
        {
            string name = direction.ToString();
            arms[direction] = new(
                finished.FindChild("Link" + name),
                finished.FindChild("Drop" + name),
                finished.FindChild("Link" + name + "Spin").transform,
                finished.FindChild("Drop" + name + "Spin").transform,
                finished.FindChild("Drop" + name + "Coupler").transform);
        }

        HideArms();
    }

    public void InitializePreview()
    {
        Refresh();
    }

    public void PostInitializeEntity()
    {
        Refresh();
    }

    public void OnPrePlacementChanged()
    {
        NotifyNeighbors();
    }

    public void OnPostPlacementChanged()
    {
        Refresh();
    }

    public void OnPreviewSelect()
    {
        Refresh();
    }

    public void OnPreviewUnselect()
    {
        NotifyNeighbors();
    }

    public void OnEnterFinishedState()
    {
        if (!listening)
        {
            eventBus.Register(this);
            listening = true;
        }

        Refresh();
        RepairLinks();
    }

    public void OnExitFinishedState()
    {
        DropOneWayNeighbors();
        if (!listening)
        {
            return;
        }

        eventBus.Unregister(this);
        listening = false;
    }

    // Deleting the older partner clears the shared back-link and leaves this shaft pointing at it.
    // The spin walk then crashes. Put the link back, or drop a neighbor that still points here.
    [OnEvent]
    public void OnExitedFinishedState(ExitedFinishedStateEvent exitedFinishedState)
    {
        if (!blockObject || !blockObject.IsFinished || exitedFinishedState.BlockObject == blockObject)
        {
            return;
        }

        RepairLinks();
    }

    public void UpdateModel()
    {
        ApplyArms();
    }

    public void Update()
    {
        UpdateSigns();
        float rate = SpinRate();
        if (rate != 0f)
        {
            spinAngle += Time.deltaTime * rate;
            if (spinAngle >= 360f)
            {
                spinAngle -= 360f;
            }
        }

        ApplySpin();
    }

    void Refresh()
    {
        NotifyNeighbors();
        RememberNeighbors();
        ApplyArms();
        NotifyNeighbors();
    }

    void ApplyArms()
    {
        if (!blockObject || arms.Count == 0 || !blockObject.Positioned)
        {
            HideArms();
            return;
        }

        int realCount = 0;
        ArmKind[] shown = new ArmKind[Horizontal.Length];
        for (int i = 0; i < Horizontal.Length; i++)
        {
            ArmKind kind = Classify(Horizontal[i]);
            connected[i] = kind != ArmKind.None;
            shown[i] = kind;
            if (connected[i])
            {
                realCount++;
            }
        }

        if (realCount == 0)
        {
            for (int i = 0; i < shown.Length; i++)
            {
                shown[i] = ArmKind.Link;
            }
        }
        else if (realCount == 1)
        {
            for (int i = 0; i < shown.Length; i++)
            {
                if (shown[i] != ArmKind.None)
                {
                    shown[(i + 2) % shown.Length] = ArmKind.Link;
                    break;
                }
            }
        }

        UpdateSigns();
        for (int i = 0; i < Horizontal.Length; i++)
        {
            ArmPair pair = arms[Horizontal[i]];
            pair.Link.SetActive(shown[i] == ArmKind.Link);
            pair.Drop.SetActive(shown[i] == ArmKind.Drop);
        }
    }

    void HideArms()
    {
        for (int i = 0; i < connected.Length; i++)
        {
            connected[i] = false;
        }

        foreach (ArmPair pair in arms.Values)
        {
            pair.Link.SetActive(false);
            pair.Drop.SetActive(false);
        }
    }

    void UpdateSigns()
    {
        int reference = -1;
        for (int i = 0; i < connected.Length; i++)
        {
            if (connected[i])
            {
                reference = i;
                break;
            }
        }

        bool flip = false;
        if (reference >= 0)
        {
            flip = TransputReversed(Horizontal[reference]) != CanonicalReversed[reference];
        }

        for (int i = 0; i < connected.Length; i++)
        {
            bool reversed = connected[i]
                ? TransputReversed(Horizontal[i])
                : CanonicalReversed[i] ^ flip;
            signs[i] = reversed ? -1f : 1f;
        }
    }

    void ApplySpin()
    {
        for (int i = 0; i < Horizontal.Length; i++)
        {
            if (!arms.TryGetValue(Horizontal[i], out ArmPair pair))
            {
                continue;
            }

            Quaternion rotation = Quaternion.AngleAxis(spinAngle * signs[i], Vector3.forward);
            if (pair.Link.activeSelf)
            {
                pair.LinkSpin.localRotation = rotation;
            }

            if (pair.Drop.activeSelf)
            {
                pair.DropSpin.localRotation = rotation;
                pair.DropCoupler.localRotation = rotation;
            }
        }
    }

    float SpinRate()
    {
        if (!blockObject || !blockObject.IsFinished || !mechanicalNode)
        {
            return 0f;
        }

        if (!mechanicalNode.ActiveAndPowered || mechanicalNode.PowerEfficiency <= 0f)
        {
            return 0f;
        }

        return mechanicalNode.PowerEfficiency * nonlinearAnimationManager.SpeedMultiplier * DegreesPerSecond;
    }

    bool TransputReversed(Direction3D direction)
    {
        if (!mechanicalNode || mechanicalNode.Transputs.IsDefaultOrEmpty)
        {
            return false;
        }

        foreach (Transput transput in mechanicalNode.Transputs)
        {
            if (transput.BaseDirection == direction)
            {
                return transput.ReversedRotation;
            }
        }

        return false;
    }

    ArmKind Classify(Direction3D local)
    {
        Direction3D world = blockObject.TransformDirection(local);
        Vector3Int coordinates = blockObject.Coordinates + world.ToOffset();
        TransputProvider provider = First<TransputProvider>(coordinates);
        if (!provider || !Faces(provider, world))
        {
            return ArmKind.None;
        }

        if (provider.GetComponent<OverheadShaftModel>())
        {
            return ArmKind.Link;
        }

        return ArmKind.Drop;
    }

    bool Faces(TransputProvider provider, Direction3D towardNeighbor)
    {
        BlockObject owner = provider.GetComponent<BlockObject>();
        if (!owner)
        {
            return false;
        }

        Direction3D back = towardNeighbor.Across();
        foreach (TransputSpec spec in provider.TransputSpecs)
        {
            Vector3Int coordinates = owner.TransformCoordinates(spec.Coordinates);
            foreach (Direction3D direction in spec.Directions)
            {
                Direction3D world = owner.TransformDirection(direction);
                if (coordinates + world.ToOffset() == blockObject.Coordinates && world == back)
                {
                    return true;
                }
            }
        }

        return false;
    }

    void RememberNeighbors()
    {
        if (!blockObject.Positioned)
        {
            hasNeighbors = false;
            return;
        }

        for (int i = 0; i < Horizontal.Length; i++)
        {
            Direction3D world = blockObject.TransformDirection(Horizontal[i]);
            neighbors[i] = blockObject.Coordinates + world.ToOffset();
        }

        hasNeighbors = true;
    }

    void NotifyNeighbors()
    {
        if (!hasNeighbors)
        {
            return;
        }

        foreach (Vector3Int coordinates in neighbors)
        {
            BlockObjectModelController placed = blockService.GetFirstObjectWithComponentAt<BlockObjectModelController>(coordinates);
            if (placed)
            {
                placed.UpdateModel();
            }

            BlockObjectModelController preview = previewBlockService.GetFirstObjectWithComponentAt<BlockObjectModelController>(coordinates);
            if (preview)
            {
                preview.UpdateModel();
            }
        }
    }

    T First<T>(Vector3Int coordinates) where T : BaseComponent
    {
        T placed = blockService.GetFirstObjectWithComponentAt<T>(coordinates);
        if (placed)
        {
            return placed;
        }

        return previewBlockService.GetFirstObjectWithComponentAt<T>(coordinates);
    }

    void RepairLinks()
    {
        if (!mechanicalNode || mechanicalNode.Transputs.IsDefaultOrEmpty || !blockObject || !blockObject.Positioned)
        {
            return;
        }

        foreach (Transput ours in mechanicalNode.Transputs)
        {
            Transput other = ours.ConnectedTransput;
            if (other == null)
            {
                continue;
            }

            if (other.ConnectedTransput == ours)
            {
                ReleaseStale(other, ours);
                continue;
            }

            MechanicalNode partner = other.ParentNode;
            if (other.ConnectedTransput == null && partner && partner.Graph != null && other.Faces(ours))
            {
                other.Connect(ours);
                continue;
            }

            ours.Disconnect();
        }

        DropOneWayNeighbors();
    }

    void ReleaseStale(Transput partner, Transput ours)
    {
        ReleaseStaleAt(blockObject.Coordinates, partner, ours);
        if (!partner.ParentNode)
        {
            return;
        }

        BlockObject owner = partner.ParentNode.GetComponent<BlockObject>();
        if (!owner || !owner.Positioned)
        {
            return;
        }

        ReleaseStaleAt(owner.Coordinates, partner, ours);
    }

    void ReleaseStaleAt(Vector3Int coordinates, Transput partner, Transput ours)
    {
        foreach (BlockObject block in blockService.GetObjectsAt(coordinates))
        {
            MechanicalNode node = block.GetComponent<MechanicalNode>();
            if (!node || node == mechanicalNode || node.Transputs.IsDefaultOrEmpty)
            {
                continue;
            }

            foreach (Transput transput in node.Transputs)
            {
                if (transput != ours && transput.ConnectedTransput == partner)
                {
                    transput.Disconnect();
                }
            }
        }
    }

    void DropOneWayNeighbors()
    {
        if (!mechanicalNode || mechanicalNode.Transputs.IsDefaultOrEmpty || !blockObject || !blockObject.Positioned)
        {
            return;
        }

        DropOneWayAt(blockObject.Coordinates);
        foreach (Direction3D direction in Horizontal)
        {
            Direction3D world = blockObject.TransformDirection(direction);
            DropOneWayAt(blockObject.Coordinates + world.ToOffset());
        }
    }

    void DropOneWayAt(Vector3Int coordinates)
    {
        foreach (BlockObject block in blockService.GetObjectsAt(coordinates))
        {
            MechanicalNode node = block.GetComponent<MechanicalNode>();
            if (!node || node == mechanicalNode || node.Transputs.IsDefaultOrEmpty)
            {
                continue;
            }

            foreach (Transput transput in node.Transputs)
            {
                if (transput.ConnectedTransput == null || transput.ConnectedTransput.ParentNode != mechanicalNode)
                {
                    continue;
                }

                if (!PointsBack(transput))
                {
                    transput.Disconnect();
                }
            }
        }
    }

    bool PointsBack(Transput transput)
    {
        foreach (Transput ours in mechanicalNode.Transputs)
        {
            if (ours.ConnectedTransput == transput)
            {
                return true;
            }
        }

        return false;
    }
}
