namespace AutonomousFactories.Services;

[BindSingleton]
public class AutonomousFactoryRecipeService(
    RecipeSpecService recipes,
    IGoodService goods,
    TemplateService templateService
) : ILoadableSingleton
{
    public const int PowerPerWorker = 100;

    const string GoodTypeBox = "Box";
    const string GoodTypePilable = "Pileable";
    const string GoodTypeLiquid = "Liquid";

    public FrozenDictionary<AutonomousRecipeSlots, ImmutableArray<AutonomousFactoryRecipe>> RecipesBySlots { get; private set; } = null!;
    readonly Dictionary<AutonomousFactorySpec, ImmutableArray<AutonomousFactoryRecipe>> cachedRecipes = [];

    public void Load()
    {
        Dictionary<string, GoodSlotType> goodType = [];
        Dictionary<AutonomousRecipeSlots, List<AutonomousFactoryRecipe>> slottedRecipes = [];

        foreach (var (r, bp) in GetRecipes())
        {
            EditableAutonomousRecipeSlots slots = new();
            if (!CountInputSlots(slots.Inputs, r.Ingredients)
                || !ClassifyOutputTypes(slots, r.Products)) { continue; }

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

            slottedRecipes.GetOrAdd(slots, () => []).Add(new(r)
            {
                Power = powerCount,
                InvolvesLiquid = involvesLiquid,
            });
        }

        RecipesBySlots = slottedRecipes.ToFrozenDictionary(kv => kv.Key, kv => kv.Value.ToImmutableArray());

        bool CountInputSlots(EditableAutonomousSlots slots, ImmutableArray<GoodAmountSpec> goods)
        {
            foreach (var g in goods)
            {
                if (g.Amount <= 0) { continue; }

                switch (GetSlotType(g.Id))
                {
                    case GoodSlotType.Belt:
                        slots.Belts++;
                        break;
                    case GoodSlotType.Pipe:
                        slots.Pipes++;
                        break;
                    case GoodSlotType.Unknown:
                    default:
                        return false;
                }
            }

            return slots.Belts > 0 || slots.Pipes > 0;
        }

        bool ClassifyOutputTypes(EditableAutonomousRecipeSlots slots, ImmutableArray<GoodAmountSpec> products)
        {
            foreach (var g in products)
            {
                if (g.Amount <= 0) { continue; }

                switch (GetSlotType(g.Id))
                {
                    case GoodSlotType.Belt:
                        slots.OutputBelt = true;
                        break;
                    case GoodSlotType.Pipe:
                        slots.OutputPipes++;
                        break;
                    case GoodSlotType.Unknown:
                    default:
                        return false;
                }
            }

            return slots.OutputBelt || slots.OutputPipes > 0;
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
        List<AutonomousFactoryRecipe> recipes = [];
        HashSet<string> seen = [];
        var accepted = spec.AlsoAccept.IsDefaultOrEmpty
            ? [spec.Ports]
            : spec.AlsoAccept.Prepend(spec.Ports);

        foreach (var port in accepted)
        {
            foreach (var recipe in GetRecipeForBuildings(new AutonomousBuildingSlots(port.Inputs, port.Outputs)))
            {
                if (spec.RequiresLiquidInRecipe && !recipe.InvolvesLiquid) { continue; }
                if (!seen.Add(recipe.RecipeSpec.Id)) { continue; }
                recipes.Add(recipe);
            }
        }

        return [.. recipes
            .OrderBy(g => goods.GetGood(g.RecipeSpec.Products[0].Id).DisplayName.Value)
            .ThenBy(g => g.RecipeSpec.Id)];
    });

    IEnumerable<AutonomousFactoryRecipe> GetRecipeForBuildings(AutonomousBuildingSlots slots)
    {
        var hasBeltOutput = slots.Outputs.Belts > 0;
        var pipeOutputCount = slots.Outputs.Pipes;

        for (var inBelts = 0; inBelts <= slots.Inputs.Belts; inBelts++)
        {
            for (var inPipes = 0; inPipes <= slots.Inputs.Pipes; inPipes++)
            {
                if (inBelts == 0 && inPipes == 0) { continue; }

                for (var outBelt = 0; outBelt <= 1; outBelt++)
                {
                    if (outBelt == 1 && !hasBeltOutput) { continue; }

                    for (var outPipes = 0; outPipes <= pipeOutputCount; outPipes++)
                    {
                        if (outBelt == 0 && outPipes == 0) { continue; }

                        var key = new AutonomousRecipeSlots(
                            new(inBelts, inPipes),
                            new(outBelt == 1, outPipes));
                        if (!RecipesBySlots.TryGetValue(key, out var recipes)) { continue; }

                        foreach (var recipe in recipes)
                        {
                            yield return recipe;
                        }
                    }
                }
            }
        }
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