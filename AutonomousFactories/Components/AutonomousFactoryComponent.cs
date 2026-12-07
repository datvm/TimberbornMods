namespace AutonomousFactories.Components;

[AddTemplateModule2(typeof(AutonomousFactorySpec))]
public class AutonomousFactoryComponent(AutonomousFactoryService service)
    : BaseComponent, IAwakableComponent, IInitializableEntity, IFinishedStateListener, IPersistentEntity
{
    static readonly ComponentKey SaveKey = new(nameof(AutonomousFactoryComponent));
    static readonly PropertyKey<bool> InventoryMergedKey = new("InventoryMerged");

    AutonomousFactorySpec spec = null!;
    BlockObject block = null!;
    bool open;

    public AutonomousFactorySpec Spec => spec;
    public MechanicalNode Mechanical { get; private set; } = null!;
    public int PowerInput { get; private set; }
    public bool IsFinished => block.IsFinished;
    public ImmutableArray<AutonomousFactoryRecipe> Recipes { get; private set; } = [];
    public Inventory? Inventory { get; private set; }
    internal AutonomousFactoryGoodDisallower? Disallower { get; private set; }

    internal void AssignInventory(Inventory inventory, AutonomousFactoryGoodDisallower disallower)
    {
        Inventory = inventory;
        Disallower = disallower;
    }

    public void Awake()
    {
        spec = GetComponent<AutonomousFactorySpec>();
        block = GetComponent<BlockObject>();
        Mechanical = GetComponent<MechanicalNode>();
        var node = GetComponent<MechanicalNodeSpec>();
        PowerInput = node is null ? 0 : node.PowerInput;
    }

    public void InitializeEntity()
    {
        Recipes = service.RecipesFor(spec);
        if (block.IsFinished)
        {
            OpenInventory();
        }
    }

    public void OnEnterFinishedState() => OpenInventory();

    public void OnExitFinishedState()
    {
        if (Inventory is { Enabled: true } inventory)
        {
            inventory.Disable();
        }

        open = false;
    }

    public void OpenInventory()
    {
        if (open) { return; }

        open = true;
        if (Inventory is { } inventory)
        {
            inventory.Enable();
        }
    }

    public void Save(IEntitySaver saver) => saver.GetComponent(SaveKey).Set(InventoryMergedKey, true);

    public void Load(IEntityLoader loader)
    {
        if (loader.TryGetComponent(SaveKey, out var store)
            && store.Has(InventoryMergedKey)
            && store.Get(InventoryMergedKey))
        {
            return;
        }

        service.MigrateLegacyStock(this, loader);
    }
}
