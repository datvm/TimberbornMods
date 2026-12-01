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
    public void OpenFaceOffersBothJobsButKeepsOnlyTheLast()
    {
        var offer = ExtractionPortIo.Offer(PipePortState.Open, fillConnects: true, extractConnects: true);
        Assert.True(offer.Fill);
        Assert.True(offer.Extract);

        var choice = new ExtractionPortChoice(Up, ExtractionPortJob.None, null);
        choice = ExtractionPortIo.Choose(choice, ExtractionPortJob.Fill, null);
        Assert.Equal(ExtractionPortJob.Fill, choice.Job);

        choice = ExtractionPortIo.Choose(choice, ExtractionPortJob.Extract, "Water");
        Assert.Equal(ExtractionPortJob.Extract, choice.Job);
        Assert.False(ExtractionPortIo.HasFill(choice.Job));
        Assert.Equal("Water", choice.GoodId);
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
    public void OpenFaceOldSaveLoadsAsNeither()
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
    public void BothJobsOnOpenFaceLoadAsNeither()
    {
        Assert.Equal(
            ExtractionPortJob.None,
            ExtractionPortIo.SingleJob(fill: true, extract: true, canFill: true, canExtract: true));
    }

    [Fact]
    public void BothJobsOnOneEndedFaceKeepThatEnd()
    {
        Assert.Equal(
            ExtractionPortJob.Fill,
            ExtractionPortIo.SingleJob(fill: true, extract: true, canFill: true, canExtract: false));
        Assert.Equal(
            ExtractionPortJob.Extract,
            ExtractionPortIo.SingleJob(fill: true, extract: true, canFill: false, canExtract: true));
    }

    [Fact]
    public void IllegalSavedJobLoadsAsNeither()
    {
        Assert.Equal(
            ExtractionPortJob.None,
            ExtractionPortIo.LegalJob(ExtractionPortJob.Extract, canFill: true, canExtract: false));
        Assert.Equal(
            ExtractionPortJob.Fill,
            ExtractionPortIo.LegalJob(ExtractionPortJob.Fill, canFill: true, canExtract: true));
    }

    [Fact]
    public void ShownGoodReplacesUnknownId()
    {
        Assert.Equal("Water", ExtractionPortIo.ShownGood("Extract", ["Water", "Badwater"]));
        Assert.Equal("Badwater", ExtractionPortIo.ShownGood("Badwater", ["Water", "Badwater"]));
        Assert.Null(ExtractionPortIo.ShownGood("Extract", []));
    }

    [Fact]
    public void BothJobsOnOneFaceLoadAsNeither()
    {
        ExtractionPortChoice[] choices =
        [
            new(Up, ExtractionPortJob.Fill, null),
            new(Up, ExtractionPortJob.Extract, "Water"),
        ];

        var collapsed = ExtractionPortIo.Collapse(choices);
        Assert.DoesNotContain(collapsed, choice => ExtractionPortIo.HasFill(choice.Job) || ExtractionPortIo.HasExtract(choice.Job));
    }

    [Fact]
    public void FillOnFirstFaceDisablesFillOnSecond()
    {
        FaceJobOffer[] offers = [new(Up, true, true), new(Down, true, true)];
        ExtractionPortChoice[] choices =
        [
            new(Up, ExtractionPortJob.Fill, null),
            new(Down, ExtractionPortJob.Fill, null),
        ];

        var views = ExtractionPortIo.Views(offers, choices);

        Assert.True(views[0].ShowFill);
        Assert.True(views[0].FillOn);
        Assert.True(views[0].FillEnabled);
        Assert.True(views[1].ShowFill);
        Assert.False(views[1].FillOn);
        Assert.False(views[1].FillEnabled);
    }

    [Fact]
    public void ExtractOnFirstFaceDisablesExtractOnSecond()
    {
        FaceJobOffer[] offers = [new(Up, true, true), new(Down, true, true)];
        ExtractionPortChoice[] choices =
        [
            new(Up, ExtractionPortJob.Extract, "Water"),
            new(Down, ExtractionPortJob.Extract, "Badwater"),
        ];

        var views = ExtractionPortIo.Views(offers, choices);

        Assert.True(views[0].ExtractOn);
        Assert.True(views[0].ExtractEnabled);
        Assert.False(views[1].ExtractOn);
        Assert.False(views[1].ExtractEnabled);
        Assert.True(views[1].ShowExtract);
    }

    [Fact]
    public void UncheckingFillReenablesTheOtherFace()
    {
        FaceJobOffer[] offers = [new(Up, true, true), new(Down, true, true)];
        ExtractionPortChoice[] filled = [new(Up, ExtractionPortJob.Fill, null)];
        var on = ExtractionPortIo.Views(offers, filled);
        Assert.False(on[1].FillEnabled);

        var off = ExtractionPortIo.Views(offers, []);
        Assert.False(off[0].FillOn);
        Assert.True(off[0].FillEnabled);
        Assert.False(off[1].FillOn);
        Assert.True(off[1].FillEnabled);
    }

    [Fact]
    public void FillOnlyFaceOmitsExtract()
    {
        FaceJobOffer[] offers = [new(Up, true, false), new(Down, false, true)];
        var views = ExtractionPortIo.Views(offers, []);

        Assert.True(views[0].ShowFill);
        Assert.False(views[0].ShowExtract);
        Assert.False(views[1].ShowFill);
        Assert.True(views[1].ShowExtract);
    }

    [Fact]
    public void SavedFillOnBothFacesKeepsTheFirst()
    {
        ExtractionPortChoice[] choices =
        [
            new(Up, ExtractionPortJob.Fill, null),
            new(Down, ExtractionPortJob.Fill | ExtractionPortJob.Extract, "Water"),
        ];

        var collapsed = ExtractionPortIo.Collapse(choices);

        Assert.Equal(ExtractionPortJob.Fill, Assert.Single(collapsed, choice => choice.Id == Up).Job);
        Assert.DoesNotContain(collapsed, choice => choice.Id == Down && ExtractionPortIo.HasExtract(choice.Job));
        Assert.DoesNotContain(collapsed, choice => choice.Id == Down && ExtractionPortIo.HasFill(choice.Job));
    }

    [Fact]
    public void CollapseKeepsDifferentFaces()
    {
        ExtractionPortChoice[] choices =
        [
            new(Up, ExtractionPortJob.Fill, null),
            new(Down, ExtractionPortJob.Extract, "Badwater"),
        ];

        var collapsed = ExtractionPortIo.Collapse(choices);
        Assert.Equal(ExtractionPortJob.Fill, collapsed.Single(choice => choice.Id == Up).Job);
        var extract = collapsed.Single(choice => choice.Id == Down);
        Assert.Equal(ExtractionPortJob.Extract, extract.Job);
        Assert.Equal("Badwater", extract.GoodId);
    }

    [Fact]
    public void CheckingFillClearsExtractOnTheSameFace()
    {
        var current = new ExtractionPortChoice(Up, ExtractionPortJob.Extract, "Water");
        var next = ExtractionPortIo.WithFill(current, true);

        Assert.Equal(ExtractionPortJob.Fill, next.Job);
        Assert.False(ExtractionPortIo.HasExtract(next.Job));

        FaceJobOffer[] offers = [new(Up, true, true), new(Down, true, true)];
        var views = ExtractionPortIo.Views(offers, [next]);
        Assert.True(views[0].FillOn);
        Assert.False(views[0].ExtractOn);
        Assert.True(views[0].ExtractEnabled);
        Assert.False(views[1].FillOn);
        Assert.False(views[1].FillEnabled);
        Assert.False(views[1].ExtractOn);
        Assert.True(views[1].ExtractEnabled);
        Assert.True(views[1].ShowExtract);
    }

    [Fact]
    public void CheckingExtractClearsFillOnTheSameFace()
    {
        var current = new ExtractionPortChoice(Up, ExtractionPortJob.Fill, null);
        var next = ExtractionPortIo.WithExtract(current, true, "Badwater");

        Assert.Equal(ExtractionPortJob.Extract, next.Job);
        Assert.Equal("Badwater", next.GoodId);
        Assert.False(ExtractionPortIo.HasFill(next.Job));
    }

    [Fact]
    public void UncheckingLeavesTheOtherOff()
    {
        var filled = ExtractionPortIo.WithFill(new(Up, ExtractionPortJob.Fill, null), false);
        Assert.Equal(ExtractionPortJob.None, filled.Job);

        var extracted = ExtractionPortIo.WithExtract(new(Up, ExtractionPortJob.Extract, "Water"), false, null);
        Assert.Equal(ExtractionPortJob.None, extracted.Job);
        Assert.False(ExtractionPortIo.HasFill(extracted.Job));
    }

    [Fact]
    public void FillClickLeavesExtractOnTheOtherFace()
    {
        var filled = ExtractionPortIo.WithFill(new(Up, ExtractionPortJob.None, null), true);
        ExtractionPortChoice[] choices =
        [
            filled,
            new(Down, ExtractionPortJob.Extract, "Badwater"),
        ];
        FaceJobOffer[] offers = [new(Up, true, true), new(Down, true, true)];

        var views = ExtractionPortIo.Views(offers, choices);

        Assert.True(views[0].FillOn);
        Assert.False(views[0].ExtractOn);
        Assert.False(views[0].ExtractEnabled);
        Assert.True(views[1].ExtractOn);
        Assert.True(views[1].ExtractEnabled);
        Assert.True(views[1].ShowExtract);
        Assert.False(views[1].FillOn);
        Assert.False(views[1].FillEnabled);
    }

    [Fact]
    public void SavedBothOnFillOnlyFaceKeepsFill()
    {
        FaceJobOffer[] faces = [new(Up, true, false)];
        var collapsed = ExtractionPortIo.Collapse(
            [new(Up, ExtractionPortJob.Fill | ExtractionPortJob.Extract, "Water")],
            faces);

        var only = Assert.Single(collapsed);
        Assert.Equal(ExtractionPortJob.Fill, only.Job);
        Assert.False(ExtractionPortIo.HasExtract(only.Job));
    }

    [Fact]
    public void OpenFaceKeepsBothFlagsForTheFaceRule()
    {
        FaceJobOffer[] faces = [new(Up, true, true)];
        var collapsed = ExtractionPortIo.Collapse(
            [new(Up, ExtractionPortJob.Fill | ExtractionPortJob.Extract, "Water")],
            faces);

        var only = Assert.Single(collapsed);
        Assert.Equal(ExtractionPortJob.Fill | ExtractionPortJob.Extract, only.Job);
        Assert.Equal(
            ExtractionPortJob.None,
            ExtractionPortIo.LegalJob(only.Job, canFill: true, canExtract: true));
        Assert.Equal(
            ExtractionPortJob.Fill,
            ExtractionPortIo.LegalJob(only.Job, canFill: true, canExtract: false));
    }

    [Fact]
    public void SavedBothShowsNeitherWhenTheFaceAllowsBoth()
    {
        FaceJobOffer[] offers = [new(Up, true, true), new(Down, true, true)];
        ExtractionPortChoice[] choices = [new(Up, ExtractionPortJob.Fill | ExtractionPortJob.Extract, "Extract")];

        var views = ExtractionPortIo.Views(offers, choices);

        Assert.False(views[0].FillOn);
        Assert.False(views[0].ExtractOn);
        Assert.True(views[0].FillEnabled);
        Assert.True(views[0].ExtractEnabled);
        Assert.True(views[1].FillEnabled);
        Assert.True(views[1].ExtractEnabled);
    }
}
