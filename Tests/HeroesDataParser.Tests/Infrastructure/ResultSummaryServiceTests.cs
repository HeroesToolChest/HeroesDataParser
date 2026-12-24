using Spectre.Console;

namespace HeroesDataParser.Infrastructure.Tests;

[TestClass]
public class ResultSummaryServiceTests
{
    private readonly ILogger<ResultSummaryService> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly TestConsole _console;
    private readonly RootOptions _rootOptions;

    public ResultSummaryServiceTests()
    {
        _logger = Substitute.For<ILogger<ResultSummaryService>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _rootOptions = new RootOptions();
        _options.Value.Returns(_rootOptions);
        _console = new TestConsole();
        _console.Profile.Width = 120;
    }

    [TestMethod]
    public void HasFailuresAndHasWarnings_NothingAdded_ReturnsFalse()
    {
        // arrange
        ResultSummaryService service = CreateService();

        // act & assert
        service.HasFailures.Should().BeFalse();
        service.HasWarnings.Should().BeFalse();
    }

    [TestMethod]
    [DataRow(91, 5, 3, 10, false, false, DisplayName = "nothing missing")]
    [DataRow(90, 5, 3, 10, false, true, DisplayName = "an item not parsed")]
    [DataRow(0, 5, 3, 10, true, true, DisplayName = "no items parsed")]
    [DataRow(91, 4, 3, 10, true, false, DisplayName = "a data file not written")]
    [DataRow(91, 5, 2, 10, true, false, DisplayName = "a gamestrings file not written")]
    [DataRow(91, 5, 3, 9, false, true, DisplayName = "an image not written")]
    [DataRow(91, 5, 3, 0, true, true, DisplayName = "no images written")]
    [DataRow(90, 4, 3, 10, true, true, DisplayName = "an item not parsed and a data file not written")]
    public void HasFailuresAndHasWarnings_Counts_ReturnsExpected(int parsed, int jsonDataFiles, int gameStringFiles, int imageFiles, bool expectedFailures, bool expectedWarnings)
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.AddSummaryDataItem("HeroData", parsed, 91, StormLocale.ENUS);
        service.JsonDataFilesWritten = jsonDataFiles;
        service.JsonDataFilesTotal = 5;
        service.GameStringFilesWritten = gameStringFiles;
        service.GameStringFilesTotal = 3;
        service.ImageFilesWritten = imageFiles;
        service.ImageFilesTotal = 10;

