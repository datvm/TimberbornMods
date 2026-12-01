namespace AutonomousFactories.Components;

[AddTemplateModule2(typeof(AutonomousFactorySpec))]
public class AutonomousFactoryComponent(AutonomousFactoryService service)
    : BaseComponent, IAwakableComponent, IInitializableEntity, IFinishedStateListener
{
    AutonomousFactorySpec spec = null!;
    BlockObject block = null!;
    bool open;

    public AutonomousFactorySpec Spec => spec;
    public MechanicalNode Mechanical { get; private set; } = null!;
    public int PowerInput { get; private set; }
    public bool IsFinished => block.IsFinished;
    public ImmutableArray<AutonomousFactoryRecipe> Recipes { get; private set; } = [];
    public Inventory? Input { get; private set; }
    public Inventory? Output { get; private set; }

    public void AssignInput(Inventory inventory) => Input = inventory;

    public void AssignOutput(Inventory inventory) => Output = inventory;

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
            OpenInventories();
        }
    }

    public void OnEnterFinishedState() => OpenInventories();

    public void OnExitFinishedState()
    {
        Close(Input);
        Close(Output);
        open = false;
    }

    public void OpenInventories()
    {
        if (open) { return; }

        open = true;
        if (Input is { } input) { input.Enable(); }
        if (Output is { } output) { output.Enable(); }
    }

    static void Close(Inventory? inventory)
    {
        if (inventory is not { Enabled: true }) { return; }

        inventory.Disable();
    }
}
