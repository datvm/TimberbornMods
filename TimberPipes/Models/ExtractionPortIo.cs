namespace TimberPipes.Models;

public enum ExtractionPortJob
{
    None = 0,
    Fill = 1,
    Extract = 2,
}

public readonly record struct ExtractionPortId(Vector3Int Coordinates, Direction3D Direction);

public readonly record struct ExtractionPortChoice(ExtractionPortId Id, ExtractionPortJob Job, string? GoodId);

public readonly record struct ExtractionPortFace(ExtractionPortId Id, PipePortState State);

public readonly record struct ExtractionOffer(bool Fill, bool Extract);

public readonly record struct ExtractionJobs(bool Fill, bool Extract);

public static class ExtractionPortIo
{
    public static ExtractionOffer Offer(PipePortState pipeState, bool fillConnects, bool extractConnects)
        => new(
            (pipeState & PipePortState.OpenOut) != 0 && fillConnects,
            (pipeState & PipePortState.OpenIn) != 0 && extractConnects);

    public static ExtractionJobs Enabled(ExtractionPortJob job) => job switch
    {
        ExtractionPortJob.Fill => new(true, false),
        ExtractionPortJob.Extract => new(false, true),
        _ => new(false, false),
    };

    public static ExtractionPortChoice Choose(ExtractionPortChoice current, ExtractionPortJob job, string? goodId)
    {
        if (job == ExtractionPortJob.None)
        {
            return current with { Job = ExtractionPortJob.None };
        }

        if (job == ExtractionPortJob.Fill)
        {
            return current with { Job = ExtractionPortJob.Fill };
        }

        var nextGood = goodId is { Length: > 0 } ? goodId : current.GoodId;
        return current with { Job = ExtractionPortJob.Extract, GoodId = nextGood };
    }

    public static bool AllowsFillAndExtractTogether(IReadOnlyList<ExtractionPortChoice> choices)
    {
        var fill = false;
        var extract = false;
        HashSet<ExtractionPortId> ids = [];
        foreach (var choice in choices)
        {
            if (!ids.Add(choice.Id))
            {
                return false;
            }

            var enabled = Enabled(choice.Job);
            if (enabled.Fill && enabled.Extract)
            {
                return false;
            }

            fill |= enabled.Fill;
            extract |= enabled.Extract;
        }

        return fill && extract;
    }

    public static List<ExtractionPortChoice> Migrate(
        IReadOnlyList<ExtractionPortFace> faces,
        bool inletEnabled,
        bool outletEnabled,
        string? outletGoodId)
    {
        List<ExtractionPortChoice> result = [];
        var good = outletGoodId is { Length: > 0 } ? outletGoodId : null;
        foreach (var face in faces)
        {
            var fill = inletEnabled && (face.State & PipePortState.OpenOut) != 0;
            var extract = outletEnabled && (face.State & PipePortState.OpenIn) != 0;
            if (fill && extract)
            {
                continue;
            }

            if (fill)
            {
                result.Add(new(face.Id, ExtractionPortJob.Fill, null));
                continue;
            }

            if (extract)
            {
                result.Add(new(face.Id, ExtractionPortJob.Extract, good));
            }
        }

        return result;
    }

    public static bool OutputLook(bool canFill, bool canExtract, ExtractionPortJob job)
    {
        if (job == ExtractionPortJob.Fill && canFill)
        {
            return true;
        }

        if (job == ExtractionPortJob.Extract && canExtract)
        {
            return false;
        }

        return canFill && !canExtract;
    }

    public static string Encode(ExtractionPortChoice choice)
        => $"{choice.Id.Coordinates.x},{choice.Id.Coordinates.y},{choice.Id.Coordinates.z}|{choice.Id.Direction}|{choice.Job}|{choice.GoodId ?? ""}";

    public static bool TryDecode(string text, out ExtractionPortChoice choice)
    {
        choice = default;
        if (text is not { Length: > 0 })
        {
            return false;
        }

        var parts = text.Split('|');
        if (parts.Length < 4)
        {
            return false;
        }

        var coords = parts[0].Split(',');
        if (coords.Length != 3
            || !int.TryParse(coords[0], out var x)
            || !int.TryParse(coords[1], out var y)
            || !int.TryParse(coords[2], out var z)
            || !Enum.TryParse(parts[1], out Direction3D direction)
            || !Enum.TryParse(parts[2], out ExtractionPortJob job))
        {
            return false;
        }

        var good = parts.Length == 4 ? parts[3] : string.Join("|", parts[3..]);
        choice = new(new(new(x, y, z), direction), job, good.Length > 0 ? good : null);
        return true;
    }

    public static bool TryLocalId(
        Vector3Int localCoordinates,
        Directions3D directions,
        Vector3Int worldCoordinates,
        Direction3D worldDirection,
        Func<Vector3Int, Vector3Int> toWorldCoordinates,
        Func<Direction3D, Direction3D> toWorldDirection,
        out ExtractionPortId id)
    {
        foreach (var direction in directions)
        {
            if (toWorldDirection(direction) != worldDirection)
            {
                continue;
            }

            if (toWorldCoordinates(localCoordinates) != worldCoordinates)
            {
                continue;
            }

            id = new(localCoordinates, direction);
            return true;
        }

        id = default;
        return false;
    }
}
