namespace TimberPipes.Services;

[BindModUpdateNotifier]
public class ModUpdateNotifier : IModUpdateNotifier2
{
    public string ModId => nameof(TimberPipes);
    public string Version => "11.5.0";
    public int VersionNumber => 115000;
    public string MessageLocKey => "LV.TPi.ModUpdate115000";
}
