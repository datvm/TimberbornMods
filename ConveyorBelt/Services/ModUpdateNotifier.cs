namespace ConveyorBelt.Services;

[BindModUpdateNotifier]
public class ModUpdateNotifier : IModUpdateNotifier2
{
    public string ModId => nameof(ConveyorBelt);
    public string Version => "11.5.0";
    public int VersionNumber => 115000;
    public string MessageLocKey => "LV.CBlt.ModUpdate115000";
}
