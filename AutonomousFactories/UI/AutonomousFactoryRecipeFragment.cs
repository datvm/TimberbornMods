namespace AutonomousFactories.UI;

[BindFragment]
public class AutonomousFactoryRecipeFragment(
    VisualElementLoader loader,
    IContainer container,
    ProductionItemFactory productionItems,
    DescribedAmountFactory amounts,
    GoodDescriber describedGoods,
    GoodEffectDescriber effects,
    AutonomousFactoryRecipeUi ui,
    ILoc t
) : IEntityPanelFragment, IEntityFragmentOrder
{
    const string NoRecipeClass = "production-progress-fragment__no-recipe";
    const string ScienceClass = "described-amount--science";

    readonly Phrase percent = Phrase.New().FormatPercentFloored();
    readonly StringBuilder tooltip = new();

    VisualElement root = null!;
    NineSliceButton choose = null!;
    Image currentIcon = null!;
    Label currentName = null!;
    VisualElement progressRoot = null!;
    VisualElement input = null!;
    VisualElement output = null!;
    Label progressText = null!;
    Label craftingTime = null!;
    ProgressBarWithLabel progress;
    AutonomousFactoryRecipeComponent? component;
    AutonomousFactoryProcessor? processor;
    string listKey = "";
    string shownSelection = "";
    string shownId = "";

    public int Order => -30;
    public VisualElement Fragment => root;

    public VisualElement InitializeFragment()
    {
        root = new VisualElement();
        root.style.flexDirection = FlexDirection.Column;

        choose = root.AddStretchedEntityFragmentButton(
            t.T("LV.AF.ChooseRecipe"),
            onClick: OpenPicker,
            color: EntityFragmentButtonColor.Green);
        choose.style.minHeight = 44;
        choose.style.unityTextAlign = TextAnchor.MiddleCenter;
        choose.SetWidthPercent(100).SetMarginBottom(6);

        var current = root.AddRow().AlignItems().SetMarginBottom(6);
        currentIcon = current.AddImage().SetSize(24).SetMarginRight(5).SetFlexShrink(0);
        currentName = current.AddGameLabel().SetFlexGrow().SetFlexShrink();
        currentName.style.whiteSpace = WhiteSpace.Normal;

        progressRoot = loader.LoadVisualElement("Game/EntityPanel/ProductionProgressFragment");
        progressRoot.style.marginTop = 6;
        input = progressRoot.Q<VisualElement>("InputWrapper");
        output = progressRoot.Q<VisualElement>("OutputWrapper");
        progressText = progressRoot.Q<Label>("ProgressText");
        craftingTime = progressRoot.Q<Label>("CraftingTime");
        progressRoot.Q<Label>("FuelRemaining").ToggleDisplayStyle(false);
        progress = progressRoot.AddProgressBarWithLabel(ProgressBarColor.Green);
        progress.ProgressBar.style.marginTop = 2;
        progress.ProgressBar.style.marginBottom = 4;
        progress.ProgressBar.style.marginLeft = 4;
        progress.ProgressBar.style.marginRight = 4;
        root.Add(progressRoot);

        root.ToggleDisplayStyle(false);
        return root;
    }

    public void ShowFragment(BaseComponent entity)
    {
        component = entity.GetComponent<AutonomousFactoryRecipeComponent>();
        processor = component is null ? null : component.GetComponent<AutonomousFactoryProcessor>();
        listKey = "";
        shownSelection = "\0";
        shownId = "\0";
        if (!Ready())
        {
            root.ToggleDisplayStyle(false);
            return;
        }

        root.ToggleDisplayStyle(true);
        Rebuild();
        UpdateProgress();
    }

    public void UpdateFragment()
    {
        if (!Ready())
        {
            root.ToggleDisplayStyle(false);
            return;
        }

        root.ToggleDisplayStyle(true);
        if (ListKey() != listKey)
        {
            Rebuild();
        }
        else
        {
            SyncSelection();
        }

        UpdateProgress();
    }

    public void ClearFragment()
    {
        input.Clear();
        output.Clear();
        listKey = "";
        shownSelection = "";
        shownId = "";
        component = null;
        processor = null;
        root.ToggleDisplayStyle(false);
    }

    void Rebuild()
    {
        listKey = ListKey();
        shownSelection = "\0";
        shownId = "\0";
        SyncSelection();
    }

    void SyncSelection()
    {
        var id = component!.CurrentRecipeId ?? "";
        if (id == shownSelection)
        {
            return;
        }

        shownSelection = id;
        var recipe = component.CurrentRecipe;
        if (recipe is null)
        {
            choose.text = t.T("LV.AF.ChooseRecipe");
            currentIcon.SetDisplay(false);
            currentName.text = t.T("LV.AF.NoRecipe");
        }
        else
        {
            var spec = recipe.RecipeSpec;
            var icon = ui.Icon(spec);
            choose.text = t.T("LV.AF.ChangeRecipe");
            currentIcon.SetDisplay(icon is not null);
            if (icon is not null)
            {
                currentIcon.sprite = icon;
            }

            currentName.text = ui.Name(spec);
        }

        shownId = "\0";
        ShowDetails();
    }

    void ShowDetails()
    {
        var id = component!.CurrentRecipeId ?? "";
        if (id == shownId)
        {
            return;
        }

        shownId = id;
        input.Clear();
        output.Clear();
        progressRoot.EnableInClassList(NoRecipeClass, id.Length == 0);
        if (component.CurrentRecipe is { } recipe)
        {
            Fill(recipe.RecipeSpec);
        }
    }

    void UpdateProgress()
    {
        if (!Ready())
        {
            return;
        }

        var crafting = processor is { IsCrafting: true };
        if (!crafting && component!.CurrentRecipe is null)
        {
            progressText.text = t.T(percent, 0f);
            craftingTime.text = "-";
            progress.SetProgress(0f, t.T("LV.AF.NoRecipe"));
            return;
        }

        float elapsed;
        float duration;
        if (crafting)
        {
            elapsed = processor!.ElapsedHours;
            duration = processor.CraftHours;
        }
        else
        {
            elapsed = 0f;
            duration = component!.CurrentRecipeCycleDurationInHours;
        }

        var ratio = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 0f;
        progressText.text = t.T(percent, ratio);
        craftingTime.text = ui.FormatHours(duration);
        progress.SetProgress(ratio, t.T("LV.AF.Progress", ui.FormatHours(elapsed), ui.FormatHours(duration)));
    }

    void Fill(RecipeSpec recipe)
    {
        List<VisualElement> ingredients = [];
        foreach (var ingredient in recipe.Ingredients)
        {
            var described = describedGoods.GetDescribedGood(ingredient.Id);
            ingredients.Add(amounts.CreatePlain("", ingredient.Amount.ToString(), described.Icon, described.DisplayName));
        }

        if (recipe.ConsumesFuel && recipe.CyclesFuelLasts > 0)
        {
            var described = describedGoods.GetDescribedGood(recipe.Fuel);
            var amount = (1f / recipe.CyclesFuelLasts).ToString("0.#");
            ingredients.Add(amounts.CreatePlain("", amount, described.Icon, described.DisplayName));
        }

        input.Add(productionItems.CreateInput(ingredients));

        List<VisualElement> products = [];
        foreach (var product in recipe.Products)
        {
            var described = describedGoods.GetDescribedGood(product.Id);
            products.Add(amounts.CreatePlain("", product.Amount.ToString(), described.Icon, Tooltip(product.Id, described)));
        }

        if (recipe.ProducesSciencePoints)
        {
            products.Add(amounts.CreatePlain(ScienceClass, recipe.ProducedSciencePoints.ToString(), t.T("Science.SciencePoints")));
        }

        output.Add(productionItems.CreateOutput(products));
    }

    void OpenPicker()
    {
        if (component is null)
        {
            return;
        }

        container.GetInstance<AutonomousFactoryRecipePickerDialog>().Show(component, OnPicked);
    }

    void OnPicked()
    {
        shownSelection = "\0";
        shownId = "\0";
        SyncSelection();
    }

    string Tooltip(string goodId, DescribedGood described)
    {
        tooltip.Clear();
        tooltip.AppendLine(described.DisplayName);
        effects.DescribeEffects(goodId, tooltip);
        return tooltip.ToString().TrimEnd();
    }

    string ListKey()
    {
        var builder = new StringBuilder();
        foreach (var recipe in component!.Recipes)
        {
            builder.Append(recipe.RecipeSpec.Id);
            builder.Append('|');
        }

        return builder.ToString();
    }

    bool Ready() => component is not null && component.Ready;
}
