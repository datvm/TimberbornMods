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

        var left = PipeBuildingCurve.Pose(Direction3D.Left);
        AssertClose(left.Rotation * mouth + left.Position, new(0f, 0.5f, 0.5f));
        var leftDrop = left.Rotation * drop + left.Position;
        Assert.Equal(0.5f, leftDrop.z, 3);
        Assert.True(leftDrop.x < 0f, $"left drop stays inside the pipe tile at {leftDrop}");

        var right = PipeBuildingCurve.Pose(Direction3D.Right);
        AssertClose(right.Rotation * mouth + right.Position, new(1f, 0.5f, 0.5f));
        var rightDrop = right.Rotation * drop + right.Position;
        Assert.Equal(0.5f, rightDrop.z, 3);
        Assert.True(rightDrop.x > 1f, $"right drop stays inside the pipe tile at {rightDrop}");
    }

    [Fact]
    public void HideDropWithoutConnection()
    {
        Assert.False(PipeBuildingCurve.ShowDrop(ExtractionPortJob.Fill, false, false, false));
        Assert.False(PipeBuildingCurve.ShowDrop(ExtractionPortJob.Extract, false, false, false));
        Assert.False(PipeBuildingCurve.ShowDrop(ExtractionPortJob.Fill, false, true, false));
        Assert.False(PipeBuildingCurve.ShowDrop(ExtractionPortJob.Extract, true, false, false));
        Assert.False(PipeBuildingCurve.ShowDrop(ExtractionPortJob.None, true, true, false));
    }

    [Fact]
    public void ShowDropWhenConnected()
    {
        Assert.True(PipeBuildingCurve.ShowDrop(ExtractionPortJob.Fill, true, false, false));
        Assert.True(PipeBuildingCurve.ShowDrop(ExtractionPortJob.Extract, false, true, false));
        Assert.True(PipeBuildingCurve.ShowDrop(ExtractionPortJob.None, false, false, true));
        Assert.True(PipeBuildingCurve.ShowDrop(ExtractionPortJob.Fill, false, false, true));
    }

    [Fact]
    public void IgnoreVerticalEnds()
    {
        var top = PipeBuildingCurve.Pose(Direction3D.Top);
        AssertClose(top.Position, Vector3.zero);
        Assert.Equal(0f, Quaternion.Angle(top.Rotation, Quaternion.identity), 3);

        var bottom = PipeBuildingCurve.Pose(Direction3D.Bottom);
        AssertClose(bottom.Position, Vector3.zero);
        Assert.Equal(0f, Quaternion.Angle(bottom.Rotation, Quaternion.identity), 3);
    }

    static void AssertClose(Vector3 actual, Vector3 expected)
    {
        Assert.Equal(expected.x, actual.x, 3);
        Assert.Equal(expected.y, actual.y, 3);
        Assert.Equal(expected.z, actual.z, 3);
    }
}
