namespace AutonomousFactories.UI;

[BindTransient]
public class AutonomousFactoryRecipePickerDialog(
    PanelStack panelStack,
    VisualElementInitializer veInit,
    RecipeRowFactory recipeRows,
    AutonomousFactoryRecipeUi ui,
    ILoc t
) : DialogBoxElement
{
    readonly List<RecipeListRow> rows = [];

    AutonomousFactoryRecipeComponent component = null!;
    Action changed = null!;
    VisualElement list = null!;
    VisualElement details = null!;
    Label empty = null!;
    string query = "";
    string? previewId;
    int power;

    public void Show(AutonomousFactoryRecipeComponent target, Action onChanged)
    {
        component = target;
        changed = onChanged;
        query = "";
        previewId = target.CurrentRecipeId;
        power = target.GetComponent<AutonomousFactoryComponent>()?.PowerInput ?? 0;
        Build();
        Filter();
        ShowDetails();
        base.Show(veInit, panelStack);
    }

    void Build()
    {
        SetTitle(t.T("LV.AF.ChooseRecipe"));
        AddCloseButton();
        SetDialogSize(width: 860, height: 560);

        var search = Content.AddTextField(changeCallback: OnQuery).SetMarginBottom(8).SetFlexShrink(0);
        search.textEdition.placeholder = t.T("LV.AF.SearchRecipes");
        search.textEdition.hidePlaceholderOnFocus = false;

        var body = Content.AddChild().SetAsRow().AlignItems(Align.Stretch);
        var left = body.AddChild().SetWidth(300).SetMarginRight(12).SetFlexShrink(0);
        empty = left.AddGameLabel(t.T("LV.AF.NoMatches")).SetMarginBottom(5).SetFlexShrink(0);
        empty.style.whiteSpace = WhiteSpace.Normal;
        list = left.AddGameScrollView().SetHeight(450);
        details = body.AddGameScrollView().SetHeight(480).SetFlexGrow();

        BuildList();
    }

    void BuildList()
    {
        list.Clear();
        rows.Clear();
        AddRow(null, t.T("LV.AF.NoRecipe"), null);
        foreach (var recipe in component.Recipes)
        {
            var spec = recipe.RecipeSpec;
            AddRow(spec.Id, ui.Name(spec), ui.Icon(spec));
        }
    }

    void AddRow(string? id, string name, Sprite? icon)
    {
        var captured = id;
        var row = list.AddGameButtonPadded(onClick: () => Pick(captured), stretched: true)
            .SetAsRow()
            .AlignItems()
            .SetMarginBottom(3)
            .SetPadding(paddingX: 6, paddingY: 4);
        row.RegisterCallback<PointerEnterEvent>(_ => Preview(captured));

        if (icon is not null)
        {
            row.AddImage(icon).SetSize(28).SetMarginRight(5).SetFlexShrink(0);
        }

        var label = row.AddGameLabel(name).SetFlexGrow().SetFlexShrink();
        label.style.whiteSpace = WhiteSpace.Normal;
        rows.Add(new(id, row, label, name));
    }

    void OnQuery(string value)
    {
        query = value;
        Filter();
    }

    void Filter()
    {
        var needle = query.Trim();
        var anyRecipe = false;
        foreach (var row in rows)
        {
            var show = row.Id is null || RecipeMatches(row.Id, needle);
            row.Root.SetDisplay(show);
            if (show && row.Id is not null)
            {
                anyRecipe = true;
            }
        }

        empty.SetDisplay(!anyRecipe && needle.Length > 0);
        Highlight();
    }

    bool RecipeMatches(string id, string needle)
    {
        foreach (var recipe in component.Recipes)
        {
            if (recipe.RecipeSpec.Id == id)
            {
                return ui.Matches(recipe, needle);
            }
        }

        return false;
    }

    void Preview(string? id)
    {
        if (id == previewId)
        {
            return;
        }

        previewId = id;
        Highlight();
        ShowDetails();
    }

    void Highlight()
    {
        foreach (var row in rows)
        {
            var preview = row.Id == previewId;
            var selected = row.Id == component.CurrentRecipeId;
            row.Name.text = preview ? row.PlainName.Bold() : row.PlainName;
            row.Root.style.backgroundColor = preview
                ? new Color(0.15f, 0.35f, 0.15f, 0.45f)
                : selected
                    ? new Color(0.2f, 0.2f, 0.15f, 0.35f)
                    : Color.clear;
        }
    }

    void ShowDetails()
    {
        details.Clear();
        var recipe = Find(previewId);
        if (recipe is null)
        {
            details.AddGameLabel(t.T("LV.AF.NoRecipe"), bold: true);
            return;
        }

        var spec = recipe.RecipeSpec;
        var header = details.AddRow().AlignItems().SetMarginBottom(8);
        if (ui.Icon(spec) is { } icon)
        {
            header.AddImage(icon).SetSize(48).SetMarginRight(8).SetFlexShrink(0);
        }

        var title = header.AddGameLabel(ui.Name(spec), bold: true).SetFlexGrow().SetFlexShrink();
        title.style.whiteSpace = WhiteSpace.Normal;

        var row = recipeRows.Create(spec).SetMarginBottom(8).SetWrap();
        row.Time.SetPostfixText(ui.FormatHours(ui.CraftHours(recipe, power)));
        details.Add(row);

        details.AddGameLabel(t.T("LV.AF.CraftTime", ui.FormatHours(ui.CraftHours(recipe, power))));
    }

    void Pick(string? id)
    {
        component.Select(id);
        changed();
        OnUIConfirmed();
    }

    AutonomousFactoryRecipe? Find(string? id)
    {
        if (id is null || id.Length == 0)
        {
            return null;
        }

        foreach (var recipe in component.Recipes)
        {
            if (recipe.RecipeSpec.Id == id)
            {
                return recipe;
            }
        }

        return null;
    }

    readonly record struct RecipeListRow(string? Id, VisualElement Root, Label Name, string PlainName);
}
