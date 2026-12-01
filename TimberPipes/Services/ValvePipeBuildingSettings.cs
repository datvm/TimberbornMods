namespace TimberPipes.Services;

public readonly record struct ValvePipePortSetting(int X, int Y, int Z, string Direction, string Job, string? GoodId);

public readonly record struct ValvePipeBuildingSettingModel(
    bool InletEnabled,
    bool OutletEnabled,
    string? OutletGoodId,
    ValvePipePortSetting[]? Ports);

[BindBuildingSettings]
public class ValvePipeBuildingSettings(ILoc t, IGoodService goods)
    : BuildingSettingsBase<ValvePipe, ValvePipeBuildingSettingModel>(t)
{
    public override string DescribeModel(ValvePipeBuildingSettingModel model)
    {
        if (model.Ports is { } ports)
        {
            return Describe(ports);
        }

        var extract = model.OutletEnabled && model.OutletGoodId is { Length: > 0 } id && goods.HasGood(id)
            ? goods.GetGood(id).DisplayName.Value
            : t.TYesNo(model.OutletEnabled);
        return t.T("LV.TPi.BldSet.Desc", t.TYesNo(model.InletEnabled), extract);
    }

    public override bool CanDeserialize(ValvePipe? target)
        => base.CanDeserialize(target) && target!.Extraction;

    protected override bool ApplyModel(ValvePipeBuildingSettingModel model, ValvePipe target)
    {
        if (target.Extraction is not { } extraction)
        {
            return false;
        }

        if (model.Ports is { } ports)
        {
            List<ExtractionPortChoice> choices = [];
            foreach (var port in ports)
            {
                if (!Enum.TryParse(port.Direction, out Direction3D direction)
                    || !Enum.TryParse(port.Job, out ExtractionPortJob job))
                {
                    continue;
                }

                var good = port.GoodId is { Length: > 0 } ? port.GoodId : null;
                choices.Add(new(new(new(port.X, port.Y, port.Z), direction), job, good));
            }

            extraction.CopySettings(choices);
            return true;
        }

        extraction.CopySettings(ExtractionPortIo.Migrate(
            extraction.LocalFaces(),
            model.InletEnabled,
            model.OutletEnabled,
            model.OutletGoodId));
        return true;
    }

    protected override ValvePipeBuildingSettingModel GetModel(ValvePipe duplicable)
    {
        if (duplicable.Extraction is not { } extraction)
        {
            return new(false, false, null, []);
        }

        var fill = false;
        var extract = false;
        string? goodId = null;
        List<ValvePipePortSetting> ports = [];
        foreach (var choice in extraction.CopyOfChoices())
        {
            if (choice.Job == ExtractionPortJob.None && choice.GoodId is null)
            {
                continue;
            }

            fill |= ExtractionPortIo.HasFill(choice.Job);
            if (ExtractionPortIo.HasExtract(choice.Job))
            {
                extract = true;
                goodId ??= choice.GoodId;
            }

            ports.Add(new(
                choice.Id.Coordinates.x,
                choice.Id.Coordinates.y,
                choice.Id.Coordinates.z,
                choice.Id.Direction.ToString(),
                choice.Job.ToString(),
                choice.GoodId));
        }

        return new(fill, extract, goodId, [.. ports]);
    }

    string Describe(ValvePipePortSetting[] ports)
    {
        var fill = false;
        var extract = false;
        string? goodId = null;
        var mixedGoods = false;
        foreach (var port in ports)
        {
            if (!Enum.TryParse(port.Job, out ExtractionPortJob job))
            {
                continue;
            }

            if (ExtractionPortIo.HasFill(job))
            {
                fill = true;
            }

            if (!ExtractionPortIo.HasExtract(job))
            {
                continue;
            }

            extract = true;
            if (port.GoodId is not { Length: > 0 } id)
            {
                continue;
            }

            if (goodId is null)
            {
                goodId = id;
                continue;
            }

            if (goodId != id)
            {
                mixedGoods = true;
            }
        }

        var extractText = extract && !mixedGoods && goodId is not null && goods.HasGood(goodId)
            ? goods.GetGood(goodId).DisplayName.Value
            : t.TYesNo(extract);
        return t.T("LV.TPi.BldSet.Desc", t.TYesNo(fill), extractText);
    }
}
