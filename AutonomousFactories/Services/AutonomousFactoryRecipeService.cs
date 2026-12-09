namespace AutonomousFactories.Services;

[BindSingleton]
public class AutonomousFactoryRecipeService(
    RecipeSpecService recipes,
    IGoodService goods,
    TemplateService templateService,
    IEnumerable<IRecipeLockerProvider> lockerProviders
) : ILoadableSingleton
{
    public const int PowerPerWorker = 100;

    const string GoodTypeBox = "Box";
    const string GoodTypePilable = "Pileable";
    const string GoodTypeLiquid = "Liquid";

    ImmutableArray<AutonomousFactoryRecipe> allRecipes = [];
    readonly Dictionary<AutonomousFactorySpec, ImmutableArray<AutonomousFactoryRecipe>> cachedRecipes = [];
    readonly ImmutableArray<IRecipeLockerProvider> lockerProviders = [.. lockerProviders];

    public void Load()
    {
        Dictionary<string, GoodSlotType> goodType = [];
        List<AutonomousFactoryRecipe> loaded = [];

        foreach (var (r, bp) in GetRecipes())
        {
            if (!TryCountIngredients(r.Ingredients, out var solids, out var liquids)) { continue; }
            if (!HasClassifiableProducts(r.Products)) { continue; }

            var involvesLiquid = InvolvesLiquid(r.Ingredients, r.Products);

            // Source power is the owning manufactory: shaft PowerInput plus 100 per worker.
            // A Folktails Lumber Mill is 50 + 1 * 100 = 150.
            var powerCount = 0;
            if (bp.GetSpec<MechanicalNodeSpec>() is { } m)
            {
                powerCount += m.PowerInput;
            }

            if (bp.GetSpec<WorkplaceSpec>() is { } wp)
            {
                powerCount += wp.MaxWorkers * PowerPerWorker;
            }

            loaded.Add(new(r)
            {
                Power = powerCount,
                InvolvesLiquid = involvesLiquid,
                SolidIngredients = solids,
                LiquidIngredients = liquids,
            });
        }

        allRecipes = [.. loaded];

        bool TryCountIngredients(ImmutableArray<GoodAmountSpec> ingredients, out int solids, out int liquids)
        {
            solids = 0;
            liquids = 0;
            foreach (var g in ingredients)
            {
                if (g.Amount <= 0) { continue; }

                switch (GetSlotType(g.Id))
                {
                    case GoodSlotType.Belt:
                        solids++;
                        break;
                    case GoodSlotType.Pipe:
                        liquids++;
                        break;
                    case GoodSlotType.Unknown:
                    default:
                        return false;
                }
            }

            return solids > 0 || liquids > 0;
        }

        bool HasClassifiableProducts(ImmutableArray<GoodAmountSpec> products)
        {
            var any = false;
            foreach (var g in products)
            {
                if (g.Amount <= 0) { continue; }
                if (GetSlotType(g.Id) == GoodSlotType.Unknown) { return false; }
                any = true;
            }

            return any;
        }

        bool InvolvesLiquid(ImmutableArray<GoodAmountSpec> ingredients, ImmutableArray<GoodAmountSpec> products)
        {
            foreach (var g in ingredients)
            {
                if (g.Amount <= 0) { continue; }
                if (GetSlotType(g.Id) == GoodSlotType.Pipe) { return true; }
            }

            foreach (var g in products)
            {
                if (g.Amount <= 0) { continue; }
                if (GetSlotType(g.Id) == GoodSlotType.Pipe) { return true; }
            }

            return false;
        }

        GoodSlotType GetSlotType(string id)
        {
            if (goodType.TryGetValue(id, out var type)) { return type; }

            var good = goods.GetGood(id);
            if (good is null) { return GoodSlotType.Unknown; }

            return goodType[id] = type = good.GoodType switch
            {
                GoodTypeBox or GoodTypePilable => GoodSlotType.Belt,
                GoodTypeLiquid => GoodSlotType.Pipe,
                _ => GoodSlotType.Unknown,
            };
        }
    }

    // scaledHours = cycle * sourcePower / ourPower. Zero power keeps the raw cycle.
    public float CraftHours(AutonomousFactoryRecipe recipe, int ourPower)
    {
        var raw = recipe.RecipeSpec.CycleDurationInHours;
        var source = recipe.Power;
        if (source <= 0 || ourPower <= 0)
        {
            return raw;
        }

        return raw * source / ourPower;
    }

    // Fitting recipes are ordered by the first product's display name, then recipe id.
    // The player picks one. The processor runs that recipe only.
    public ImmutableArray<AutonomousFactoryRecipe> GetRecipeForBuildings(AutonomousFactorySpec spec)
    => cachedRecipes.GetOrAdd(spec, () =>
    {
        List<AutonomousFactoryRecipe> fitting = [];
        foreach (var recipe in allRecipes)
        {
            if (!Fits(spec, recipe)) { continue; }
            fitting.Add(recipe);
        }

        return [.. fitting
            .OrderBy(g => goods.GetGood(g.RecipeSpec.Products[0].Id).DisplayName.Value)
            .ThenBy(g => g.RecipeSpec.Id)];
    });

    public bool IsRecipeLocked(string id) => lockerProviders.Length > 0 && lockerProviders.FastAny(p => p.IsRecipeLocked(id));

    static bool Fits(AutonomousFactorySpec spec, AutonomousFactoryRecipe recipe)
    {
        if (recipe.SolidIngredients + recipe.LiquidIngredients <= 0)
        {
            return false;
        }

        if (recipe.SolidIngredients > spec.MaxSolidIngredients)
        {
            return false;
        }

        if (recipe.LiquidIngredients > spec.MaxLiquidIngredients)
        {
            return false;
        }

        // Any liquid in or out is blender-only. Assemblers stay solid.
        if (recipe.InvolvesLiquid != spec.RequiresLiquidInRecipe)
        {
            return false;
        }

        return true;
    }

    IEnumerable<RecipeWithBuilding> GetRecipes()
    {
        HashSet<string> ids = [];
        foreach (var man in templateService.GetAll<ManufactorySpec>())
        {
            foreach (var id in man.ProductionRecipeIds)
            {
                if (!ids.Add(id)) { continue; }

                yield return new(recipes.GetRecipe(id), man.Blueprint);
            }
        }
    }

}

public interface IRecipeLockerProvider
{
    bool IsRecipeLocked(string recipeId);
}