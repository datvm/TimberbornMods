namespace AutonomousFactories.Components;

[AddTemplateModule2(typeof(AutonomousFactoryComponent))]
public class AutonomousFactoryRecipeComponent(AutonomousFactoryRecipeService service) : BaseComponent, IAwakableComponent, IInitializableEntity, IPersistentEntity
{
    static readonly ComponentKey SaveKey = new(nameof(AutonomousFactoryRecipeComponent));
    static readonly PropertyKey<string> RecipeIdKey = new("RecipeId");

    AutonomousFactorySpec spec = null!;

    public ImmutableArray<AutonomousFactoryRecipe> Recipes { get; private set; } = [];
    public string? CurrentRecipeId { get; private set; }
    public AutonomousFactoryRecipe? CurrentRecipe { get; private set; }
    public bool Ready { get; private set; }

    public float CurrentRecipeCycleDurationInHours
    {
        get
        {
            if (CurrentRecipe is null)
            {
                return 0f;
            }

            var factory = GetComponent<AutonomousFactoryComponent>();
            var ourPower = factory is null ? 0 : factory.PowerInput;
            return service.CraftHours(CurrentRecipe, ourPower);
        }
    }

    public void Awake()
    {
        spec = GetComponent<AutonomousFactorySpec>();
    }

    public void InitializeEntity()
    {
        Recipes = service.GetRecipeForBuildings(spec);
        var saved = CurrentRecipeId;
        CurrentRecipeId = null;
        CurrentRecipe = null;
        if (saved is not null)
        {
            Select(saved);
        }

        Ready = true;
    }

    public void Select(string? id)
    {
        if (id is null || id.Length == 0)
        {
            CurrentRecipeId = null;
            CurrentRecipe = null;
            return;
        }

        foreach (var recipe in Recipes)
        {
            if (recipe.RecipeSpec.Id != id)
            {
                continue;
            }

            CurrentRecipeId = id;
            CurrentRecipe = recipe;
            return;
        }
    }

    public void Load(IEntityLoader entityLoader)
    {
        if (!entityLoader.TryGetComponent(SaveKey, out var saver))
        {
            return;
        }

        if (!saver.Has(RecipeIdKey))
        {
            return;
        }

        var id = saver.Get(RecipeIdKey);
        CurrentRecipeId = id is null || id.Length == 0 ? null : id;
    }

    public void Save(IEntitySaver entitySaver)
    {
        entitySaver.GetComponent(SaveKey).Set(RecipeIdKey, CurrentRecipeId ?? "");
    }
}
