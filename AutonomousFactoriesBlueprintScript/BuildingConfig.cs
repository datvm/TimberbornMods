public readonly record struct GoodAmount(string Id, int Amount);

public readonly record struct GridCell(int X, int Y, int Z);

public readonly record struct BeltPort(GridCell Coordinates, string Directions);

public readonly record struct PipePort(GridCell Coordinates, string Directions, string State);

public readonly record struct BuildingSpecConfig(GoodAmount[] BuildingCost, int ScienceCost);

public readonly record struct MechanicalNodeConfig(int PowerInput);

public readonly record struct PlaceableConfig(string ToolGroupId, int ToolOrder);

public readonly record struct SlotCountConfig(int Belt, int Pipe);

public readonly record struct FactoryPortsConfig(SlotCountConfig Inputs, SlotCountConfig Outputs);

public readonly record struct FactorySpecConfig(
    FactoryPortsConfig Ports,
    bool RequiresLiquidInRecipe,
    int MaxSolidIngredients,
    int MaxLiquidIngredients);

public readonly record struct BeltPortsConfig(BeltPort[] Inputs, BeltPort[] Outputs);

public readonly record struct PipePortsConfig(PipePort[] Ports);

public readonly record struct BuildingConfig(
    BuildingSpecConfig BuildingSpec,
    MechanicalNodeConfig MechanicalNodeSpec,
    PlaceableConfig PlaceableBlockObjectSpec,
    FactorySpecConfig AutonomousFactorySpec,
    BeltPortsConfig BuildingBeltTargetPortsSpec,
    PipePortsConfig BuildingPipeTargetPortsSpec);
