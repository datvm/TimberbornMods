namespace AutonomousFactories.UI;

[BindSingleton]
public class AutonomousFactoryRecipeUi(ILoc t, IGoodService goods, AutonomousFactoryRecipeService recipes)
{
    readonly Phrase hours = Phrase.New().FormatHours<float>(CraftTimeFormat);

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

        return spec.ConsumesFuel && Contains(GoodName(spec.Fuel), needle);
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
}
