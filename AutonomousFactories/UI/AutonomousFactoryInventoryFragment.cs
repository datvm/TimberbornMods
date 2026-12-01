namespace AutonomousFactories.UI;

[BindFragment]
public class AutonomousFactoryInventoryFragment(
    VisualElementLoader loader,
    InventoryRowUpdater rowUpdater
) : IEntityPanelFragment, IEntityFragmentOrder
{
    const string Visual = "Game/EntityPanel/WorkplaceInventoryFragment";

    readonly List<InformationalRow> rows = [];
    readonly List<Inventory> rowInventories = [];

    VisualElement root = null!;
    ScrollView content = null!;
    VisualElement isEmpty = null!;
    AutonomousFactoryComponent? factory;
    AutonomousFactoryRecipeComponent? recipes;
    string shownRecipe = "";

    public int Order => -20;
    public VisualElement Fragment => root;

    public VisualElement InitializeFragment()
    {
        root = loader.LoadVisualElement(Visual);
        content = root.Q<ScrollView>("Content");
        isEmpty = root.Q<VisualElement>("IsEmpty");
        root.ToggleDisplayStyle(false);
        return root;
    }

    public void ShowFragment(BaseComponent entity)
    {
        factory = entity.GetComponent<AutonomousFactoryComponent>();
        recipes = entity.GetComponent<AutonomousFactoryRecipeComponent>();
        shownRecipe = "\0";
        if (factory)
        {
            Fill();
        }

        UpdateRows();
    }

    public void UpdateFragment()
    {
        if (factory is null || !factory)
        {
            root.ToggleDisplayStyle(false);
            return;
        }

        var id = recipes?.CurrentRecipeId ?? "";
        if (id != shownRecipe)
        {
            Fill();
        }

        UpdateRows();
    }

    public void ClearFragment()
    {
        content.Clear();
        rows.Clear();
        rowInventories.Clear();
        factory = null;
        recipes = null;
        shownRecipe = "";
    }

    void Fill()
    {
        content.Clear();
        rows.Clear();
        rowInventories.Clear();
        shownRecipe = recipes?.CurrentRecipeId ?? "";
        var spec = recipes?.CurrentRecipe?.RecipeSpec;
        Add(factory!.Input, spec);
        Add(factory.Output, spec);
    }

    void Add(Inventory? inventory, RecipeSpec? spec)
    {
        if (inventory is null)
        {
            return;
        }

        var start = rows.Count;
        rowUpdater.AddRows(content, inventory, rows, spec);
        for (var i = start; i < rows.Count; i++)
        {
            rowInventories.Add(inventory);
        }
    }

    void UpdateRows()
    {
        var input = factory?.Input;
        var output = factory?.Output;
        if (input is not { Enabled: true } && output is not { Enabled: true })
        {
            root.ToggleDisplayStyle(false);
            return;
        }

        root.ToggleDisplayStyle(true);
        var any = false;
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var inventory = rowInventories[i];
            if (inventory.Enabled && ShouldShow(inventory, row.GoodId))
            {
                row.ShowUpdated();
                any = true;
            }
            else
            {
                row.Hide();
            }
        }

        isEmpty.ToggleDisplayStyle(!any);
    }

    static bool ShouldShow(Inventory inventory, string goodId)
    {
        return inventory.LimitedAmount(goodId) > 0 || inventory.AmountInStock(goodId) > 0;
    }
}
