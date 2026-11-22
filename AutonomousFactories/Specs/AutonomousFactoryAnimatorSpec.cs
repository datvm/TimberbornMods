namespace AutonomousFactories.Specs;

public record AutonomousFactoryAnimatorSpec : ComponentSpec
{
    [Serialize]
    public ImmutableArray<string> AttachmentIds { get; init; } = [];
}
