namespace TimberPipes.Models;

public readonly record struct PipeCurvePose(Vector3 Position, Quaternion Rotation);

public static class PipeBuildingCurve
{
    // Opening left after the straight run behind the bend was removed.
    public const float CurveMouthZ = 0.5f;

    // Dark end ring of the Folktails straight pipe, on local Up.
    public const float PipeMouthZ = 1f;

    // Center of the ground opening, in the curve mesh.
    public const float DropCenterZ = 0.75f;

    public const float OutwardShift = PipeMouthZ - CurveMouthZ;
    public const float DropInset = DropCenterZ - CurveMouthZ;

    // Half turn around Y, the same turn as Euler(0, 180, 0). The mesh drop points at local Up.
    static readonly Quaternion HalfTurn = new(0f, 1f, 0f, 0f);

    // Tile-center pivot for that half turn. (x, y, z) lands on (1 - x, y, 1 - z).
    static readonly Vector3 DownPivot = new(1f, 0f, 1f);

    public static PipeCurvePose Pose(Direction3D end)
    {
        var shift = PipeFlowDirection.Flow(end) * OutwardShift;
        if (end == Direction3D.Down)
        {
            return new(DownPivot + shift, HalfTurn);
        }

        return new(shift, Quaternion.identity);
    }
}
