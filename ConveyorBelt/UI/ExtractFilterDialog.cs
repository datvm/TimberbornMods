namespace ConveyorBelt.UI;

[BindTransient]
public class ExtractFilterDialog(
    PanelStack panelStack,
    VisualElementInitializer veInit,
    BeltGoodService goods,
    GoodDescriber describer,
    ILoc t
) : DialogBoxElement
{
    readonly List<GoodSpec> carryable = [];

    ConveyorBeltExtractFilter filter = null!;
    Action changed = null!;
    VisualElement selectedList = null!;
    VisualElement availableList = null!;
    string query = "";

    public void Show(ConveyorBeltExtractFilter target, Action onChanged)
    {
        filter = target;
        changed = onChanged;
        query = "";
        carryable.Clear();
        carryable.AddRange(goods.CarryableGoods());
        SortByName(carryable);
        Build();
        RefreshLists();
        base.Show(veInit, panelStack, cancel: onChanged);
    }

    void Build()
    {
        SetTitle(t.T("LV.CBlt.ExtractTitle"));
        AddCloseButton();
        SetDialogSize(width: 480, height: 600);

        var hint = Content.AddGameLabel(t.T("LV.CBlt.ExtractHint")).SetMarginBottom(8).SetFlexShrink(0);
        hint.style.whiteSpace = WhiteSpace.Normal;

        var search = Content.AddTextField(changeCallback: OnQuery).SetMarginBottom(8).SetFlexShrink(0);
        search.textEdition.placeholder = t.T("LV.CBlt.ExtractSearch");
        search.textEdition.hidePlaceholderOnFocus = false;

        var selectedHeader = Content.AddRow().AlignItems().SetMarginBottom(5).SetFlexShrink(0);
        selectedHeader.AddGameLabel(t.T("LV.CBlt.ExtractSelected")).SetFlexGrow();
        selectedHeader.AddGameButtonPadded(t.T("LV.CBlt.ExtractClear"), ClearSelection, paddingY: 2).SetFlexShrink(0);
        var selectedScroll = Content.AddGameScrollView().SetHeight(150).SetMarginBottom(8).SetFlexShrink(0);
        selectedList = selectedScroll.AddChild();

        Content.AddGameLabel(t.T("LV.CBlt.ExtractAvailable")).SetMarginBottom(5).SetFlexShrink(0);
        var availableScroll = Content.AddGameScrollView().SetHeight(220).SetFlexShrink(0);
        availableList = availableScroll.AddChild();
    }

    void OnQuery(string value)
    {
        query = value;
        RefreshLists();
    }

    void RefreshLists()
    {
        selectedList.Clear();
        availableList.Clear();
        var needle = query.Trim();
        var add = t.T("LV.CBlt.ExtractAdd");
        var remove = t.T("LV.CBlt.ExtractRemove");
        foreach (var good in carryable)
        {
            if (!Matches(good, needle))
            {
                continue;
            }

            if (filter.IsChecked(good.Id))
            {
                AddRow(selectedList, good, remove, false);
                continue;
            }

            AddRow(availableList, good, add, true);
        }

        if (selectedList.childCount == 0)
        {
            selectedList.AddGameLabel(t.T("LV.CBlt.None"));
        }
    }

    void AddRow(VisualElement parent, GoodSpec good, string action, bool select)
    {
        var id = good.Id;
        var row = parent.AddRow().AlignItems().SetMarginBottom(2);
        row.AddImage(describer.GetIcon(id)).SetSize(24).SetMarginRight(5).SetFlexShrink(0);
        var name = row.AddGameLabel(good.DisplayName.Value).SetFlexGrow().SetFlexShrink();
        name.style.whiteSpace = WhiteSpace.Normal;
        row.AddGameButtonPadded(action, () => Change(id, select), paddingY: 2).SetFlexShrink(0);
    }

    void Change(string goodId, bool select)
    {
        filter.SetChecked(goodId, select);
        RefreshLists();
        changed();
    }

    void ClearSelection()
    {
        filter.Clear();
        RefreshLists();
        changed();
    }

    static bool Matches(GoodSpec good, string needle)
    {
        if (needle.Length == 0)
        {
            return true;
        }

        return good.DisplayName.Value.Contains(needle, StringComparison.CurrentCultureIgnoreCase);
    }

    static void SortByName(List<GoodSpec> list)
    {
        list.Sort((a, b) => string.Compare(
            a.DisplayName.Value,
            b.DisplayName.Value,
            StringComparison.CurrentCultureIgnoreCase));
    }
}
