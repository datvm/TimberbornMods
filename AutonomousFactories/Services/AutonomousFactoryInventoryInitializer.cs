namespace AutonomousFactories.Services;

[BindSingleton]
public class AutonomousFactoryInputInventoryInitializer(AutonomousFactoryService service)
    : IDedicatedDecoratorInitializer<AutonomousFactoryComponent, Inventory>
{
    public void Initialize(AutonomousFactoryComponent subject, Inventory decorator)
        => service.InitializeInventory(subject, decorator, input: true);
}

[BindSingleton]
public class AutonomousFactoryOutputInventoryInitializer(AutonomousFactoryService service)
    : IDedicatedDecoratorInitializer<AutonomousFactoryComponent, Inventory>
{
    public void Initialize(AutonomousFactoryComponent subject, Inventory decorator)
        => service.InitializeInventory(subject, decorator, input: false);
}
