using Spectre.Console;

namespace HeroesDataParser.Infrastructure.Tests;

[TestClass]
public class ResultSummaryServiceTests
{
    private readonly ILogger<ResultSummaryService> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly TestConsole _console;

    public ResultSummaryServiceTests()
    {
        _logger = Substitute.For<ILogger<ResultSummaryService>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _options.Value.Returns(new RootOptions());
        _console = new TestConsole();
        _console.Profile.Width = 120;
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

    private ResultSummaryService CreateService() => new(_logger, _options, _console);
}
