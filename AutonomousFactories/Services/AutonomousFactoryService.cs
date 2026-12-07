namespace AutonomousFactories.Services;

[BindSingleton]
public class AutonomousFactoryService(
    AutonomousFactoryRecipeService recipes,
    InventoryInitializerFactory inventoryFactory,
    IDayNightCycle dayNight,
    GoodRegistryValueSerializer goodRegistrySerializer
)
{
    public const string InventoryComponentName = "AutonomousFactory";

    const int InventoryMultiplier = 2;
    const string LegacyInputName = "AutonomousFactoryInput";
    const string LegacyOutputName = "AutonomousFactoryOutput";

    static readonly ComponentKey InventorySaveKey = new("Inventory");
    static readonly PropertyKey<GoodRegistry> StorageKey = new("Storage");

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

    public void InitializeInventory(AutonomousFactoryComponent factory, Inventory inventory)
    {
        var goods = AllowedGoods(factory.GetComponent<AutonomousFactorySpec>());
        var capacity = 0;
        HashSet<string> counted = [];
        foreach (var good in goods)
        {
            if (!counted.Add(good.StorableGood.GoodId))
            {
                continue;
            }

            capacity += good.Amount;
        }

        var initializer = inventoryFactory.Create(inventory, capacity, InventoryComponentName);
        initializer.AddAllowedGoods(goods);
        AutonomousFactoryGoodDisallower disallower = new();
        initializer.AddGoodDisallower(disallower);
        initializer.Initialize();
        factory.AssignInventory(inventory, disallower);
    }

    public void OnRecipeSelected(AutonomousFactoryComponent factory, RecipeSpec? recipe)
    {
        var limits = RecipeLimits(recipe);
        RaiseGetAmount(factory, limits);
        RestrictGoods(factory, limits);
        MarkLeftoversTakeable(factory, recipe);
    }

    public void Advance(AutonomousFactoryComponent factory, ref string? recipeId, ref float elapsed, ref float craftHours)
    {
        // ActiveAndPowered is false when the shaft is unpowered or the building is paused.
        // The craft waits. Its length was fixed when it started and does not change here.
        if (!factory.Mechanical.ActiveAndPowered) { return; }
        if (factory.Inventory is not { Enabled: true } inventory) { return; }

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

            Emit(inventory, current.RecipeSpec);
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
        if (recipe is null || !CanRun(inventory, recipe.RecipeSpec))
        {
            return;
        }

        Consume(inventory, recipe.RecipeSpec);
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

    public void MigrateLegacyStock(AutonomousFactoryComponent factory, IEntityLoader loader)
    {
        if (factory.Inventory is not { } inventory) { return; }
        if (inventory.TotalAmountInStock > 0) { return; }
        if (loader.TryGetComponent(InventorySaveKey, InventoryComponentName, out _)) { return; }

        CopyLegacy(loader, LegacyInputName, inventory);
        CopyLegacy(loader, LegacyOutputName, inventory);
    }

    float ScaledHours(AutonomousFactoryComponent factory, AutonomousFactoryRecipe recipe)
        => recipes.CraftHours(recipe, factory.PowerInput);

    static Dictionary<string, int> RecipeLimits(RecipeSpec? recipe)
    {
        Dictionary<string, int> limits = [];
        if (recipe is null)
        {
            return limits;
        }

        AddLimits(limits, recipe.Ingredients);
        AddLimits(limits, recipe.Products);
        return limits;
    }

    static void RaiseGetAmount(AutonomousFactoryComponent factory, Dictionary<string, int> limits)
    {
        if (factory.Inventory is not { } inventory || limits.Count == 0)
        {
            return;
        }

        var goods = inventory._allowedGoods._storableGoods;
        HashSet<string> seen = [];
        for (var i = 0; i < goods.Count; i++)
        {
            var id = goods[i].StorableGood.GoodId;
            if (!limits.TryGetValue(id, out var limit) || limit <= 0)
            {
                continue;
            }

            if (!seen.Add(id))
            {
                continue;
            }

            var current = goods[i].Amount;
            if (current >= limit)
            {
                continue;
            }

            inventory.Capacity += limit - current;
            goods[i] = new(goods[i].StorableGood, limit);
        }
    }

    static void RestrictGoods(AutonomousFactoryComponent factory, Dictionary<string, int> limits)
    {
        factory.Disallower?.SetLimits(limits);
    }

    static void AddLimits(Dictionary<string, int> limits, ImmutableArray<GoodAmountSpec> goods)
    {
        Dictionary<string, int> sums = [];
        foreach (var good in goods)
        {
            if (good.Amount <= 0)
            {
                continue;
            }

            sums[good.Id] = sums.GetValueOrDefault(good.Id) + good.Amount;
        }

        foreach (var (id, amount) in sums)
        {
            var limit = amount * InventoryMultiplier;
            if (!limits.TryGetValue(id, out var current) || limit > current)
            {
                limits[id] = limit;
            }
        }
    }

    static void MarkLeftoversTakeable(AutonomousFactoryComponent factory, RecipeSpec? recipe)
    {
        if (factory.Inventory is not { } inventory)
        {
            return;
        }

        HashSet<string> ingredients = [];
        HashSet<string> products = [];
        if (recipe is not null)
        {
            foreach (var ingredient in recipe.Ingredients)
            {
                ingredients.Add(ingredient.Id);
            }

            foreach (var product in recipe.Products)
            {
                products.Add(product.Id);
            }
        }

        HashSet<string> nextIn = [];
        HashSet<string> nextOut = [];
        foreach (var allowed in inventory.AllowedGoods)
        {
            var id = allowed.StorableGood.GoodId;
            if (ingredients.Contains(id))
            {
                nextIn.Add(id);
                continue;
            }

            if (products.Contains(id))
            {
                nextOut.Add(id);
                continue;
            }

            if (inventory.AmountInStock(id) > 0)
            {
                nextOut.Add(id);
                continue;
            }

            if (allowed.StorableGood.Givable)
            {
                nextIn.Add(id);
            }

            if (allowed.StorableGood.Takeable)
            {
                nextOut.Add(id);
            }
        }

        foreach (var stock in inventory.Stock)
        {
            if (stock.Amount <= 0 || ingredients.Contains(stock.GoodId) || products.Contains(stock.GoodId))
            {
                continue;
            }

            nextOut.Add(stock.GoodId);
            nextIn.Remove(stock.GoodId);
        }

        var inputs = inventory._allowedGoods._inputGoods;
        var outputs = inventory._allowedGoods._outputGoods;
        inputs.Clear();
        outputs.Clear();
        foreach (var id in nextIn)
        {
            inputs.Add(id);
        }

        foreach (var id in nextOut)
        {
            outputs.Add(id);
        }
    }

    void CopyLegacy(IEntityLoader loader, string name, Inventory inventory)
    {
        if (!loader.TryGetComponent(InventorySaveKey, name, out var store)
            || !store.GetObsoletable(StorageKey, goodRegistrySerializer, out var storage))
        {
            return;
        }

        foreach (var stock in storage.Goods)
        {
            if (stock.Amount <= 0)
            {
                continue;
            }

            inventory.GiveExistingIgnoringCapacity(stock);
        }
    }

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

    static bool CanRun(Inventory inventory, RecipeSpec recipe)
    {
        foreach (var ingredient in recipe.Ingredients)
        {
            if (inventory.AmountInStock(ingredient.Id) < ingredient.Amount) { return false; }
        }

        var sum = 0;
        foreach (var product in recipe.Products)
        {
            var good = product.ToGoodAmount();
            if (!inventory.HasUnreservedCapacity(good)) { return false; }
            sum += good.Amount;
        }

        return inventory.Capacity - inventory.TotalAmountInStock >= sum;
    }

    static void Consume(Inventory inventory, RecipeSpec recipe)
    {
        foreach (var ingredient in recipe.Ingredients)
        {
            inventory.TakeConsumed(ingredient.ToGoodAmount());
        }
    }

    static void Emit(Inventory inventory, RecipeSpec recipe)
    {
        foreach (var product in recipe.Products)
        {
            inventory.GiveProduced(product.ToGoodAmount());
        }
    }

    List<StorableGoodAmount> AllowedGoods(AutonomousFactorySpec spec)
    {
        List<StorableGoodAmount> result = [];
        AddAllowed(result, MaxAmounts(spec, input: true), input: true);
        AddAllowed(result, MaxAmounts(spec, input: false), input: false);
        return result;
    }

    Dictionary<string, int> MaxAmounts(AutonomousFactorySpec spec, bool input)
    {
        Dictionary<string, int> amounts = [];
        foreach (var recipe in RecipesFor(spec))
        {
            var goods = input ? recipe.RecipeSpec.Ingredients : recipe.RecipeSpec.Products;
            Dictionary<string, int> inRecipe = [];
            foreach (var good in goods)
            {
                if (good.Amount <= 0)
                {
                    continue;
                }

                inRecipe[good.Id] = inRecipe.GetValueOrDefault(good.Id) + good.Amount;
            }

            foreach (var (id, amount) in inRecipe)
            {
                if (!amounts.TryGetValue(id, out var current) || amount > current)
                {
                    amounts[id] = amount;
                }
            }
        }

        return amounts;
    }

    static void AddAllowed(List<StorableGoodAmount> result, Dictionary<string, int> role, bool input)
    {
        foreach (var (id, amount) in role)
        {
            var cap = amount * InventoryMultiplier;
            var storable = input
                ? StorableGood.CreateAsGivable(id)
                : StorableGood.CreateAsTakeable(id);
            result.Add(new(storable, cap));
        }
    }
}
