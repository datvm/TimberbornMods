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
        BindAll(extraction);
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
            row.Root = faces.AddChild();
            if (i > 0)
            {
                row.Root.SetMargin(top: 8);
                row.Root.style.borderTopWidth = 1;
                row.Root.style.borderTopColor = new Color(0.75f, 0.7f, 0.55f, 0.35f);
                row.Root.style.paddingTop = 8;
            }

            row.Building = row.Root.AddGameLabel().SetMarginBottom(2);
            var captured = row;
            if (face.CanFill)
            {
                row.Fill = row.Root.AddGamePanelToggle(t.T("LV.TPi.ValveInlet"), on => OnFill(captured, on));
            }

            if (face.CanExtract)
            {
                var line = row.Root.AddChild().SetAsRow().AlignItems();
                row.Extract = line.AddGamePanelToggle(t.T("LV.TPi.ValveOutlet"), on => OnExtract(captured, on))
                    .SetFlexShrink(0)
                    .SetMarginRight(5);
                row.Good = line.AddDropdown().SetFlexGrow().SetMinSize(120, null);
                row.Good.Initialize(veInit);
                row.Good.ToggleDisplayStyle(false);
                row.Goods = new(goods);
                row.Goods.Changed += goodId => OnGood(captured, goodId);
            }

            rows.Add(row);
        }
    }

    void BindAll(ExtractionPipe extraction)
    {
        List<FaceJobOffer> offers = [];
        List<ExtractionPortChoice> choices = [];
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            extraction.NormalizeStored(row.Id, row.CanFill, row.CanExtract);
            offers.Add(new(row.Id, row.CanFill, row.CanExtract));
            choices.Add(new(row.Id, extraction.Job(row.Id), extraction.GoodId(row.Id)));
        }

        var views = ExtractionPortIo.Views(offers, choices);
        for (var i = 0; i < rows.Count; i++)
        {
            Persist(extraction, rows[i], views[i]);
            Bind(rows[i], views[i], extraction);
        }
    }

    void Persist(ExtractionPipe extraction, FaceRow row, FaceJobView view)
    {
        var legal = ExtractionPortIo.LegalJob(extraction.Job(row.Id), row.CanFill, row.CanExtract);
        if (ExtractionPortIo.HasFill(legal) != view.FillOn)
        {
            extraction.SetFill(row.Id, view.FillOn);
        }

        legal = ExtractionPortIo.LegalJob(extraction.Job(row.Id), row.CanFill, row.CanExtract);
        if (ExtractionPortIo.HasExtract(legal) == view.ExtractOn)
        {
            return;
        }

        var good = view.ExtractOn
            ? ExtractionPortIo.ShownGood(extraction.GoodId(row.Id), SortedGoods(extraction, row.Id))
            : extraction.GoodId(row.Id);
        extraction.SetExtract(row.Id, view.ExtractOn, good);
    }

    void Bind(FaceRow row, FaceJobView view, ExtractionPipe extraction)
    {
        row.Building.text = BuildingName(extraction, row.Id);
        if (row.Fill is not null)
        {
            row.Fill.SetEnabled(view.FillEnabled);
            row.Fill.SetValueWithoutNotify(view.FillOn);
        }

        if (row.Extract is not null)
        {
            row.Extract.SetEnabled(view.ExtractEnabled);
            row.Extract.SetValueWithoutNotify(view.ExtractOn);
        }

        List<string> ids = [];
        string? display = null;
        if (view.ExtractOn)
        {
            ids = SortedGoods(extraction, row.Id);
            display = ExtractionPortIo.ShownGood(extraction.GoodId(row.Id), ids);
            if (display is not null && display != extraction.GoodId(row.Id))
            {
                extraction.SetGood(row.Id, display);
            }
        }

        BindGoods(row, view.ExtractOn, ids, display);
    }

    void OnFill(FaceRow row, bool on)
    {
        if (refreshing || component is not { } extraction)
        {
            return;
        }

        extraction.SetFill(row.Id, on);
        refreshing = true;
        BindAll(extraction);
        refreshing = false;
    }

    void OnExtract(FaceRow row, bool on)
    {
        if (refreshing || component is not { } extraction)
        {
            return;
        }

        var good = extraction.GoodId(row.Id);
        if (on)
        {
            good = ExtractionPortIo.ShownGood(good, SortedGoods(extraction, row.Id));
        }

        extraction.SetExtract(row.Id, on, good);
        refreshing = true;
        BindAll(extraction);
        refreshing = false;
    }

    void OnGood(FaceRow row, string goodId)
    {
        if (refreshing || component is not { } extraction)
        {
            return;
        }

        if (!goods.HasGood(goodId))
        {
            return;
        }

        if (!ExtractionPortIo.HasExtract(ExtractionPortIo.LegalJob(extraction.Job(row.Id), row.CanFill, row.CanExtract)))
        {
            return;
        }

        extraction.SetGood(row.Id, goodId);
    }

    void BindGoods(FaceRow row, bool extractOn, List<string> ids, string? good)
    {
        if (row.Goods is null || row.Good is null)
        {
            return;
        }

        if (!extractOn || good is not { Length: > 0 } displayId || !ids.Contains(displayId) || !IsLiquid(displayId))
        {
            row.Good.ToggleDisplayStyle(false);
            return;
        }

        row.Good.ToggleDisplayStyle(true);
        row.Goods.SelectedId = displayId;
        if (!row.Goods.Ids.SequenceEqual(ids))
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
        List<string> ids = [];
        foreach (var goodId in extraction.GoodIds(id))
        {
            if (IsLiquid(goodId))
            {
                ids.Add(goodId);
            }
        }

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

    bool IsLiquid(string? goodId)
        => goodId is { Length: > 0 }
            && goods.HasGood(goodId)
            && goods.GetGood(goodId).GoodType == PipeFluids.LiquidGoodType;

    sealed class FaceRow(ExtractionPortId id, bool canFill, bool canExtract)
    {
        public ExtractionPortId Id { get; } = id;
        public bool CanFill { get; } = canFill;
        public bool CanExtract { get; } = canExtract;
        public VisualElement Root { get; set; } = null!;
        public Label Building { get; set; } = null!;
        public Toggle? Fill { get; set; }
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
        if (!IsLiquid(value))
        {
            return "";
        }

        return goods.GetGood(value).DisplayName.Value;
    }

    public Sprite GetIcon(string value)
    {
        if (!IsLiquid(value))
        {
            return null!;
        }

        return goods.GetGood(value).Icon.Asset;
    }

    bool IsLiquid(string value)
        => value is { Length: > 0 }
            && goods.HasGood(value)
            && goods.GetGood(value).GoodType == PipeFluids.LiquidGoodType;

    public ImmutableArray<string> GetItemClasses(string value) => [];
}
