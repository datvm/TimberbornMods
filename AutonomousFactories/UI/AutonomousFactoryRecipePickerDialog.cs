namespace AutonomousFactories.UI;

[BindTransient]
public class AutonomousFactoryRecipePickerDialog(
    PanelStack panelStack,
    VisualElementInitializer veInit,
    ILoc t,
    IGoodService goods,
    AutonomousFactoryRecipeUi recipeUi
) : DialogBoxElement
{
    string? selectingRecipeId;
    List<RecipeListItem> items = [];
    VisualElement noneItem = null!;
    string noneLabel = "";

    void Init(IReadOnlyList<AutonomousFactoryRecipe> recipes, int power)
    {
        SetTitle(t.T("LV.AF.ChangeRecipe"));
        AddCloseButton();

        SetDialogSize(null, 700);

        var parent = Content;

        var filterPanel = parent.AddChild().SetMarginBottom();
        filterPanel.AddTextField(changeCallback: OnFilterChanged);

        var itemsPanel = parent.AddScrollView().SetFlexGrow();
        items = [];

        noneLabel = t.TNone();
        noneItem = itemsPanel.AddChild().SetMarginBottom();
        noneItem.AddMenuButton(noneLabel, () => OnRecipePicked(null));

        foreach (var r in recipes)
        {
            var spec = r.RecipeSpec;
            var id = spec.Id;

            var recipePanel = itemsPanel.AddChild().SetMarginBottom();
            recipePanel.AddMenuButton(t.T(spec.DisplayLocKey), () => OnRecipePicked(id)).SetMarginBottom(5);
            recipePanel.Add(recipeUi.CreateDefinitionStrip(r, power));

            items.Add(new(r, recipePanel));
        }
    }

    void OnRecipePicked(string? id)
    {
        selectingRecipeId = id;
        OnUIConfirmed();
    }

    bool MatchFilter(AutonomousFactoryRecipe recipe, string filter)
        => recipe.RecipeSpec.Products.FastAny(p => goods.GetGood(p.Id).DisplayName.Value.Contains(filter, StringComparison.CurrentCultureIgnoreCase));

    bool MatchNone(string filter)
        => noneLabel.Contains(filter, StringComparison.CurrentCultureIgnoreCase);

    void OnFilterChanged(string text)
    {
        var kw = text.Trim();
        var hasKw = kw.Length > 0;

        noneItem.SetDisplay(!hasKw || MatchNone(kw));

        foreach (var item in items)
        {
            item.Item.SetDisplay(!hasKw || MatchFilter(item.Recipe, kw));
        }
    }

    public async Task<(bool Accept, string? RecipeId)> ShowAsync(
        string? currRecipeId,
        IReadOnlyList<AutonomousFactoryRecipe> recipes,
        int power)
    {
        selectingRecipeId = currRecipeId;
        Init(recipes, power);

        var accept = await ShowAsync(veInit, panelStack);
        return (accept, accept ? selectingRecipeId : null);
    }

    readonly record struct RecipeListItem(AutonomousFactoryRecipe Recipe, VisualElement Item);
}
