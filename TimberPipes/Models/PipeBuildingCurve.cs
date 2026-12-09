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

    // Tile-center pivot for yaw. The mesh drop points at local Up (+Z).
    static readonly Vector3 TileCenter = new(0.5f, 0f, 0.5f);

    // 90° around Y. sin(45°) = cos(45°) = √2/2.
    static readonly Quaternion YawRight = new(0f, 0.70710677f, 0f, 0.70710677f);

    // Half turn around Y, the same turn as Euler(0, 180, 0).
    static readonly Quaternion YawDown = new(0f, 1f, 0f, 0f);

    static readonly Quaternion YawLeft = new(0f, -0.70710677f, 0f, 0.70710677f);

    public static bool ShowDrop(ExtractionPortJob job, bool canFill, bool canExtract, bool facesTank)
    {
        if (facesTank)
        {
            return true;
        }

        if (ExtractionPortIo.HasFill(job) && canFill)
        {
            return true;
        }

        return ExtractionPortIo.HasExtract(job) && canExtract;
    }

    public static PipeCurvePose Pose(Direction3D end)
    {
        if (!end.IsHorizontal())
        {
            return new(Vector3.zero, Quaternion.identity);
        }

        var rotation = end switch
        {
            Direction3D.Right => YawRight,
            Direction3D.Down => YawDown,
            Direction3D.Left => YawLeft,
            _ => Quaternion.identity,
        };
        var outward = PipeFlowDirection.Flow(end);
        var position = rotation * -TileCenter + TileCenter + outward * OutwardShift;
        return new(position, rotation);
    }
}
