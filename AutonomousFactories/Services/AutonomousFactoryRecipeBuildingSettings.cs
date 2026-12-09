using ModdableTimberborn.BuildingSettings;

namespace AutonomousFactories.Services;

public readonly record struct AutonomousFactoryRecipeSettingsModel(string? RecipeId);

[BindBuildingSettings]
public class AutonomousFactoryRecipeBuildingSettings(
    ILoc t,
    RecipeSpecService recipes,
    AutonomousFactoryRecipeUi ui,
    AutonomousFactoryRecipeService recipeService
)
    : BuildingSettingsBase<AutonomousFactoryRecipeComponent, AutonomousFactoryRecipeSettingsModel>(t)
{
    public override string DescribeModel(AutonomousFactoryRecipeSettingsModel model)
    {
        if (model.RecipeId is not { Length: > 0 } id)
        {
            return t.T("LV.AF.NoRecipe");
        }

        var recipe = recipes.GetRecipe(id);
        if (recipe is null)
        {
            return t.T("LV.AF.NoRecipe");
        }

        return ui.Name(recipe);
    }

    protected override bool ApplyModel(AutonomousFactoryRecipeSettingsModel model, AutonomousFactoryRecipeComponent target)
    {
        var id = model.RecipeId is { Length: > 0 } ? model.RecipeId : null;
        if (!target.HasRecipe(id))
        {
            return false;
        }

        if (id is not null && recipeService.IsRecipeLocked(id))
        {
            return false;
        }

        target.Select(id);
        return true;
    }

    protected override AutonomousFactoryRecipeSettingsModel GetModel(AutonomousFactoryRecipeComponent duplicable)
        => new(duplicable.CurrentRecipeId);
}
