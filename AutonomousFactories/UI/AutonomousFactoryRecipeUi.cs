namespace AutonomousFactories.UI;

[BindSingleton]
public class AutonomousFactoryRecipeUi(
    ILoc t,
    IGoodService goods,
    AutonomousFactoryRecipeService recipes,
    ProductionItemFactory productionItems,
    GoodDescriber goodDescriber,
    DescribedAmountFactory amounts,
    GoodEffectDescriber effects
)
{
    const string ScienceClass = "described-amount--science";

    readonly Phrase hours = Phrase.New().FormatHours<float>(CraftTimeFormat);
    readonly Phrase percent = Phrase.New().FormatPercentFloored();

    public string Name(RecipeSpec recipe)
    {
        if (recipe.DisplayLocKey is { Length: > 0 })
        {
            return t.T(recipe.DisplayLocKey);
        }

        var products = recipe.Products;
        if (products.IsDefaultOrEmpty)
        {
            return recipe.Id;
        }

        var good = goods.GetGoodOrNull(products[0].Id);
        return good is null ? recipe.Id : good.DisplayName.Value;
    }

    public Sprite? Icon(RecipeSpec recipe) => recipe.UIIcon?.Value ?? recipe.Icon?.Asset;

    public string FormatHours(float value) => t.T(hours, value);

    public string Percent(float value) => t.T(percent, value);

    public (VisualElement Input, VisualElement Output) DescribeRecipe(RecipeSpec recipe)
        => (productionItems.CreateInput(Inputs(recipe)), productionItems.CreateOutput(Outputs(recipe)));

    public VisualElement CreateDefinitionStrip(AutonomousFactoryRecipe recipe, int power)
    {
        var spec = recipe.RecipeSpec;
        VisualElement row = new();
        row.SetAsRow()
            .AlignItems()
            .JustifyContent()
            .SetPadding(top: 2, bottom: 2);

        if (spec.ConsumesIngredients)
        {
            row.Add(productionItems.CreateInput(Inputs(spec)));
        }

        var originalHours = FormatHours(spec.CycleDurationInHours);
        var factoryHours = FormatHours(CraftHours(recipe, power)).Color(TimberbornTextColor.Green);
        row.AddLabel(
                $"{originalHours} → {factoryHours}",
                additionalClasses: ["game-text-small", "text--centered"])
            .SetMargin(left: 4, right: 4);

        if (spec.ProducesProducts || spec.ProducesSciencePoints)
        {
            row.Add(productionItems.CreateOutput(Outputs(spec)));
        }

        return row;
    }

    public float CraftHours(AutonomousFactoryRecipe recipe, int power) => recipes.CraftHours(recipe, power);

    public bool Matches(AutonomousFactoryRecipe recipe, string needle)
    {
        if (needle.Length == 0)
        {
            return true;
        }

        var spec = recipe.RecipeSpec;
        if (Contains(Name(spec), needle) || Contains(spec.Id, needle))
        {
            return true;
        }

        foreach (var product in spec.Products)
        {
            if (Contains(GoodName(product.Id), needle))
            {
                return true;
            }
        }

        foreach (var ingredient in spec.Ingredients)
        {
            if (Contains(GoodName(ingredient.Id), needle))
            {
                return true;
            }
        }

        return false;
    }

    string GoodName(string id)
    {
        var good = goods.GetGoodOrNull(id);
        return good is null ? id : good.DisplayName.Value;
    }

    static bool Contains(string value, string needle)
        => value.Contains(needle, StringComparison.CurrentCultureIgnoreCase);

    static string CraftTimeFormat(float craftingTime)
    {
        if (craftingTime < 1f)
        {
            return "0.##";
        }

        if (craftingTime < 10f)
        {
            return "0.#";
        }

        return "F0";
    }

    IEnumerable<VisualElement> Inputs(RecipeSpec recipe)
    {
        if (!recipe.Ingredients.IsDefaultOrEmpty)
        {
            foreach (var ingredient in recipe.Ingredients)
            {
                yield return Amount(ingredient.Id, ingredient.Amount.ToString());
            }
        }
    }

    IEnumerable<VisualElement> Outputs(RecipeSpec recipe)
    {
        if (!recipe.Products.IsDefaultOrEmpty)
        {
            foreach (var product in recipe.Products)
            {
                yield return Amount(product.Id, product.Amount.ToString(), withEffects: true);
            }
        }

        if (recipe.ProducesSciencePoints)
        {
            yield return amounts.CreatePlain(
                ScienceClass,
                recipe.ProducedSciencePoints.ToString(),
                t.T("Science.SciencePoints"));
        }
    }

    VisualElement Amount(string goodId, string amount, bool withEffects = false)
    {
        var good = goodDescriber.GetDescribedGood(goodId);
        var tooltip = good.DisplayName;
        if (withEffects)
        {
            StringBuilder tooltipBuilder = new();
            tooltipBuilder.AppendLine(tooltip);
            effects.DescribeEffects(goodId, tooltipBuilder);
            tooltip = tooltipBuilder.ToString().TrimEnd();
        }

        return amounts.CreatePlain("", amount, good.Icon, tooltip);
    }
}
