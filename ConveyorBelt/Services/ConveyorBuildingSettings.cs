using ModdableTimberborn.BuildingSettings;
using ModdableTimberborn.BuildingSettings.BuiltInSettings;

namespace ConveyorBelt.Services;

public readonly record struct ExtractFilterSettingsModel(string[] Goods);

[BindBuildingSettings]
public class ExtractFilterBuildingSettings(ILoc t, IGoodService goods)
    : BuildingSettingsBase<ConveyorBeltExtractFilter, ExtractFilterSettingsModel>(t)
{
    public override string DescribeModel(ExtractFilterSettingsModel model)
    {
        if (model.Goods is not { Length: > 0 })
        {
            return t.T("LV.CBlt.Any");
        }

        List<string> names = [];
        foreach (var id in model.Goods)
        {
            if (!goods.HasGood(id))
            {
                continue;
            }

            names.Add(goods.GetGood(id).DisplayName.Value);
        }

        if (names.Count == 0)
        {
            return t.T("LV.CBlt.Any");
        }

        return string.Join(", ", names);
    }

    protected override bool ApplyModel(ExtractFilterSettingsModel model, ConveyorBeltExtractFilter target)
    {
        target.CopySelection(model.Goods);
        return true;
    }

    protected override ExtractFilterSettingsModel GetModel(ConveyorBeltExtractFilter duplicable)
        => new([.. duplicable.SelectedGoods]);
}

[BindBuildingSettings]
public class BeltInventoryBuildingSettings(ILoc t) : BuildingSettingsBase<BeltInventory, BoolSettingModel>(t)
{
    public override string DescribeModel(BoolSettingModel model) => t.TYesNo(model);

    protected override bool ApplyModel(BoolSettingModel model, BeltInventory target)
    {
        target.WarnWhenStuck = model;
        return true;
    }

    protected override BoolSettingModel GetModel(BeltInventory duplicable) => duplicable.WarnWhenStuck;
}

public readonly record struct SmartSplitterSettingsModel(int Cursor, string[] Ports);

[BindBuildingSettings]
public class SmartSplitterBuildingSettings(ILoc t, IGoodService goods)
    : BuildingSettingsBase<SmartSplitter, SmartSplitterSettingsModel>(t)
{
    static readonly int[] DescriptionOrder = [2, 1, 0];

    public override string DescribeModel(SmartSplitterSettingsModel model)
    {
        var ports = model.Ports ?? [];
        List<string> parts = [];
        foreach (var index in DescriptionOrder)
        {
            if (index >= ports.Length)
            {
                continue;
            }

            parts.Add($"{PortName(index)}: {DescribePort(ports[index])}");
        }

        if (parts.Count == 0)
        {
            return t.T("LV.CBlt.Any");
        }

        return string.Join(", ", parts);
    }

    protected override bool ApplyModel(SmartSplitterSettingsModel model, SmartSplitter target)
    {
        target.CopySettings(model.Cursor, model.Ports ?? []);
        return true;
    }

    protected override SmartSplitterSettingsModel GetModel(SmartSplitter duplicable)
    {
        List<string> ports = [];
        foreach (var port in duplicable.SplitPorts)
        {
            ports.Add(port.Serialize());
        }

        return new(duplicable.Cursor, [.. ports]);
    }

    string PortName(int index) => index switch
    {
        0 => t.T("LV.CBlt.Right"),
        1 => t.T("LV.CBlt.Center"),
        2 => t.T("LV.CBlt.Left"),
        _ => (index + 1).ToString(),
    };

    string DescribePort(string text)
    {
        var port = SmartSplitPort.Deserialize(text).DropMissing(goods.HasGood);
        if (port.Mode == SmartSplitMode.Good && port.GoodId is { } id && goods.HasGood(id))
        {
            return goods.GetGood(id).DisplayName.Value;
        }

        return port.Mode switch
        {
            SmartSplitMode.None => t.T("LV.CBlt.None"),
            SmartSplitMode.Overflow => t.T("LV.CBlt.Overflow"),
            _ => t.T("LV.CBlt.Any"),
        };
    }
}
