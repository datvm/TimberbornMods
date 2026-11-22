namespace TimberPipes.Components;

public readonly record struct PipeBuildingFace(
    ExtractionPortId Id,
    IBuildingPipeConnection? Fill,
    IBuildingPipeConnection? Extract)
{
    public bool CanFill => Fill is not null;
    public bool CanExtract => Extract is not null;
}
