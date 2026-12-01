namespace AutonomousFactories.Patches;

// The outside green arrows are drawn by AutonomousFactoryPortMarkerDrawer, on the approach
// tile. BuildingBeltTargetPortMarkerDrawer draws that same marker on the port cell, inside
// the footprint. Skip it. EntranceMarkerDrawer is skipped too, so a beaver entrance is not
// added and those inside arrows stay off.
[HarmonyPatch]
static class HideBeltEntranceMarkers
{
    const string DrawerType = "ConveyorBelt.Components.BuildingBeltTargetPortMarkerDrawer";

    static bool Prepare() => AccessTools.TypeByName(DrawerType) is not null;

    static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName(DrawerType), "LateUpdate");

    static bool Prefix(BaseComponent __instance) => !__instance.HasComponent<AutonomousFactorySpec>();
}

[HarmonyPatch(typeof(EntranceMarkerDrawer), nameof(EntranceMarkerDrawer.LateUpdate))]
static class HideVanillaEntranceMarker
{
    static bool Prefix(BaseComponent __instance) => !__instance.HasComponent<AutonomousFactorySpec>();
}
