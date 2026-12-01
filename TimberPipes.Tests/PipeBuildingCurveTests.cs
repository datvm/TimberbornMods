namespace TimberPipes.Tests;

public class PipeBuildingCurveTests
{
    [Fact]
    public void InsetFollowsOutward()
    {
        var mouth = new Vector3(0.5f, 0.5f, PipeBuildingCurve.CurveMouthZ);
        var drop = new Vector3(0.5f, 0.08f, PipeBuildingCurve.DropCenterZ);

        var up = PipeBuildingCurve.Pose(Direction3D.Up);
        AssertClose(up.Position, PipeFlowDirection.Flow(Direction3D.Up) * PipeBuildingCurve.OutwardShift);
        Assert.Equal(0f, Quaternion.Angle(up.Rotation, Quaternion.identity), 3);
        AssertClose(up.Rotation * mouth + up.Position, new(0.5f, 0.5f, PipeBuildingCurve.PipeMouthZ));
        AssertClose(
            up.Rotation * drop + up.Position,
            new(0.5f, 0.08f, PipeBuildingCurve.PipeMouthZ + PipeBuildingCurve.DropInset));

        var down = PipeBuildingCurve.Pose(Direction3D.Down);
        AssertClose(
            down.Position,
            new Vector3(1f, 0f, 1f) + PipeFlowDirection.Flow(Direction3D.Down) * PipeBuildingCurve.OutwardShift);
        AssertClose(down.Rotation * mouth + down.Position, new(0.5f, 0.5f, 0f));
        var placed = down.Rotation * drop + down.Position;
        Assert.Equal(0.5f, placed.x, 3);
        Assert.True(placed.z < 0f, $"down drop stays inside the pipe tile at {placed}");
    }

    static void AssertClose(Vector3 actual, Vector3 expected)
    {
        Assert.Equal(expected.x, actual.x, 3);
        Assert.Equal(expected.y, actual.y, 3);
        Assert.Equal(expected.z, actual.z, 3);
    }
}
