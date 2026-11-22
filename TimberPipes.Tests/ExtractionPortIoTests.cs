namespace TimberPipes.Tests;

public class ExtractionPortIoTests
{
    static readonly ExtractionPortId Up = new(new(0, 0, 0), Direction3D.Up);
    static readonly ExtractionPortId Down = new(new(0, 0, 0), Direction3D.Down);

    [Fact]
    public void OpenInFaceOffersFillOnly()
    {
        var offer = ExtractionPortIo.Offer(PipePortState.Open, fillConnects: true, extractConnects: false);
        Assert.True(offer.Fill);
        Assert.False(offer.Extract);
    }

    [Fact]
    public void OpenOutFaceOffersExtractOnly()
    {
        var offer = ExtractionPortIo.Offer(PipePortState.Open, fillConnects: false, extractConnects: true);
        Assert.False(offer.Fill);
        Assert.True(offer.Extract);
    }

    [Fact]
    public void ValveFaceKeepsItsSingleJob()
    {
        var output = ExtractionPortIo.Offer(PipePortState.OpenOut, fillConnects: true, extractConnects: true);
        var input = ExtractionPortIo.Offer(PipePortState.OpenIn, fillConnects: true, extractConnects: true);
        Assert.True(output.Fill);
        Assert.False(output.Extract);
        Assert.False(input.Fill);
        Assert.True(input.Extract);
    }

    [Fact]
    public void OpenFaceCannotEnableBoth()
    {
        var offer = ExtractionPortIo.Offer(PipePortState.Open, fillConnects: true, extractConnects: true);
        Assert.True(offer.Fill);
        Assert.True(offer.Extract);

        var choice = new ExtractionPortChoice(Up, ExtractionPortJob.None, null);
        choice = ExtractionPortIo.Choose(choice, ExtractionPortJob.Fill, null);
        choice = ExtractionPortIo.Choose(choice, ExtractionPortJob.Extract, "Water");

        Assert.Equal(ExtractionPortJob.Extract, choice.Job);
        Assert.Equal("Water", choice.GoodId);
        var enabled = ExtractionPortIo.Enabled(choice.Job);
        Assert.False(enabled.Fill);
        Assert.True(enabled.Extract);
    }

    [Fact]
    public void TwoFacesFillAndExtractTogether()
    {
        ExtractionPortChoice[] choices =
        [
            new(Up, ExtractionPortJob.Fill, null),
            new(Down, ExtractionPortJob.Extract, "Badwater"),
        ];

        Assert.True(ExtractionPortIo.AllowsFillAndExtractTogether(choices));
    }

    [Fact]
    public void SameFaceTwiceIsNotTogether()
    {
        ExtractionPortChoice[] choices =
        [
            new(Up, ExtractionPortJob.Fill, null),
            new(Up, ExtractionPortJob.Extract, "Water"),
        ];

        Assert.False(ExtractionPortIo.AllowsFillAndExtractTogether(choices));
    }

    [Fact]
    public void OldSaveMapsOntoSplitFaces()
    {
        ExtractionPortFace[] faces =
        [
            new(Down, PipePortState.OpenIn),
            new(Up, PipePortState.OpenOut),
        ];

        var choices = ExtractionPortIo.Migrate(faces, inletEnabled: true, outletEnabled: true, outletGoodId: "Water");

        Assert.Equal(ExtractionPortJob.Fill, choices.Single(choice => choice.Id == Up).Job);
        var extract = choices.Single(choice => choice.Id == Down);
        Assert.Equal(ExtractionPortJob.Extract, extract.Job);
        Assert.Equal("Water", extract.GoodId);
    }

    [Fact]
    public void OpenFaceOldSaveDoesNotEnableBoth()
    {
        ExtractionPortFace[] faces = [new(Up, PipePortState.Open)];

        var choices = ExtractionPortIo.Migrate(faces, inletEnabled: true, outletEnabled: true, outletGoodId: "Water");

        Assert.Empty(choices);
    }

    [Fact]
    public void OpenFaceSingleOldJobStaysOne()
    {
        ExtractionPortFace[] faces = [new(Up, PipePortState.Open)];

        var fill = ExtractionPortIo.Migrate(faces, inletEnabled: true, outletEnabled: false, outletGoodId: "Water");
        Assert.Equal(ExtractionPortJob.Fill, Assert.Single(fill).Job);

        var extract = ExtractionPortIo.Migrate(faces, inletEnabled: false, outletEnabled: true, outletGoodId: "Water");
        var only = Assert.Single(extract);
        Assert.Equal(ExtractionPortJob.Extract, only.Job);
        Assert.Equal("Water", only.GoodId);
    }

    [Fact]
    public void ChoiceRoundTrips()
    {
        var choice = new ExtractionPortChoice(new(new(1, -2, 3), Direction3D.Right), ExtractionPortJob.Extract, "Badwater");
        Assert.True(ExtractionPortIo.TryDecode(ExtractionPortIo.Encode(choice), out var decoded));
        Assert.Equal(choice, decoded);
    }

    [Fact]
    public void ValveOutputEndStaysOutput()
    {
        Assert.True(ExtractionPortIo.OutputLook(canFill: true, canExtract: false, ExtractionPortJob.None));
        Assert.True(ExtractionPortIo.OutputLook(canFill: true, canExtract: false, ExtractionPortJob.Fill));
        var visual = ValvePipeIo.BuildingVisual(true, false, upIsOutput: true, downIsOutput: false);
        Assert.Equal(0f, visual?.Yaw);
        Assert.True(visual?.RingNearBend);
    }

    [Fact]
    public void ExtractEndIsNotAnOutput()
    {
        Assert.False(ExtractionPortIo.OutputLook(canFill: false, canExtract: true, ExtractionPortJob.None));
        Assert.False(ExtractionPortIo.OutputLook(canFill: true, canExtract: true, ExtractionPortJob.Extract));
        Assert.False(ExtractionPortIo.OutputLook(canFill: true, canExtract: true, ExtractionPortJob.None));
        var output = ExtractionPortIo.OutputLook(canFill: false, canExtract: true, ExtractionPortJob.Extract);
        var visual = ValvePipeIo.BuildingVisual(true, false, output, downIsOutput: false);
        Assert.Equal(0f, visual?.Yaw);
        Assert.False(visual?.RingNearBend);
    }

    [Fact]
    public void ChosenFillOnOpenEndIsOutput()
    {
        Assert.True(ExtractionPortIo.OutputLook(canFill: true, canExtract: true, ExtractionPortJob.Fill));
    }
}
