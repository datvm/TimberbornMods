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

    class AutonomousFactoryTemplateModule(AutonomousFactoryInventoryInitializer inventory)
        : IProvider<TemplateModule>
    {
        public TemplateModule Get()
        {
            var builder = new TemplateModule.Builder();
            builder.AddDedicatedDecorator(inventory);
            builder.AddDecorator<AutonomousFactoryAnimator, ParticlesCache>();
            return builder.Build();
        }
    }
}
