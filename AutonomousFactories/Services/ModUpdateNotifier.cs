namespace AutonomousFactories.Services;

[BindModUpdateNotifier]
public class ModUpdateNotifier : IModUpdateNotifier2
{
    public string ModId => nameof(AutonomousFactories);
    public string Version => "11.0.0";
    public int VersionNumber => 110000;
    public string MessageLocKey => "";
}
