namespace AutonomousFactories.Services;

[BindSingleton]
public class AutonomousFactoryInventoryInitializer(AutonomousFactoryService service)
    : IDedicatedDecoratorInitializer<AutonomousFactoryComponent, Inventory>
{
    public void Initialize(AutonomousFactoryComponent subject, Inventory decorator)
        => service.InitializeInventory(subject, decorator);
}
