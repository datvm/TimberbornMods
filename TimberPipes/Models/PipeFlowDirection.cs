namespace TimberPipes.Models;

public readonly record struct PipeArrowPose(Vector3 Position, Vector3 Flow);

public static class PipeFlowDirection
{
    // Local Unity flow. The arrow mesh points along +Y, and LookRotation uses this as up.
    // BlockObject already yaws around Unity Y and flips local X, so this stays unrotated.
    public static readonly Vector3 Center = new(0.5f, 0.7f, 0.5f);

    // Far enough along the leg that the arrow head stays on that leg, short of the corner.
    const float LegOffset = 0.28f;

    public static Vector3 Flow(Direction3D direction)
        => CoordinateSystem.GridToWorld(direction.ToOffset());

    public static bool IsBend(Vector3 inletOutward, Vector3 outletOutward)
        => Vector3.Dot(outletOutward, inletOutward) > -0.5f;

    // Port direction points out of the opening. Inlet flow runs from that opening back into the bend.
    public static PipeArrowPose Inlet(Direction3D port)
    {
        var outward = Flow(port);
        return new(Center + outward * LegOffset, -outward);
    }

    public static PipeArrowPose Outlet(Direction3D port)
    {
        var outward = Flow(port);
        return new(Center + outward * LegOffset, outward);
    }
}
