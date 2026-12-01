namespace AutonomousFactories;

public class MConfigs : BaseModdableTimberbornAttributeConfiguration, IHarmonyPatchAll
{
    public override ConfigurationContext AvailableContexts => ConfigurationContext.Game;

    public override void Configure(Configurator configurator, ConfigurationContext context)
    {
        base.Configure(configurator, context);
        if (!context.IsGameContext()) { return; }

        configurator.MultiBind<TemplateModule>().ToProvider<AutonomousFactoryTemplateModule>().AsSingleton();
    }

    class AutonomousFactoryTemplateModule(
        AutonomousFactoryInputInventoryInitializer input,
        AutonomousFactoryOutputInventoryInitializer output
    ) : IProvider<TemplateModule>
    {
        public TemplateModule Get()
        {
            var builder = new TemplateModule.Builder();
            builder.AddDedicatedDecorator(input);
            builder.AddDedicatedDecorator(output);
            builder.AddDecorator<AutonomousFactoryAnimator, ParticlesCache>();
            return builder.Build();
        }
    }
}
