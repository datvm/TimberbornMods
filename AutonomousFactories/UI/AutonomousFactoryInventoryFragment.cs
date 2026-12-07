namespace AutonomousFactories.UI;

[BindFragment]
public class AutonomousFactoryInventoryFragment(
    VisualElementLoader loader,
    InventoryRowUpdater rowUpdater
) : IEntityPanelFragment, IEntityFragmentOrder
{
    const string Visual = "Game/EntityPanel/WorkplaceInventoryFragment";

    readonly List<InformationalRow> rows = [];

    VisualElement root = null!;
    ScrollView content = null!;
    VisualElement isEmpty = null!;
    AutonomousFactoryComponent? factory;
    AutonomousFactoryRecipeComponent? recipes;
    Inventory? inventory;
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
        inventory = factory ? factory.Inventory : null;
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
        factory = null;
        recipes = null;
        inventory = null;
        shownRecipe = "";
    }

    void Fill()
    {
        content.Clear();
        rows.Clear();
        shownRecipe = recipes?.CurrentRecipeId ?? "";
        if (inventory is null)
        {
            return;
        }

        rowUpdater.AddRows(content, inventory, rows, recipes?.CurrentRecipe?.RecipeSpec);
    }

    void UpdateRows() => rowUpdater.UpdateRowsVisibility(root, isEmpty, inventory, rows);
}
