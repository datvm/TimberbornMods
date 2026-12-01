namespace TimberPipes.Tests;

public class PipeFlowDirectionTests
{
    static readonly Direction3D[] Horizontal =
    [
        Direction3D.Down,
        Direction3D.Left,
        Direction3D.Up,
        Direction3D.Right,
    ];

    static readonly Orientation[] Yaw =
    [
        Orientation.Cw0,
        Orientation.Cw90,
        Orientation.Cw180,
        Orientation.Cw270,
    ];

    [Fact]
    public void StraightValveMatchesEveryYaw()
    {
        const Direction3D outlet = Direction3D.Up;

        foreach (var orientation in Yaw)
        {
            AssertClose(Placed(outlet, orientation, flipped: false), Expected(outlet, orientation, flipped: false));
        }
    }

    [Fact]
    public void Cw90Cw180AndCw270WereDoubled()
    {
        const Direction3D outlet = Direction3D.Up;
        AssertClose(Doubled(outlet, Orientation.Cw0, flipped: false), Expected(outlet, Orientation.Cw0, flipped: false));

        foreach (var orientation in new[] { Orientation.Cw90, Orientation.Cw180, Orientation.Cw270 })
        {
            var expected = Expected(outlet, orientation, flipped: false);
            AssertClose(Placed(outlet, orientation, flipped: false), expected);
            AssertFar(Doubled(outlet, orientation, flipped: false), expected);
        }
    }

    [Fact]
    public void ElbowEntersDownLeavesRight()
    {
        // Folktails one-way elbow: OpenIn Down is the open mouth, OpenOut Right is the ring.
        var inlet = PipeFlowDirection.Inlet(Direction3D.Down);
        var outlet = PipeFlowDirection.Outlet(Direction3D.Right);

        AssertClose(inlet.Flow, new(0f, 0f, 1f));
        AssertClose(outlet.Flow, new(1f, 0f, 0f));
        Assert.True(inlet.Position.z < 0.5f, $"inlet arrow sits past the corner at {inlet.Position}");
        Assert.True(outlet.Position.x > 0.5f, $"outlet arrow misses the ring leg at {outlet.Position}");
    }

    [Fact]
    public void ElbowFollowsBothLegs()
    {
        const Direction3D inlet = Direction3D.Down;
        const Direction3D outlet = Direction3D.Right;

        foreach (var orientation in Yaw)
        {
            foreach (var flipped in new[] { false, true })
            {
                AssertClose(PlacedIn(inlet, orientation, flipped), Negate(Expected(inlet, orientation, flipped)));
                AssertClose(Placed(outlet, orientation, flipped), Expected(outlet, orientation, flipped));
            }
        }
    }

    [Fact]
    public void HorizontalPlacementsMatchFlow()
    {
        foreach (var direction in Horizontal)
        {
            foreach (var orientation in Yaw)
            {
                foreach (var flipped in new[] { false, true })
                {
                    AssertClose(Placed(direction, orientation, flipped), Expected(direction, orientation, flipped));
                }
            }
        }
    }

    [Fact]
    public void FlowSwapsGridYIntoUnityZ()
    {
        AssertClose(PipeFlowDirection.Flow(Direction3D.Up), new(0f, 0f, 1f));
        AssertClose(PipeFlowDirection.Flow(Direction3D.Down), new(0f, 0f, -1f));
        AssertClose(PipeFlowDirection.Flow(Direction3D.Right), new(1f, 0f, 0f));
        AssertClose(PipeFlowDirection.Flow(Direction3D.Left), new(-1f, 0f, 0f));
        AssertClose(PipeFlowDirection.Flow(Direction3D.Top), new(0f, 1f, 0f));
        AssertClose(PipeFlowDirection.Flow(Direction3D.Bottom), new(0f, -1f, 0f));
    }

    static Vector3 Placed(Direction3D direction, Orientation orientation, bool flipped)
        => Place(PipeFlowDirection.Outlet(direction).Flow, orientation, flipped);

    static Vector3 PlacedIn(Direction3D direction, Orientation orientation, bool flipped)
        => Place(PipeFlowDirection.Inlet(direction).Flow, orientation, flipped);

    static Vector3 Place(Vector3 localFlow, Orientation orientation, bool flipped)
    {
        if (flipped)
        {
            localFlow = new(-localFlow.x, localFlow.y, localFlow.z);
        }

        return orientation.TransformInWorldSpace(localFlow);
    }

    static Vector3 Doubled(Direction3D direction, Orientation orientation, bool flipped)
    {
        var world = new FlipMode(flipped).Transform(direction).RotateHorizontally(orientation);
        return Place(PipeFlowDirection.Flow(world), orientation, flipped);
    }

    static Vector3 Expected(Direction3D direction, Orientation orientation, bool flipped)
    {
        var world = new FlipMode(flipped).Transform(direction).RotateHorizontally(orientation);
        return CoordinateSystem.GridToWorld(world.ToOffset());
    }

    static Vector3 Negate(Vector3 value) => new(-value.x, -value.y, -value.z);

    static void AssertClose(Vector3 actual, Vector3 expected)
    {
        Assert.Equal(expected.x, actual.x, 3);
        Assert.Equal(expected.y, actual.y, 3);
        Assert.Equal(expected.z, actual.z, 3);
    }

    static void AssertFar(Vector3 actual, Vector3 expected)
    {
        var dx = actual.x - expected.x;
        var dy = actual.y - expected.y;
        var dz = actual.z - expected.z;
        Assert.True(dx * dx + dy * dy + dz * dz > 0.25f, $"{actual} still matches {expected}");
    }
}
