namespace AutonomousFactories.Services;

public record AutonomousFactoryRecipe(RecipeSpec RecipeSpec)
{
    public int Power { get; init; }
    public bool InvolvesLiquid { get; init; }
}

public readonly record struct RecipeWithBuilding(RecipeSpec Recipe, Blueprint Blueprint);