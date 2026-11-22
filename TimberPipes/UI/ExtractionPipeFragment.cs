namespace TimberPipes.UI;

[BindFragment]
public class ExtractionPipeFragment(
    ILoc t,
    IGoodService goods,
    VisualElementInitializer veInit,
    DropdownItemsSetter dropdownItemsSetter
) : BaseEntityPanelFragment<ExtractionPipe>
{
    readonly List<FaceRow> rows = [];

    VisualElement faces = null!;
    bool refreshing;
    string shown = "";

    protected override void InitializePanel()
    {
        faces = panel.AddChild();
    }

    public override void ShowFragment(BaseComponent entity)
    {
        base.ShowFragment(entity);
        if (!component)
        {
            ClearFragment();
            return;
        }

        Refresh();
    }

    public override void ClearFragment()
    {
        shown = "";
        rows.Clear();
        faces?.Clear();
        base.ClearFragment();
    }

    public override void UpdateFragment()
    {
        if (!component)
        {
            return;
        }

        Refresh();
    }

    void Refresh()
    {
        if (component is not { } extraction)
        {
            panel.Visible = false;
            return;
        }

        var connected = extraction.BuildingFaces();
        if (connected.Count == 0)
        {
            panel.Visible = false;
            return;
        }

        panel.Visible = true;
        var signature = Signature(connected);
        if (signature != shown)
        {
            Rebuild(connected);
            shown = signature;
        }

        refreshing = true;
        for (var i = 0; i < rows.Count; i++)
        {
            Bind(rows[i], extraction);
        }

        refreshing = false;
    }

    void Rebuild(IReadOnlyList<PipeBuildingFace> connected)
    {
        faces.Clear();
        rows.Clear();
        for (var i = 0; i < connected.Count; i++)
        {
            var face = connected[i];
            var row = new FaceRow(face.Id, face.CanFill, face.CanExtract);
            row.Root = faces.AddChild().SetMarginBottom();
            row.Building = row.Root.AddGameLabel().SetMarginBottom(5);
            if (face.CanFill)
            {
                row.Fill = row.Root.AddGamePanelToggle(t.T("LV.TPi.ValveInlet"), enabled => OnFill(row, enabled))
                    .SetMarginBottom(5);
            }

            if (face.CanExtract)
            {
                row.ExtractRow = row.Root.AddRow().AlignItems().SetMarginBottom(5);
                row.Extract = row.ExtractRow.AddGamePanelToggle(t.T("LV.TPi.ValveOutlet"), enabled => OnExtract(row, enabled))
                    .SetFlexShrink(0)
                    .SetMarginRight(5);
                row.Good = row.ExtractRow.AddDropdown().SetFlexGrow();
                row.Good.Initialize(veInit);
                row.Goods = new(goods);
                var captured = row;
                row.Goods.Changed += goodId => OnGood(captured, goodId);
            }

            rows.Add(row);
        }
    }

    void Bind(FaceRow row, ExtractionPipe extraction)
    {
        var name = BuildingName(extraction, row.Id);
        var job = extraction.Job(row.Id);
        if (row.CanFill && row.CanExtract)
        {
            row.Building.text = name;
            row.Building.ToggleDisplayStyle(true);
        }
        else if (row.CanExtract)
        {
            row.Building.text = string.Format(t.T("LV.TPi.ValveOutletBuilding"), name);
            row.Building.ToggleDisplayStyle(true);
        }
        else
        {
            row.Building.ToggleDisplayStyle(false);
        }

        if (row.Fill is not null)
        {
            row.Fill.text = row.CanExtract
                ? t.T("LV.TPi.ValveInlet")
                : string.Format(t.T("LV.TPi.ValveInletBuilding"), name);
            row.Fill.SetValueWithoutNotify(job == ExtractionPortJob.Fill);
        }

        if (row.Extract is not null)
        {
            row.Extract.SetValueWithoutNotify(job == ExtractionPortJob.Extract);
            BindGoods(row, extraction);
        }
    }

    void OnFill(FaceRow row, bool enabled)
    {
        if (refreshing || component is not { } extraction)
        {
            return;
        }

        var job = enabled ? ExtractionPortJob.Fill : ExtractionPortJob.None;
        if (!enabled && extraction.Job(row.Id) != ExtractionPortJob.Fill)
        {
            return;
        }

        extraction.SetChoice(row.Id, job, extraction.GoodId(row.Id));
        refreshing = true;
        Bind(row, extraction);
        refreshing = false;
    }

    void OnExtract(FaceRow row, bool enabled)
    {
        if (refreshing || component is not { } extraction)
        {
            return;
        }

        if (!enabled && extraction.Job(row.Id) != ExtractionPortJob.Extract)
        {
            return;
        }

        var goodId = extraction.GoodId(row.Id);
        if (enabled)
        {
            goodId = ValvePipeIo.DefaultExtractGood(goodId, SortedGoods(extraction, row.Id));
        }

        extraction.SetChoice(row.Id, enabled ? ExtractionPortJob.Extract : ExtractionPortJob.None, goodId);
        refreshing = true;
        Bind(row, extraction);
        refreshing = false;
    }

    void OnGood(FaceRow row, string goodId)
    {
        if (refreshing || component is not { } extraction)
        {
            return;
        }

        extraction.SetChoice(
            row.Id,
            extraction.Job(row.Id) == ExtractionPortJob.None ? ExtractionPortJob.Extract : extraction.Job(row.Id),
            goodId is { Length: > 0 } ? goodId : null);
    }

    void BindGoods(FaceRow row, ExtractionPipe extraction)
    {
        if (row.Goods is null || row.Good is null || row.ExtractRow is null)
        {
            return;
        }

        var show = extraction.Job(row.Id) == ExtractionPortJob.Extract;
        row.ExtractRow.ToggleDisplayStyle(row.CanExtract);
        row.Good.ToggleDisplayStyle(show);
        if (!show)
        {
            return;
        }

        var ids = SortedGoods(extraction, row.Id);
        var display = extraction.GoodId(row.Id) is { Length: > 0 } id
            ? id
            : ids.Count > 0 ? ids[0] : "";
        if (ids.Count == 0)
        {
            if (row.Goods.Ids.Count > 0)
            {
                row.Goods.Ids.Clear();
                row.Goods.SelectedId = "";
                row.Good.ClearItems();
            }

            return;
        }

        var itemsChanged = !row.Goods.Ids.SequenceEqual(ids);
        row.Goods.SelectedId = display;
        if (itemsChanged)
        {
            row.Goods.Ids.Clear();
            row.Goods.Ids.AddRange(ids);
            dropdownItemsSetter.SetItems(row.Good, row.Goods);
        }
        else
        {
            row.Good.UpdateSelectedValue();
        }
    }

    List<string> SortedGoods(ExtractionPipe extraction, ExtractionPortId id)
    {
        List<string> ids = [.. extraction.GoodIds(id)];
        ids.Sort((a, b) => goods.GetGood(a).GoodOrder.CompareTo(goods.GetGood(b).GoodOrder));
        return ids;
    }

    string BuildingName(ExtractionPipe extraction, ExtractionPortId id)
    {
        var connected = extraction.BuildingFaces();
        for (var i = 0; i < connected.Count; i++)
        {
            if (connected[i].Id != id)
            {
                continue;
            }

            var target = connected[i].Fill?.Target ?? connected[i].Extract?.Target;
            if (target is not null)
            {
                return target.BlockObject.GetLabeledName(t);
            }
        }

        return "";
    }

    static string Signature(IReadOnlyList<PipeBuildingFace> connected)
    {
        var parts = new string[connected.Count];
        for (var i = 0; i < connected.Count; i++)
        {
            var face = connected[i];
            var target = face.Fill?.Target ?? face.Extract?.Target;
            parts[i] = $"{face.Id.Coordinates.x},{face.Id.Coordinates.y},{face.Id.Coordinates.z},{face.Id.Direction},{face.CanFill},{face.CanExtract},{target?.GetHashCode() ?? 0}";
        }

        return string.Join(";", parts);
    }

    sealed class FaceRow(ExtractionPortId id, bool canFill, bool canExtract)
    {
        public ExtractionPortId Id { get; } = id;
        public bool CanFill { get; } = canFill;
        public bool CanExtract { get; } = canExtract;
        public VisualElement Root { get; set; } = null!;
        public Label Building { get; set; } = null!;
        public Toggle? Fill { get; set; }
        public VisualElement? ExtractRow { get; set; }
        public Toggle? Extract { get; set; }
        public Dropdown? Good { get; set; }
        public ValveGoodDropdownProvider? Goods { get; set; }
    }
}

class ValveGoodDropdownProvider(IGoodService goods) : IExtendedDropdownProvider
{
    public List<string> Ids { get; } = [];
    public string SelectedId { get; set; } = "";
    public event Action<string>? Changed;

    public IReadOnlyList<string> Items => Ids;

    public string GetValue() => SelectedId;

    public void SetValue(string value)
    {
        if (SelectedId == value)
        {
            return;
        }

        SelectedId = value;
        Changed?.Invoke(value);
    }

    public string FormatDisplayText(string value, bool selected)
    {
        if (goods.HasGood(value))
        {
            return goods.GetGood(value).DisplayName.Value;
        }

        return value;
    }

    public Sprite GetIcon(string value)
    {
        if (goods.HasGood(value))
        {
            return goods.GetGood(value).Icon.Asset;
        }

        return null!;
    }

    public ImmutableArray<string> GetItemClasses(string value) => [];
}
