namespace AutonomousFactories.Components;

[AddTemplateModule2(typeof(AutonomousFactorySpec))]
public class AutonomousFactoryProcessor(AutonomousFactoryService service)
    : TickableComponent, IAwakableComponent, IInitializableEntity, IFinishedStateListener, IPersistentEntity
{
    static readonly ComponentKey SaveKey = new(nameof(AutonomousFactoryProcessor));
    static readonly PropertyKey<string> RecipeIdKey = new("RecipeId");
    static readonly PropertyKey<float> ElapsedKey = new("ElapsedHours");
    static readonly PropertyKey<float> CraftHoursKey = new("CraftHours");

    AutonomousFactoryComponent factory = null!;
    string? recipeId;
    float elapsed;
    float craftHours;
    bool started;

    public string? ActiveRecipeId => recipeId;

    public bool IsCrafting => recipeId is not null;

    public float ElapsedHours => elapsed;

    public float CraftHours => craftHours;

    public void Awake()
    {
        factory = GetComponent<AutonomousFactoryComponent>();
        DisableComponent();
    }

    public void InitializeEntity()
    {
        if (recipeId is not null && !service.HasRecipe(factory.Spec, recipeId))
        {
            recipeId = null;
            elapsed = 0f;
            craftHours = 0f;
        }
        else if (recipeId is not null && craftHours <= 0f)
        {
            craftHours = service.DurationOf(factory, recipeId);
        }

        started = true;
        if (factory.IsFinished)
        {
            factory.OpenInventories();
            EnableComponent();
        }
    }

    public void OnEnterFinishedState()
    {
        factory.OpenInventories();
        if (started) { EnableComponent(); }
    }

    public void OnExitFinishedState() => DisableComponent();

    public override void Tick() => service.Advance(factory, ref recipeId, ref elapsed, ref craftHours);

    public void Save(IEntitySaver saver)
    {
        if (recipeId is null) { return; }

        var store = saver.GetComponent(SaveKey);
        store.Set(RecipeIdKey, recipeId);
        store.Set(ElapsedKey, elapsed);
        store.Set(CraftHoursKey, craftHours);
    }

    public void Load(IEntityLoader loader)
    {
        if (!loader.TryGetComponent(SaveKey, out var store)) { return; }
        if (!store.Has(RecipeIdKey)) { return; }

        var id = store.Get(RecipeIdKey);
        recipeId = id is null || id.Length == 0 ? null : id;
        if (store.Has(ElapsedKey))
        {
            elapsed = store.Get(ElapsedKey);
        }

        if (store.Has(CraftHoursKey))
        {
            craftHours = store.Get(CraftHoursKey);
        }
    }
}
