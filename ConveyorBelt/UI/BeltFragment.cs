namespace ConveyorBelt.UI;

[BindFragment]
public class BeltFragment(
    IContainer container,
    ILoc t,
    IGoodService goods,
    BeltGoodService beltGoods,
    GoodDescriber describer,
    NamedIconProvider icons
) : BaseEntityPanelFragment<BeltInventory>
{
    public const int IconSize = 30;
    public const int Padding = 5;

    readonly List<BeltItemElement> slots = [];
    readonly List<GoodSpec> carryable = [];
    readonly List<GoodSpec> selectedGoods = [];
    readonly List<string> shownIds = [];

    Toggle warn = null!;
    NineSliceButton eject = null!;
    VisualElement goodsBar = null!;
    VisualElement filterBlock = null!;
    VisualElement filterSummary = null!;
    bool refreshing;
    bool summaryMatches;

    protected override void InitializePanel()
    {
        carryable.AddRange(beltGoods.CarryableGoods());
        carryable.Sort((a, b) => string.Compare(
            a.DisplayName.Value,
            b.DisplayName.Value,
            StringComparison.CurrentCultureIgnoreCase));

        goodsBar = panel.AddChild().SetMarginBottom(10);
        var bar = goodsBar.style;
        bar.height = IconSize + Padding * 2;
        bar.backgroundColor = TimberUiUtils.WarningColor;

        eject = panel.AddGameButtonPadded(t.T("LV.CBlt.Eject"), OnEject, stretched: true).SetMarginBottom(10);
        warn = panel.AddGamePanelToggle(t.T("LV.CBlt.WarnStuck"), OnWarn);

        filterBlock = panel.AddChild().SetMargin(top: 10).SetDisplay(false);
        filterSummary = filterBlock.AddChild()
            .SetAsRow()
            .SetWrap()
            .AlignItems()
            .SetMarginBottom(5)
            .SetWidthPercent(100);
        filterSummary.style.whiteSpace = WhiteSpace.Normal;
        filterSummary.style.alignContent = Align.FlexStart;
        filterBlock.AddGameButtonPadded(t.T("LV.CBlt.ExtractEdit"), OpenFilter, stretched: true);
    }

    public override void ShowFragment(BaseComponent entity)
    {
        base.ShowFragment(entity);
        Refresh();
    }

    public override void UpdateFragment() => Refresh();

    void Refresh()
    {
        if (component is not BeltInventory inventory)
        {
            RefreshFilter();
            return;
        }

        refreshing = true;
        warn.SetValueWithoutNotify(inventory.WarnWhenStuck);
        refreshing = false;

        var items = inventory.Items;
        eject.SetEnabled(items.Count > 0);
        EnsureSlots(items.Count);
        var width = goodsBar.resolvedStyle.width - IconSize - Padding * 2;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var slot = slots[i];
            slot.SetDisplay(true);
            slot.Icon = goods.GetGood(item.Id).Icon.Asset;
            slot.Progress = Padding + Mathf.Lerp(0f, width, item.Position);
            slot.IsStuck = inventory.IsStuck && i == 0;
        }

        RefreshFilter();
    }

    void EnsureSlots(int count)
    {
        if (slots.Count < count)
        {
            var stuckIcon = icons.GetOrLoad("error-icon", "UI/Images/Core/error-icon");
            for (var i = slots.Count; i < count; i++)
            {
                var slot = new BeltItemElement(stuckIcon);
                goodsBar.Add(slot);
                slots.Add(slot);
            }
        }

        for (var i = count; i < slots.Count; i++)
        {
            slots[i].SetDisplay(false);
        }
    }

    void RefreshFilter()
    {
        if (component is not BeltInventory inventory
            || inventory.GetComponent<ConveyorBeltExtractFilter>() is not { } filter
            || !filter.FacesExtractable())
        {
            filterBlock.SetDisplay(false);
            summaryMatches = false;
            return;
        }

        filterBlock.SetDisplay(true);
        CollectSelected(filter);
        if (summaryMatches && SameShown())
        {
            return;
        }

        shownIds.Clear();
        foreach (var good in selectedGoods)
        {
            shownIds.Add(good.Id);
        }

        summaryMatches = true;
        RebuildSummary();
    }

    void CollectSelected(ConveyorBeltExtractFilter filter)
    {
        selectedGoods.Clear();
        foreach (var good in carryable)
        {
            if (filter.IsChecked(good.Id))
            {
                selectedGoods.Add(good);
            }
        }
    }

    bool SameShown()
    {
        if (shownIds.Count != selectedGoods.Count)
        {
            return false;
        }

        for (var i = 0; i < shownIds.Count; i++)
        {
            if (shownIds[i] != selectedGoods[i].Id)
            {
                return false;
            }
        }

        return true;
    }

    void RebuildSummary()
    {
        filterSummary.Clear();
        if (selectedGoods.Count == 0)
        {
            Wrap(filterSummary.AddGameLabel(t.T("LV.CBlt.ExtractPrefix") + " " + t.T("LV.CBlt.None")));
            return;
        }

        Wrap(filterSummary.AddGameLabel(t.T("LV.CBlt.ExtractPrefix")).SetMarginRight(4).SetFlexShrink(0));
        for (var i = 0; i < selectedGoods.Count; i++)
        {
            var good = selectedGoods[i];
            var chip = filterSummary.AddChild().SetAsRow().AlignItems().SetFlexShrink(0);
            chip.style.maxWidth = Length.Percent(100);
            chip.style.marginRight = 6;
            chip.style.marginBottom = 2;
            chip.AddImage(describer.GetIcon(good.Id)).SetSize(22).SetMarginRight(3).SetFlexShrink(0);
            var text = good.DisplayName.Value;
            if (i < selectedGoods.Count - 1)
            {
                text += ", ";
            }

            Wrap(chip.AddGameLabel(text)).SetFlexShrink();
        }
    }

    static Label Wrap(Label label)
    {
        label.style.whiteSpace = WhiteSpace.Normal;
        label.style.textOverflow = TextOverflow.Clip;
        label.style.overflow = Overflow.Visible;
        return label;
    }

    void OpenFilter()
    {
        if (component is not BeltInventory inventory)
        {
            return;
        }

        if (inventory.GetComponent<ConveyorBeltExtractFilter>() is not { } filter)
        {
            return;
        }

        container.GetInstance<ExtractFilterDialog>().Show(filter, RefreshFilter);
    }

    void OnEject()
    {
        if (component is not BeltInventory inventory)
        {
            return;
        }

        inventory.Eject();
    }

    void OnWarn(bool value)
    {
        if (refreshing || component is not BeltInventory inventory)
        {
            return;
        }

        inventory.WarnWhenStuck = value;
    }
}
