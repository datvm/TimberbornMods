namespace AutonomousFactories.Components;

[AddTemplateModule2(typeof(AutonomousFactoryComponent))]
public class AutonomousFactoryRecipeComponent(AutonomousFactoryService service) : BaseComponent, IAwakableComponent, IInitializableEntity, IPersistentEntity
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

            return service.DurationOf(GetComponent<AutonomousFactoryComponent>(), CurrentRecipeId ?? "");
        }
    }

    public void Awake()
    {
        spec = GetComponent<AutonomousFactorySpec>();
    }

    public void InitializeEntity()
    {
        Recipes = service.RecipesFor(spec);
        Select(CurrentRecipeId);
        Ready = true;
    }

    public void Select(string? id)
    {
        AutonomousFactoryRecipe? next = null;
        if (id is { Length: > 0 })
        {
            foreach (var recipe in Recipes)
            {
                if (recipe.RecipeSpec.Id != id)
                {
                    continue;
                }

                next = recipe;
                break;
            }
        }

        CurrentRecipeId = next?.RecipeSpec.Id;
        CurrentRecipe = next;
        service.OnRecipeSelected(GetComponent<AutonomousFactoryComponent>(), next?.RecipeSpec);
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
