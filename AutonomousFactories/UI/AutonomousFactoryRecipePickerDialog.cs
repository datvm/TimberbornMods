namespace AutonomousFactories.UI;

[BindTransient]
public class AutonomousFactoryRecipePickerDialog(
    PanelStack panelStack,
    VisualElementInitializer veInit,
    ILoc t,
    IGoodService goods,
    AutonomousFactoryRecipeUi recipeUi,
    AutonomousFactoryRecipeService recipeService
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

        var filterPanel = parent.AddRow().AlignItems().SetMarginBottom();
        filterPanel.AddLabel(t.T("LV.AF.Filter")).SetMarginRight(5);
        filterPanel.AddTextField(changeCallback: OnFilterChanged).SetFlexGrow();

        var itemsPanel = parent.AddScrollView().SetFlexGrow();
        items = [];

        noneLabel = t.T("LV.AF.NoRecipe");
        noneItem = itemsPanel.AddChild().SetMarginBottom();
        noneItem.AddMenuButton(noneLabel, () => OnRecipePicked(null));

        var chooseRecipeText = t.T("LV.AF.ChooseRecipe");

        foreach (var r in recipes)
        {
            var spec = r.RecipeSpec;
            var id = spec.Id;

            var recipePanel = itemsPanel.AddChild().SetMarginBottom();

            var row = recipePanel.AddRow().AlignItems().SetMarginBottom(5);
            row.AddLabel(t.T(spec.DisplayLocKey).Bold());
            row.AddChild().SetMarginLeftAuto();

            var isLocked = recipeService.IsRecipeLocked(id);
            if (isLocked)
            {
                row.AddLabel(t.T("LV.AF.RecipeLocked")).SetMarginRight(5);
            }

            row.AddGameButtonPadded(chooseRecipeText, () => OnRecipePicked(id)).SetEnabled(!isLocked);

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
