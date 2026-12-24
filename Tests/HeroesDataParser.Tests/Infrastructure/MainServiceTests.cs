using Spectre.Console;

namespace HeroesDataParser.Infrastructure.Tests;

[TestClass]
public class MainServiceTests
{
    private readonly ILogger<MainService> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly IAnsiConsole _console;
    private readonly IMainLocalePreProcessor _mainLocalePreProcess;
    private readonly IMainLocaleProcessor _mainLocaleProcess;
    private readonly IImageWriterService _imageWriterService;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IResultSummaryService _resultSummaryService;

    private readonly RootOptions _rootOptions;

    public MainServiceTests()
    {
        _logger = Substitute.For<ILogger<MainService>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _console = new TestConsole();
        _mainLocalePreProcess = Substitute.For<IMainLocalePreProcessor>();
        _mainLocaleProcess = Substitute.For<IMainLocaleProcessor>();
        _imageWriterService = Substitute.For<IImageWriterService>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _resultSummaryService = Substitute.For<IResultSummaryService>();

        _rootOptions = new RootOptions();
        _options.Value.Returns(_rootOptions);

        HeroesLoader heroesStormLoader = HeroesLoader.LoadWithEmpty();
        _heroesStormLoaderService.HeroesLoader.Returns(heroesStormLoader);
    }

    [TestMethod]
    public async Task Start_NoLocalizations_ShouldOnlyWriteImages()
    {
        // arrange
        _rootOptions.Localizations = [];
        MainService service = CreateService();

        // act
        await service.Start();

        // assert
        _mainLocalePreProcess.DidNotReceive().Run();
        await _mainLocaleProcess.DidNotReceive().Run(Arg.Any<CancellationToken>());
        await _imageWriterService.Received(1).Write();
    }

    [TestMethod]
    public async Task Start_SingleLocale_ShouldProcessOnce()
    {
        // arrange
        _rootOptions.Localizations = [StormLocale.ENUS];
        MainService service = CreateService();

        // act
        await service.Start();

        // assert
        _mainLocalePreProcess.Received(1).Run();
        await _mainLocaleProcess.Received(1).Run();
        await _imageWriterService.Received(1).Write();
        _rootOptions.CurrentLocale.Should().Be(StormLocale.ENUS);
        _resultSummaryService.DidNotReceive().IsCancelled = true;
    }

    [TestMethod]
    public async Task Start_MultipleLocales_ShouldProcessEach()
    {
        // arrange
        _rootOptions.Localizations = [StormLocale.ENUS, StormLocale.DEDE, StormLocale.KOKR];
        MainService service = CreateService();

        // act
        await service.Start();

        // assert
        _mainLocalePreProcess.Received(3).Run();
        await _mainLocaleProcess.Received(3).Run();
        await _imageWriterService.Received(1).Write();
    }

    [TestMethod]
    public async Task Start_MultipleLocales_BlankLineBeforeEveryLocaleHeaderButTheFirst()
    {
        // arrange
        _rootOptions.Localizations = [StormLocale.ENUS, StormLocale.DEDE, StormLocale.KOKR];
        MainService service = CreateService();

        // act
        await service.Start();

        // assert
        string output = ((TestConsole)_console).Output.ReplaceLineEndings("\n");

        output.Should().StartWith("── [ Locale: ENUS ... 1 of 3 ]")
            .And.Contain("\n\n── [ Locale: DEDE ... 2 of 3 ]")
            .And.Contain("\n\n── [ Locale: KOKR ... 3 of 3 ]");
    }

    [TestMethod]
    public async Task Start_LocalizedTextExtract_ShouldSetIsLocalizedExtractFirstRunThenClear()
    {
        // arrange
        _rootOptions.LocalizedText = LocalizedTextOption.Extract;
        _rootOptions.Localizations = [StormLocale.ENUS, StormLocale.DEDE];
        MainService service = CreateService();

        // act
        await service.Start();

        // assert
        _rootOptions.IsLocalizedExtractFirstRun.Should().BeFalse();
    }

    [TestMethod]
    public async Task Start_LocalizedTextNotExtract_ShouldNotSetFirstRun()
    {
        // arrange
        _rootOptions.LocalizedText = LocalizedTextOption.None;
        _rootOptions.IsLocalizedExtractFirstRun = false;
        _rootOptions.Localizations = [StormLocale.ENUS];
        MainService service = CreateService();

        // act
        await service.Start();

        // assert
        _rootOptions.IsLocalizedExtractFirstRun.Should().BeFalse();
    }

    [TestMethod]
    public async Task Start_MultipleLocales_CurrentLocaleShouldBeLastLocale()
    {
        // arrange
        _rootOptions.Localizations = [StormLocale.ENUS, StormLocale.DEDE, StormLocale.KOKR];
        MainService service = CreateService();

        // act
        await service.Start();

        // assert
        _rootOptions.CurrentLocale.Should().Be(StormLocale.KOKR);
    }

