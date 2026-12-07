namespace AutonomousFactories.UI;

[BindFragment]
public class AutonomousFactoryRecipeFragment(
    ILoc t,
    IContainer container,
    VisualElementLoader loader,
    AutonomousFactoryRecipeUi recipeUi
) : BaseEntityPanelFragment<AutonomousFactoryRecipeComponent>
{
    AutonomousFactoryRecipe? currRecipe;
    AutonomousFactoryProcessor? processor;
    string shownProgressId = "\0";
    IconSpan lblCurrRecipe = null!;
    VisualElement progressPanel = null!;
    VisualElement progressRoot = null!;
    VisualElement input = null!;
    VisualElement output = null!;
    Label progressText = null!;
    Label craftingTime = null!;

    protected override void InitializePanel()
    {
        var currPanel = panel.AddRow().SetMarginBottom(5);
        currPanel.AddLabel(t.T("LV.AF.CurrentRecipe")).SetMarginRight(10);
        lblCurrRecipe = currPanel.AddIconSpan().SetImageSize(25).SetFlexGrow();

        panel.AddGameButtonPadded(t.T("LV.AF.ChangeRecipe"), OnChangeRecipeClicked).SetMarginBottom();

        progressPanel = panel.AddChild();
        progressRoot = loader.LoadVisualElement("Game/EntityPanel/ProductionProgressFragment");
        progressRoot.RemoveFromClassList("entity-sub-panel");
        progressRoot.RemoveFromClassList("bg-sub-box--green");
        progressPanel.Add(progressRoot);

        progressText = progressRoot.Q<Label>("ProgressText");
        craftingTime = progressRoot.Q<Label>("CraftingTime");
        input = progressRoot.Q("InputWrapper");
        output = progressRoot.Q("OutputWrapper");
        progressRoot.Q("FuelRemaining")?.SetDisplay(false);

        var item = progressRoot.Q("ProductionItem");
        if (item is not null)
        {
            item.style.marginTop = 0;
            item.style.paddingBottom = 0;
        }

        var wrapper = progressRoot.Q(className: "production-progress-fragment__progress-wrapper");
        wrapper?.style.top = 0;

        progressPanel.SetDisplay(false);
    }

    public override void ClearFragment()
    {
        SetToNone();
        processor = null;
        shownProgressId = "\0";
        input.Clear();
        output.Clear();
        progressPanel.SetDisplay(false);
        base.ClearFragment();
    }

    public override void ShowFragment(BaseComponent entity)
    {
        base.ShowFragment(entity);

        if (!component) { return; }
        
        processor = component!.GetComponent<AutonomousFactoryProcessor>();
        if (!processor)
        {
            ClearFragment();
            return;
        }
    }

    public override void UpdateFragment()
    {
        if (!component) { return; }

        UpdateRecipeName();
        UpdateRecipeProgress();
    }

    void UpdateRecipeName()
    {
        if (component!.CurrentRecipe == currRecipe) { return; }

        currRecipe = component!.CurrentRecipe;

        if (currRecipe is null)
        {
            SetToNone();
        }
        else
        {
            var spec = currRecipe.RecipeSpec;
            lblCurrRecipe.SetContent(spec.Icon.Asset, null, t.T(spec.DisplayLocKey));
        }
    }

    void UpdateRecipeProgress()
    {
        var recipe = component!.CurrentRecipe;
        if (recipe is null)
        {
            if (shownProgressId.Length > 0)
            {
                shownProgressId = "";
                input.Clear();
                output.Clear();
            }

            progressPanel.SetDisplay(false);
            return;
        }

        progressPanel.SetDisplay(true);

        var id = recipe.RecipeSpec.Id;
        if (id != shownProgressId)
        {
            shownProgressId = id;
            input.Clear();
            output.Clear();
            var (inEl, outEl) = recipeUi.DescribeRecipe(recipe.RecipeSpec);
            input.Add(inEl);
            output.Add(outEl);
        }

        float elapsed;
        float duration;
        if (processor is { IsCrafting: true } crafting)
        {
            elapsed = crafting.ElapsedHours;
            duration = crafting.CraftHours;
        }
        else
        {
            elapsed = 0f;
            duration = component.CurrentRecipeCycleDurationInHours;
        }

        var ratio = duration <= 0f ? 0f : Mathf.Clamp01(elapsed / duration);
        progressText.text = recipeUi.Percent(ratio);
        craftingTime.text = recipeUi.FormatHours(duration);
    }

    void SetToNone()
    {
        currRecipe = null;
        lblCurrRecipe.ClearImage();
        lblCurrRecipe.SetPostfixText(t.TNone());
    }

    async void OnChangeRecipeClicked()
    {
        var c = component;
        if (!c) { return; }

        var diag = container.GetInstance<AutonomousFactoryRecipePickerDialog>();
        var factory = c!.GetComponent<AutonomousFactoryComponent>();
        var power = factory ? factory.PowerInput : 0;
        var (accept, newId) = await diag.ShowAsync(c.CurrentRecipeId, c.Recipes, power);
        if (!accept) { return; }

        c.Select(newId);
        UpdateFragment();
    }

}
