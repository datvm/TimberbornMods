namespace AutonomousFactories.Services;

[BindSingleton]
public class AutonomousFactoryService(
    AutonomousFactoryRecipeService recipes,
    InventoryInitializerFactory inventoryFactory,
    IDayNightCycle dayNight
)
{
    public ImmutableArray<AutonomousFactoryRecipe> RecipesFor(AutonomousFactorySpec spec)
        => recipes.GetRecipeForBuildings(spec);

    public bool HasRecipe(AutonomousFactorySpec spec, string id)
    {
        foreach (var recipe in RecipesFor(spec))
        {
            if (recipe.RecipeSpec.Id == id) { return true; }
        }

        return false;
    }

    public void InitializeInventory(AutonomousFactoryComponent factory, Inventory inventory, bool input)
    {
        var goods = AllowedGoods(factory.GetComponent<AutonomousFactorySpec>(), input);
        var capacity = 0;
        foreach (var good in goods)
        {
            capacity += good.Amount;
        }

        var initializer = inventoryFactory.Create(
            inventory,
            capacity,
            input ? "AutonomousFactoryInput" : "AutonomousFactoryOutput");
        initializer.AddAllowedGoods(goods);
        initializer.Initialize();

        if (input)
        {
            factory.AssignInput(inventory);
        }
        else
        {
            factory.AssignOutput(inventory);
        }
    }

    public void Advance(AutonomousFactoryComponent factory, ref string? recipeId, ref float elapsed, ref float craftHours)
    {
        // ActiveAndPowered is false when the shaft is unpowered or the building is paused.
        // The craft waits. Its length was fixed when it started and does not change here.
        if (!factory.Mechanical.ActiveAndPowered) { return; }
        if (factory.Input is not { Enabled: true } input) { return; }
        if (factory.Output is not { Enabled: true } output) { return; }

        var fitting = RecipesFor(factory.Spec);
        if (recipeId is not null)
        {
            var current = Find(fitting, recipeId);
            if (current is null)
            {
                recipeId = null;
                elapsed = 0f;
                craftHours = 0f;
                return;
            }

            if (craftHours <= 0f)
            {
                craftHours = ScaledHours(factory, current);
            }

            elapsed += dayNight.FixedDeltaTimeInHours;
            if (elapsed < craftHours) { return; }

            Emit(output, current.RecipeSpec);
            recipeId = null;
            elapsed = 0f;
            craftHours = 0f;
            return;
        }

        var selected = SelectedId(factory);
        if (selected is null)
        {
            return;
        }

        var recipe = Find(fitting, selected);
        if (recipe is null || !CanRun(input, output, recipe.RecipeSpec))
        {
            return;
        }

        Consume(input, recipe.RecipeSpec);
        recipeId = recipe.RecipeSpec.Id;
        elapsed = 0f;
        craftHours = ScaledHours(factory, recipe);
    }

    public float DurationOf(AutonomousFactoryComponent factory, string id)
    {
        foreach (var recipe in RecipesFor(factory.Spec))
        {
            if (recipe.RecipeSpec.Id != id)
            {
                continue;
            }

            return ScaledHours(factory, recipe);
        }

        return 0f;
    }

    float ScaledHours(AutonomousFactoryComponent factory, AutonomousFactoryRecipe recipe)
        => recipes.CraftHours(recipe, factory.PowerInput);

    static string? SelectedId(AutonomousFactoryComponent factory)
    {
        if (!factory.TryGetComponent<AutonomousFactoryRecipeComponent>(out var recipes) || !recipes.Ready)
        {
            return null;
        }

        return recipes.CurrentRecipeId;
    }

    static AutonomousFactoryRecipe? Find(ImmutableArray<AutonomousFactoryRecipe> fitting, string id)
    {
        foreach (var recipe in fitting)
        {
            if (recipe.RecipeSpec.Id == id) { return recipe; }
        }

        return null;
    }

    static bool CanRun(Inventory input, Inventory output, RecipeSpec recipe)
    {
        foreach (var ingredient in recipe.Ingredients)
        {
            if (input.AmountInStock(ingredient.Id) < ingredient.Amount) { return false; }
        }

        var sum = 0;
        foreach (var product in recipe.Products)
        {
            var good = product.ToGoodAmount();
            if (!output.HasUnreservedCapacity(good)) { return false; }
            sum += good.Amount;
        }

        return output.Capacity - output.TotalAmountInStock >= sum;
    }

    static void Consume(Inventory input, RecipeSpec recipe)
    {
        foreach (var ingredient in recipe.Ingredients)
        {
            input.TakeConsumed(ingredient.ToGoodAmount());
        }
    }

    static void Emit(Inventory output, RecipeSpec recipe)
    {
        foreach (var product in recipe.Products)
        {
            output.GiveProduced(product.ToGoodAmount());
        }
    }

    List<StorableGoodAmount> AllowedGoods(AutonomousFactorySpec spec, bool input)
    {
        Dictionary<string, int> amounts = [];
        foreach (var recipe in RecipesFor(spec))
        {
            var goods = input ? recipe.RecipeSpec.Ingredients : recipe.RecipeSpec.Products;
            Dictionary<string, int> once = [];
            foreach (var good in goods)
            {
                once[good.Id] = once.GetValueOrDefault(good.Id) + good.Amount;
            }

            foreach (var (id, amount) in once)
            {
                if (amount > amounts.GetValueOrDefault(id))
                {
                    amounts[id] = amount;
                }
            }
        }

        List<StorableGoodAmount> result = [];
        foreach (var (id, amount) in amounts)
        {
            if (amount < 1) { continue; }

            var storable = input
                ? StorableGood.CreateAsGivable(id)
                : StorableGood.CreateAsTakeable(id);
            result.Add(new(storable, amount));
        }

        return result;
    }
}