    [TestMethod]
    public async Task Start_AlreadyCancelled_ProcessesNoLocaleAndWritesNoImages()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();
        cancellationTokenSource.Cancel();

        _rootOptions.Localizations = [StormLocale.ENUS];
        MainService service = CreateService();

        // act
        await service.Start(cancellationTokenSource.Token);

        // assert
        _mainLocalePreProcess.DidNotReceive().Run();
        await _mainLocaleProcess.DidNotReceive().Run(Arg.Any<CancellationToken>());
        await _imageWriterService.DidNotReceive().Write(Arg.Any<CancellationToken>());
        ((TestConsole)_console).Output.Should().Contain("Data parsing cancelled");
        _resultSummaryService.Received(1).IsCancelled = true;
    }

    [TestMethod]
    public async Task Start_CancelledBeforeGameStringsLoad_StopsLoadingGameStrings()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();

        _rootOptions.Localizations = [StormLocale.ENUS];

        // runs after the check at the top of the locale, so only the token given to the gamestrings load sees the cancel
        _mainLocalePreProcess.When(x => x.Run()).Do(_ => cancellationTokenSource.Cancel());

        MainService service = CreateService();

        // act
        await service.Start(cancellationTokenSource.Token);

        // assert
        ((TestConsole)_console).Output.Should().Contain("Loading gamestrings...");
        ((TestConsole)_console).Output.Should().NotContain("text files");
        await _mainLocaleProcess.DidNotReceive().Run(Arg.Any<CancellationToken>());
        _resultSummaryService.Received(1).IsCancelled = true;
    }

    [TestMethod]
    public async Task Start_CancelledDuringLocale_StopsBeforeNextLocaleAndWritesNoImages()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();
        CancellationToken cancellationToken = cancellationTokenSource.Token;

        _rootOptions.Localizations = [StormLocale.ENUS, StormLocale.DEDE];

        _mainLocaleProcess.Run(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            cancellationTokenSource.Cancel();
            return Task.CompletedTask;
        });

        MainService service = CreateService();

        // act
        await service.Start(cancellationToken);

        // assert
        await _mainLocaleProcess.Received(1).Run(cancellationToken);
        _rootOptions.CurrentLocale.Should().Be(StormLocale.ENUS);
        await _imageWriterService.DidNotReceive().Write(Arg.Any<CancellationToken>());
        ((TestConsole)_console).Output.Should().Contain("Data parsing cancelled");
        _resultSummaryService.Received(1).IsCancelled = true;
    }

    [TestMethod]
    public async Task Start_Completed_TotalParsingTimeIncludesLocalesAndImages()
    {
        // arrange
        _rootOptions.Localizations = [StormLocale.ENUS];

        _mainLocaleProcess.Run(Arg.Any<CancellationToken>()).Returns(_ => Task.Delay(100));
        _imageWriterService.Write(Arg.Any<CancellationToken>()).Returns(_ => Task.Delay(100));

        MainService service = CreateService();

        // act
        await service.Start();

        // assert, a delay can end slightly early, but one of them alone is well below this
        _resultSummaryService.TotalParsingTime.Should().BeGreaterThan(TimeSpan.FromMilliseconds(150));
    }

    [TestMethod]
    public async Task Start_CancelledDuringLocale_SetsTotalParsingTime()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();

        _rootOptions.Localizations = [StormLocale.ENUS, StormLocale.DEDE];

        _mainLocaleProcess.Run(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            cancellationTokenSource.Cancel();
            return Task.CompletedTask;
        });

        MainService service = CreateService();

        // act
        await service.Start(cancellationTokenSource.Token);

        // assert
        _resultSummaryService.TotalParsingTime.Should().BePositive();
    }

    [TestMethod]
    public async Task Start_OperationCanceledExceptionWithoutCancellation_IsNotTreatedAsCancelled()
    {
        // arrange
        _rootOptions.Localizations = [StormLocale.ENUS];

        _mainLocaleProcess.Run(Arg.Any<CancellationToken>()).Returns(Task.FromException(new TaskCanceledException("timed out")));

        MainService service = CreateService();

        // act
        Func<Task> act = () => service.Start();

        // assert
        await act.Should().ThrowAsync<TaskCanceledException>().WithMessage("timed out");
        await _imageWriterService.DidNotReceive().Write(Arg.Any<CancellationToken>());
    }

    private MainService CreateService() => new(
        _logger,
        _options,
        _console,
        _mainLocalePreProcess,
        _mainLocaleProcess,
        _imageWriterService,
        _heroesStormLoaderService,
        _resultSummaryService);
}