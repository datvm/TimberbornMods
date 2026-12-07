namespace AutonomousFactories.Specs;

public record AutonomousFactorySpec : ComponentSpec
{
    [Serialize]
    public AutonomousFactoryPortsSpec Ports { get; init; } = null!;

    [Serialize]
    public ImmutableArray<AutonomousFactoryPortsSpec> AlsoAccept { get; init; } = [];

    [Serialize]
    public bool RequiresLiquidInRecipe { get; init; }

    [Serialize]
    public int MaxSolidIngredients { get; init; }

    [Serialize]
    public int MaxLiquidIngredients { get; init; }
}

public record AutonomousFactoryPortsSpec : ComponentSpec
{
    [Serialize]
    public AutonomousSlotsSpec Inputs { get; init; } = null!;

    [Serialize]
    public AutonomousSlotsSpec Outputs { get; init; } = null!;
}

public record AutonomousSlotsSpec
{
    [Serialize]
    public int Belt { get; init; }

    [Serialize]
    public int Pipe { get; init; }
}

public record AutonomousFactoryMarkerPortsSpec : ComponentSpec
{
    [Serialize]
    public ImmutableArray<AutonomousFactoryMarkerPortSpec> Belts { get; init; } = [];

    [Serialize]
    public ImmutableArray<AutonomousFactoryMarkerPortSpec> Pipes { get; init; } = [];
}

public record AutonomousFactoryMarkerPortSpec
{
    [Serialize]
    public Vector3Int Coordinates { get; init; }

    [Serialize]
    public Directions3D Directions { get; init; }

    [Serialize]
    public bool Input { get; init; }
}
