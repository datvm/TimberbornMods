namespace ConveyorBelt.Specs;

public enum BeltShape
{
    Straight,
    Corner,
    RiserUp,
    RiserDown,
    Impermeable,
    ElbowInUp,
    ElbowInDown,
    ElbowOutUp,
    ElbowOutDown,
}

public record BeltSystemSpec : ComponentSpec;

public record FloodableBeltSpec : ComponentSpec;

public record BeltCarrierSpec : ComponentSpec
{
    [Serialize]
    public BeltShape Shape { get; init; }

    [Serialize]
    public string Speed { get; init; } = "";
}

public record BeltLiftSpec : ComponentSpec
{
    [Serialize]
    public bool Out { get; init; }
}

public record BeltMergerSpec : ComponentSpec;

public record BeltSplitterSpec : ComponentSpec;

public record SmartSplitterSpec : ComponentSpec;

// Local cell and outward faces. Inputs take a belt. Outputs let a belt extract.
// No spec means any face. An empty list means none.
public record BuildingBeltTargetPortsSpec : ComponentSpec
{
    [Serialize]
    public ImmutableArray<BeltTargetPortSpec> Inputs { get; init; } = [];

    [Serialize]
    public ImmutableArray<BeltTargetPortSpec> Outputs { get; init; } = [];
}

public record BeltTargetPortSpec
{
    [Serialize]
    public Vector3Int Coordinates { get; init; }

    [Serialize]
    public Directions3D Directions { get; init; }
}
