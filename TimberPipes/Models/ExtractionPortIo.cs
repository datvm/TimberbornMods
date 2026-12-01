namespace TimberPipes.Models;

[Flags]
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

public readonly record struct FaceJobOffer(ExtractionPortId Id, bool CanFill, bool CanExtract);

public readonly record struct FaceJobView(
    bool ShowFill,
    bool ShowExtract,
    bool FillOn,
    bool ExtractOn,
    bool FillEnabled,
    bool ExtractEnabled);

public static class ExtractionPortIo
{
    public static bool HasFill(ExtractionPortJob job) => (job & ExtractionPortJob.Fill) != 0;

    public static bool HasExtract(ExtractionPortJob job) => (job & ExtractionPortJob.Extract) != 0;

    public static ExtractionOffer Offer(PipePortState pipeState, bool fillConnects, bool extractConnects)
        => new(
            (pipeState & PipePortState.OpenOut) != 0 && fillConnects,
            (pipeState & PipePortState.OpenIn) != 0 && extractConnects);

    public static ExtractionJobs Enabled(ExtractionPortJob job)
        => new(HasFill(job), HasExtract(job));

    public static ExtractionPortChoice Choose(ExtractionPortChoice current, ExtractionPortJob job, string? goodId)
    {
        if (job == ExtractionPortJob.None || (HasFill(job) && HasExtract(job)))
        {
            return current with { Job = ExtractionPortJob.None };
        }

        var good = current.GoodId;
        if (HasExtract(job))
        {
            good = goodId is { Length: > 0 } ? goodId : current.GoodId;
        }

        return current with { Job = job, GoodId = good };
    }

    public static ExtractionPortChoice WithFill(ExtractionPortChoice current, bool fill)
    {
        if (fill)
        {
            return current with { Job = ExtractionPortJob.Fill };
        }

        return current with { Job = current.Job & ~ExtractionPortJob.Fill };
    }

    public static ExtractionPortChoice WithExtract(ExtractionPortChoice current, bool extract, string? goodId)
    {
        if (!extract)
        {
            return current with { Job = current.Job & ~ExtractionPortJob.Extract };
        }

        var good = current.GoodId;
        if (goodId is { Length: > 0 })
        {
            good = goodId;
        }

        return current with { Job = ExtractionPortJob.Extract, GoodId = good };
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

    public static ExtractionPortJob SingleJob(bool fill, bool extract, bool canFill, bool canExtract)
    {
        var fillOn = fill && canFill;
        var extractOn = extract && canExtract;
        if (fillOn && extractOn)
        {
            return ExtractionPortJob.None;
        }

        if (fillOn)
        {
            return ExtractionPortJob.Fill;
        }

        if (extractOn)
        {
            return ExtractionPortJob.Extract;
        }

        return ExtractionPortJob.None;
    }

    public static ExtractionPortJob LegalJob(ExtractionPortJob job, bool canFill, bool canExtract)
        => SingleJob(HasFill(job), HasExtract(job), canFill, canExtract);

    public static List<FaceJobView> Views(
        IReadOnlyList<FaceJobOffer> offers,
        IReadOnlyList<ExtractionPortChoice> choices)
    {
        Dictionary<ExtractionPortId, ExtractionPortJob> jobs = [];
        foreach (var choice in choices)
        {
            jobs[choice.Id] = choice.Job;
        }

        var fillOwner = -1;
        var extractOwner = -1;
        for (var i = 0; i < offers.Count; i++)
        {
            var offer = offers[i];
            jobs.TryGetValue(offer.Id, out var job);
            var legal = LegalJob(job, offer.CanFill, offer.CanExtract);
            if (fillOwner < 0 && HasFill(legal))
            {
                fillOwner = i;
            }

            if (extractOwner < 0 && HasExtract(legal))
            {
                extractOwner = i;
            }
        }

        List<FaceJobView> views = [];
        for (var i = 0; i < offers.Count; i++)
        {
            var offer = offers[i];
            views.Add(new(
                offer.CanFill,
                offer.CanExtract,
                i == fillOwner,
                i == extractOwner,
                offer.CanFill && (fillOwner < 0 || fillOwner == i),
                offer.CanExtract && (extractOwner < 0 || extractOwner == i)));
        }

        return views;
    }

    public static string? ShownGood(string? stored, IReadOnlyList<string> available)
    {
        if (stored is { Length: > 0 })
        {
            for (var i = 0; i < available.Count; i++)
            {
                if (available[i] == stored)
                {
                    return stored;
                }
            }
        }

        return available.Count > 0 ? available[0] : null;
    }

    public static List<ExtractionPortChoice> Collapse(IReadOnlyList<ExtractionPortChoice> choices)
        => Collapse(choices, null);

    public static List<ExtractionPortChoice> Collapse(
        IReadOnlyList<ExtractionPortChoice> choices,
        IReadOnlyList<FaceJobOffer>? faces)
    {
        List<ExtractionPortId> order = [];
        Dictionary<ExtractionPortId, ExtractionPortChoice> merged = [];
        foreach (var choice in choices)
        {
            if (choice.Job == ExtractionPortJob.None && choice.GoodId is null)
            {
                continue;
            }

            if (!merged.TryGetValue(choice.Id, out var existing))
            {
                order.Add(choice.Id);
                merged[choice.Id] = choice;
                continue;
            }

            var good = choice.GoodId is { Length: > 0 } ? choice.GoodId : existing.GoodId;
            merged[choice.Id] = existing with { Job = existing.Job | choice.Job, GoodId = good };
        }

        foreach (var id in order)
        {
            var choice = merged[id];
            merged[id] = choice with { Job = ResolveSavedJob(choice.Job, faces, id) };
        }

        var fillTaken = false;
        var extractTaken = false;
        List<ExtractionPortChoice> result = [];
        foreach (var id in order)
        {
            var choice = merged[id];
            if (HasFill(choice.Job) && HasExtract(choice.Job))
            {
                result.Add(choice);
                continue;
            }

            var fill = HasFill(choice.Job) && !fillTaken;
            var extract = HasExtract(choice.Job) && !extractTaken;
            if (fill)
            {
                fillTaken = true;
            }

            if (extract)
            {
                extractTaken = true;
            }

            var job = ExtractionPortJob.None;
            if (fill)
            {
                job |= ExtractionPortJob.Fill;
            }

            if (extract)
            {
                job |= ExtractionPortJob.Extract;
            }

            if (job == ExtractionPortJob.None && choice.GoodId is null)
            {
                continue;
            }

            result.Add(choice with { Job = job });
        }

        return result;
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
            var job = SingleJob(
                inletEnabled,
                outletEnabled,
                (face.State & PipePortState.OpenOut) != 0,
                (face.State & PipePortState.OpenIn) != 0);
            if (job == ExtractionPortJob.None)
            {
                continue;
            }

            result.Add(new(face.Id, job, HasExtract(job) ? good : null));
        }

        return Collapse(result);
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

    static ExtractionPortJob ResolveSavedJob(
        ExtractionPortJob job,
        IReadOnlyList<FaceJobOffer>? faces,
        ExtractionPortId id)
    {
        if (!HasFill(job) || !HasExtract(job))
        {
            return job;
        }

        if (faces is not null)
        {
            for (var i = 0; i < faces.Count; i++)
            {
                if (faces[i].Id != id)
                {
                    continue;
                }

                if (faces[i].CanFill && faces[i].CanExtract)
                {
                    return job;
                }

                return SingleJob(true, true, faces[i].CanFill, faces[i].CanExtract);
            }
        }

        return ExtractionPortJob.None;
    }
}
