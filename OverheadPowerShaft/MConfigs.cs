namespace OverheadPowerShaft;

[Context("Game")]
class MGameConfig : Configurator
{
    public override void Configure()
    {
        Bind<OverheadShaftModel>().AsTransient();

        MultiBind<TemplateModule>().ToProvider(() =>
        {
            TemplateModule.Builder builder = new();
            builder.AddDecorator<OverheadShaftSpec, OverheadShaftModel>();
            return builder.Build();
        }).AsSingleton();
    }
}