        // act & assert
        service.HasFailures.Should().Be(expectedFailures);
        service.HasWarnings.Should().Be(expectedWarnings);
    }

    [TestMethod]
    [DataRow(15, false)]
    [DataRow(14, true)]
    public void HasFailures_MapNotParsed_ReturnsTrue(int parsedMaps, bool expected)
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.AddSummaryDataItem("HeroData", 90, 91, StormLocale.ENUS, "Cursed Hollow");
        service.AddSummaryDataItem(Constants.MapDataSummaryName, parsedMaps, 15, StormLocale.ENUS);

        // act & assert
        service.HasFailures.Should().Be(expected);
        service.HasWarnings.Should().BeTrue();
    }

    [TestMethod]
    public void HasFailures_NothingParsedForOneOfTheDataTypes_ReturnsTrue()
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.AddSummaryDataItem("HeroData", 91, 91, StormLocale.ENUS);
        service.AddSummaryDataItem("UnitData", 0, 5, StormLocale.ENUS);

        // act & assert
        service.HasFailures.Should().BeTrue();
    }

    [TestMethod]
    public void PrintSummary_NotCancelledAllDataParsed_ShowsAllDataParsedSuccessfully()
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.AddSummaryDataItem("HeroData", 91, 91, StormLocale.ENUS);

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("All data parsed successfully");
        _console.Output.Should().NotContain("Cancelled");
    }

    [TestMethod]
    public void PrintSummary_CancelledAllDataParsed_ShowsCancelledInsteadOfAllDataParsed()
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.AddSummaryDataItem("HeroData", 91, 91, StormLocale.ENUS);
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("Cancelled, the run did not finish");
        _console.Output.Should().Contain("The data parsed before the cancel was successful");
        _console.Output.Should().NotContain("All data parsed successfully");
    }

    [TestMethod]
    public void PrintSummary_CancelledWithNoData_ShowsCancelled()
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("Cancelled, the run did not finish");
    }

    [TestMethod]
    public void PrintSummary_CancelledWithUnparsedData_StillShowsUnsuccessfulDataParsing()
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.AddSummaryDataItem("HeroData", 90, 91, StormLocale.ENUS);
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("Cancelled, the run did not finish");
        _console.Output.Should().Contain("Has unsuccessful data parsing");
    }

    [TestMethod]
    public void PrintSummary_CancelledWithUnwrittenImages_ShowsNotAllImagesWritten()
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.AddSummaryImageItem("heroes", 1, 10);
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("Not all images were written");
        _console.Output.Should().Contain("(9 skipped)");
        _console.Output.Should().NotContain("Has unsuccessful image parsing");
    }

    [TestMethod]
    public void PrintSummary_CancelledWithFailedImages_CountsFailuresApartFromSkipped()
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.AddSummaryImageItem("heroes", 148, 734, failedCount: 3);
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("Not all images were written");
        _console.Output.Should().Contain("(583 skipped, 3 failed)");
    }

    [TestMethod]
    public void PrintSummary_NotCancelledWithUnwrittenImages_ShowsUnsuccessfulImageParsing()
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.AddSummaryImageItem("heroes", 1, 10);

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("Has unsuccessful image parsing");
        _console.Output.Should().NotContain("Not all images were written");
    }

    [TestMethod]
    public void PrintSummary_NotCancelled_FileCountsShownAsComplete()
    {
        // arrange
        EmitColors();
        ResultSummaryService service = CreateService();
        service.JsonDataFilesWritten = 2;
        service.JsonDataFilesTotal = 2;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("Files Written:");
        _console.Output.Should().Contain("2/2");

        // colored, so the count is not plain text right after the bracket
        _console.Output.Should().NotContain(": [2/2]");
    }

    [TestMethod]
    public void PrintSummary_NotCancelledWithFailedFiles_FileCountsShowWarning()
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.JsonDataFilesWritten = 2;
        service.JsonDataFilesTotal = 3;
        service.GameStringFilesWritten = 4;
        service.GameStringFilesTotal = 5;
        service.AddSummaryImageItem("heroportraits", 1, 10);
        service.ImageFilesWritten = 1;
        service.ImageFilesTotal = 10;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("Files Written:");
        _console.Output.Should().Contain("data: [⚠️  2/3]");
        _console.Output.Should().Contain("gamestrings: [⚠️  4/5]");
        _console.Output.Should().Contain("images: [⚠️  1/10]");
    }

    [TestMethod]
    public void PrintSummary_Cancelled_FileCountsNotShownAsComplete()
    {
        // arrange
        EmitColors();
        ResultSummaryService service = CreateService();
        service.JsonDataFilesWritten = 2;
        service.JsonDataFilesTotal = 2;
        service.GameStringFilesWritten = 1;
        service.GameStringFilesTotal = 1;
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("Files Written before the cancel:");
        _console.Output.Should().Contain(": [2/2]");
        _console.Output.Should().Contain(": [1/1]");
    }

    [TestMethod]
    public void PrintSummary_CancelledWithFailedDataFile_StillShowsWarning()
    {
        // arrange
        EmitColors();
        ResultSummaryService service = CreateService();
        service.JsonDataFilesWritten = 2;
        service.JsonDataFilesTotal = 3;
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("2/3");
        _console.Output.Should().NotContain(": [2/3]");
    }

    [TestMethod]
    public void PrintSummary_CancelledBeforeImagesWithImagesSelected_ShowsImagesNotStarted()
    {
        // arrange
        _rootOptions.ExtractImageOptions = ExtractImageOptions.HeroPortrait;
        ResultSummaryService service = CreateService();
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("images: not started");
        _console.Output.Should().NotContain("images: [0/0]");
    }

    [TestMethod]
    public void PrintSummary_CancelledWithNoImagesSelected_ShowsImageCount()
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("images: [0/0]");
        _console.Output.Should().NotContain("not started");
    }

    [TestMethod]
    public void PrintSummary_NotCancelledWithImagesSelectedAndNoImages_ShowsImageCount()
    {
        // arrange
        _rootOptions.ExtractImageOptions = ExtractImageOptions.HeroPortrait;
        ResultSummaryService service = CreateService();

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("images: [0/0]");
        _console.Output.Should().NotContain("not started");
    }

    [TestMethod]
    public void PrintSummary_CancelledDuringImagesWithoutFailures_ImageCountHasNoWarning()
    {
        // arrange
        EmitColors();
        _rootOptions.ExtractImageOptions = ExtractImageOptions.HeroPortrait;
        ResultSummaryService service = CreateService();
        service.AddSummaryImageItem("heroportraits", 148, 734);
        service.ImageFilesWritten = 148;
        service.ImageFilesTotal = 734;
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain(": [148/734]");
    }

    [TestMethod]
    public void PrintSummary_CancelledDuringImagesWithFailures_ImageCountHasWarning()
    {
        // arrange
        EmitColors();
        _rootOptions.ExtractImageOptions = ExtractImageOptions.HeroPortrait;
        ResultSummaryService service = CreateService();
        service.AddSummaryImageItem("heroportraits", 148, 734, failedCount: 3);
        service.ImageFilesWritten = 148;
        service.ImageFilesTotal = 734;
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("148/734");
        _console.Output.Should().NotContain(": [148/734]");
    }

    [TestMethod]
    [DataRow(0, "Total parsing time: 0s 0ms")]
    [DataRow(59_999, "Total parsing time: 59s 999ms")]
    [DataRow(60_000, "Total parsing time: 1m 0s 0ms")]
    [DataRow(4_505_067, "Total parsing time: 75m 5s 67ms")]
    public void PrintSummary_TotalParsingTime_ShowsMinutesOnlyFromOneMinute(int milliseconds, string expected)
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.TotalParsingTime = TimeSpan.FromMilliseconds(milliseconds);

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain(expected);
    }

    [TestMethod]
    public void PrintSummary_Cancelled_ShowsTotalParsingTime()
    {
        // arrange
        ResultSummaryService service = CreateService();
        service.TotalParsingTime = TimeSpan.FromMilliseconds(1_250);
        service.IsCancelled = true;

        // act
        service.PrintSummary();

        // assert
        _console.Output.Should().Contain("Total parsing time: 1s 250ms");
    }

    // with colors, a colored count has an escape sequence between the bracket and the count, and a plain one does not
    private void EmitColors()
    {
        _console.EmitAnsiSequences = true;
        _console.Profile.Capabilities.ColorSystem = ColorSystem.TrueColor;
    }

    private ResultSummaryService CreateService() => new(_logger, _options, _console);
}
