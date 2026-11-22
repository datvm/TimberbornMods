namespace ConveyorBelt.Tests;

public class BeltTargetPortTests
{
    [Fact]
    public void SameCellAndOutwardNeighborMatches()
    {
        var cell = new Vector3Int(2, 3, 0);
        var outward = Direction3D.Up;
        var from = cell + outward.ToOffset();

        Assert.True(BeltTargetPorts.Matches(cell, outward, cell, from));
    }

    [Fact]
    public void DifferentFaceDoesNotMatch()
    {
        var cell = new Vector3Int(2, 3, 0);
        var from = cell + Direction3D.Right.ToOffset();

        Assert.False(BeltTargetPorts.Matches(cell, Direction3D.Up, cell, from));
        Assert.False(BeltTargetPorts.Matches(cell, Direction3D.Up, cell + Direction3D.Right.ToOffset(), from));
    }

    [Fact]
    public void InputPortIsNotUsedForExtract()
    {
        BuildingBeltTargetPortsSpec spec = new()
        {
            Inputs =
            [
                new()
                {
                    Coordinates = new(0, 0, 0),
                    Directions = Directions3D.Down,
                },
            ],
            Outputs =
            [
                new()
                {
                    Coordinates = new(0, 2, 0),
                    Directions = Directions3D.Up,
                },
            ],
        };

        var inputCell = new Vector3Int(0, 0, 0);
        var inputFrom = inputCell + Direction3D.Down.ToOffset();
        Assert.False(BeltTargetPorts.Accepts(spec, true, inputCell, inputFrom));

        var outputCell = new Vector3Int(0, 2, 0);
        var outputFrom = outputCell + Direction3D.Up.ToOffset();
        Assert.True(BeltTargetPorts.Accepts(spec, true, outputCell, outputFrom));
    }
}

public class ExtractFilterTests
{
    [Fact]
    public void EmptySelectionAllowsAnyId()
    {
        List<string> selected = [];

        Assert.True(ConveyorBeltExtractFilter.Allows(selected, "Log"));
        Assert.True(ConveyorBeltExtractFilter.Allows(selected, "Plank"));
    }

    [Fact]
    public void SelectionAllowsOnlyThoseIds()
    {
        List<string> selected = ["Log", "Gear"];

        Assert.True(ConveyorBeltExtractFilter.Allows(selected, "Log"));
        Assert.True(ConveyorBeltExtractFilter.Allows(selected, "Gear"));
        Assert.False(ConveyorBeltExtractFilter.Allows(selected, "Plank"));
    }
}
