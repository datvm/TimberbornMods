namespace AutonomousFactories.Services;

public readonly record struct AutonomousSlots(int Belts, int Pipes)
{
    public static implicit operator AutonomousSlots(AutonomousSlotsSpec spec) => new(spec.Belt, spec.Pipe);
}

public readonly record struct AutonomousRecipeOutputs(bool Belt, int Pipes);

public readonly record struct AutonomousBuildingSlots(AutonomousSlots Inputs, AutonomousSlots Outputs);

public readonly record struct AutonomousRecipeSlots(AutonomousSlots Inputs, AutonomousRecipeOutputs Outputs);

public class EditableAutonomousRecipeSlots
{
    public readonly EditableAutonomousSlots Inputs = new();
    public bool OutputBelt { get; set; }
    public int OutputPipes { get; set; }

    public static implicit operator AutonomousRecipeSlots(EditableAutonomousRecipeSlots slots) => new(
        new(slots.Inputs.Belts, slots.Inputs.Pipes),
        new(slots.OutputBelt, slots.OutputPipes)
    );

}

public class EditableAutonomousSlots
{
    public int Belts { get; set; }
    public int Pipes { get; set; }
}

public enum GoodSlotType
{
    Unknown,
    Belt,
    Pipe,
}