namespace AutonomousFactories.Components;

[AddTemplateModule2(typeof(AutonomousFactorySpec))]
public class AutonomousFactoryProcessor(AutonomousFactoryService service)
    : TickableComponent, IAwakableComponent, IInitializableEntity, IFinishedStateListener, IPersistentEntity
{
    static readonly ComponentKey SaveKey = new(nameof(AutonomousFactoryProcessor));
    static readonly PropertyKey<string> RecipeIdKey = new("RecipeId");
    static readonly PropertyKey<float> ElapsedKey = new("ElapsedHours");

    AutonomousFactoryComponent factory = null!;
    string? recipeId;
    float elapsed;
    bool started;

    public string? ActiveRecipeId => recipeId;

    public bool IsCrafting => recipeId is not null;

    public float ElapsedHours => elapsed;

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

    public override void Tick() => service.Advance(factory, ref recipeId, ref elapsed);

    public void Save(IEntitySaver saver)
    {
        if (recipeId is null) { return; }

        var store = saver.GetComponent(SaveKey);
        store.Set(RecipeIdKey, recipeId);
        store.Set(ElapsedKey, elapsed);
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
    }
}
