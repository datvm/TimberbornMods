namespace AutonomousFactories.ModdableRecipes;

[MultiBind(typeof(IRecipeLockerProvider))]
class ModdableRecipeLockerProvider(
    ModdableRecipeLockService locker,
    EventBus eb,
    EntityRegistry entities
) : IRecipeLockerProvider, ILoadableSingleton, IUnloadableSingleton
{
    public void Load()
    {
        eb.Register(this);
        UnselectLocked();
    }

    public void Unload()
    {
        eb.Unregister(this);
    }

    public bool IsRecipeLocked(string recipeId) => locker.IsLocked(recipeId, out _);

    [OnEvent]
    public void OnLocked(ModdableRecipeLockedEvent e) => Unselect(e.RecipeId);

    void UnselectLocked()
    {
        foreach (var entity in entities.Entities)
        {
            var recipes = entity.GetComponent<AutonomousFactoryRecipeComponent>();
            if (!recipes || recipes.CurrentRecipeId is not { } id)
            {
                continue;
            }

            if (!locker.IsLocked(id, out _))
            {
                continue;
            }

            recipes.Select(null);
        }
    }

    void Unselect(string id)
    {
        foreach (var entity in entities.Entities)
        {
            var recipes = entity.GetComponent<AutonomousFactoryRecipeComponent>();
            if (!recipes || recipes.CurrentRecipeId != id)
            {
                continue;
            }

            recipes.Select(null);
        }
    }
}
