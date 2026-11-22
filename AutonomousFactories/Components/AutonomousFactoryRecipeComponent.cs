namespace AutonomousFactories.Components;

[AddTemplateModule2(typeof(AutonomousFactoryComponent))]
public class AutonomousFactoryRecipeComponent(AutonomousFactoryRecipeService service) : BaseComponent, IAwakableComponent, IInitializableEntity, IPersistentEntity
{
    static readonly ComponentKey SaveKey = new(nameof(AutonomousFactoryRecipeComponent));
    static readonly PropertyKey<string> RecipeIdKey = new("RecipeId");

    AutonomousFactorySpec spec = null!;
    MechanicalNode mechanicalNode = null!;

    public ImmutableArray<AutonomousFactoryRecipe> Recipes { get; private set; } = [];
    public string? CurrentRecipeId { get; private set; }
    public AutonomousFactoryRecipe? CurrentRecipe { get; private set; } // Make sure we sync this with ID.

    public float CurrentRecipeCycleDurationInHours => CurrentRecipe is null ? 0
        : CurrentRecipe.RecipeSpec.CycleDurationInHours * CurrentRecipe.Power / PowerInput;

    public int PowerInput => mechanicalNode.Actuals.PowerInput;

    public void Awake()
    {
        spec = GetComponent<AutonomousFactorySpec>();
        mechanicalNode = GetComponent<MechanicalNode>();
    }

    public void InitializeEntity()
    {
        Recipes = service.GetRecipeForBuildings(spec);

        // If a recipe id was saved, it would be here, fail gracefully if the recipe is no longer there
        if (CurrentRecipeId is not null && Recipes.Any(r => r.RecipeSpec.Id == CurrentRecipeId))
        {
            SetCurrentRecipe(CurrentRecipeId);
        }
        else
        {
            CurrentRecipeId = null;
            CurrentRecipe = null;
        }
    }

    public void Load(IEntityLoader entityLoader)
    {
        if (!entityLoader.TryGetComponent(SaveKey, out var saver)) { return; }
        if (!saver.Has(RecipeIdKey)) { return; }

        var id = saver.Get(RecipeIdKey);
        CurrentRecipeId = id is null || id.Length == 0 ? null : id;
    }

    public void Save(IEntitySaver entitySaver)
    {
        if (CurrentRecipeId is null) { return; }

        entitySaver.GetComponent(SaveKey).Set(RecipeIdKey, CurrentRecipeId);
    }

    void SetCurrentRecipe(string id)
    {
        CurrentRecipeId = id;
        CurrentRecipe = Recipes.First(r => r.RecipeSpec.Id == id);
    }

}
