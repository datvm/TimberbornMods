namespace ConveyorBelt.Specs;

public static class BeltTargetPorts
{
    public static bool Matches(Vector3Int cell, Direction3D outward, Vector3Int to, Vector3Int from)
        => to == cell && from == cell + outward.ToOffset();

    public static bool Accepts(BuildingBeltTargetPortsSpec ports, bool extract, Vector3Int to, Vector3Int from)
        => Accepts(ports, extract, to, from, static cell => cell, static direction => direction);

    public static bool Accepts(
        BuildingBeltTargetPortsSpec ports,
        bool extract,
        Vector3Int to,
        Vector3Int from,
        Func<Vector3Int, Vector3Int> transformCell,
        Func<Direction3D, Direction3D> transformDirection)
    {
        var listed = extract ? ports.Outputs : ports.Inputs;
        if (listed.IsDefaultOrEmpty)
        {
            return false;
        }

        foreach (var port in listed)
        {
            var cell = transformCell(port.Coordinates);
            foreach (var direction in port.Directions)
            {
                if (Matches(cell, transformDirection(direction), to, from))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
