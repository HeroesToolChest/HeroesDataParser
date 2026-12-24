using NSubstitute.Core;
using Spectre.Console;

namespace HeroesDataParser.Infrastructure.Extractors.Tests;

[TestClass]
public class DataExtractorServiceTests
{
    private const string BannerDataObjectType = "Banner";

    private readonly ILogger<DataExtractorService> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly TestConsole _console;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IParsingConfigurationService _parsingConfigurationService;
    private readonly IResultSummaryService _resultSummaryService;
    private readonly IDataParser<Banner> _bannerParser;

    private readonly HeroesLoader _heroesLoader;

    public DataExtractorServiceTests()
    {
        _logger = Substitute.For<ILogger<DataExtractorService>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _options.Value.Returns(new RootOptions()
        {
            Threads = -1,
            CurrentLocale = StormLocale.ENUS,
        });
        _console = new TestConsole();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _parsingConfigurationService = Substitute.For<IParsingConfigurationService>();
        _resultSummaryService = Substitute.For<IResultSummaryService>();
        _bannerParser = Substitute.For<IDataParser<Banner>>();

        // three banners, added out of order
        _heroesLoader = HeroesLoader.LoadWithEmpty();
        _heroesLoader.LoadCustomMod(new ManualModLoader("banners")
            .AddElements("<CBanner id=\"BannerC\" /><CBanner id=\"BannerA\" /><CBanner id=\"BannerB\" />"));

        _heroesStormLoaderService.HeroesLoader.Returns(_heroesLoader);

        // allow every item
        _parsingConfigurationService.FilterAllowedItems(Arg.Any<string>(), Arg.Any<IEnumerable<string>>())
            .Returns(callInfo => callInfo.ArgAt<IEnumerable<string>>(1));

        _bannerParser.DataObjectType.Returns(BannerDataObjectType);
        _bannerParser.Parse(Arg.Any<string>()).Returns(callInfo => new Banner(callInfo.Arg<string>()));
    }

    [TestMethod]
    public void Extract_AllItemsParsed_ReturnsItemsSortedByIdAndAddsSummary()
    {
        // arrange
        DataExtractorService service = CreateService();

        // act
        SortedDictionary<string, Banner> banners = service.Extract<Banner, IDataParser<Banner>>(_bannerParser);

        // assert
        banners.Keys.Should().ContainInConsecutiveOrder("BannerA", "BannerB", "BannerC")
            .And.HaveCount(3);
        _resultSummaryService.Received(1).AddSummaryDataItem(BannerDataObjectType, 3, 3, StormLocale.ENUS, null);
        _console.Output.Should().Contain("[enus|(base)] Parsing 'Banner' data...3 / 3");
    }

    [TestMethod]
    public void Extract_HasMapAndMapDetails_OutputIsTaggedWithTheUntranslatedMapTitle()
    {
        // arrange
        Map map = new("Alterac Pass")
        {
            Name = new GameStringText("La passe d'Alterac", StormLocale.FRFR),
        };

        _options.Value.CurrentLocale = StormLocale.FRFR;
        _options.Value.ShowMapDetails = true;

        DataExtractorService service = CreateService();

        // act
        service.Extract<Banner, IDataParser<Banner>>(_bannerParser, map);

        // assert
        _console.Output.Should().Contain("[frfr|Alterac Pass] Parsing 'Banner' data...3 / 3");
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Extract_HasMapAndNoMapDetails_NothingIsDisplayed(bool hasItems)
    {
        // arrange
        if (!hasItems)
        {
            _parsingConfigurationService.FilterAllowedItems(Arg.Any<string>(), Arg.Any<IEnumerable<string>>())
                .Returns(Array.Empty<string>());
        }

        DataExtractorService service = CreateService();

        // act
        service.Extract<Banner, IDataParser<Banner>>(_bannerParser, new Map("Alterac Pass"));

        // assert
        _console.Output.Should().BeEmpty();
        _resultSummaryService.Received(hasItems ? 1 : 0).AddSummaryDataItem(BannerDataObjectType, 3, 3, StormLocale.ENUS, "Alterac Pass");
    }

    [TestMethod]
    public void Extract_ParserReturnsNull_ItemIsNotCountedInTheTotal()
    {
        // arrange
        _bannerParser.Parse("BannerB").Returns((Banner?)null);

        DataExtractorService service = CreateService();

        // act
        SortedDictionary<string, Banner> banners = service.Extract<Banner, IDataParser<Banner>>(_bannerParser);

        // assert
        banners.Keys.Should().BeEquivalentTo(["BannerA", "BannerC"]);
        _resultSummaryService.Received(1).AddSummaryDataItem(BannerDataObjectType, 2, 2, StormLocale.ENUS, null);
        _console.Output.Should().Contain("2 / 2");
    }

    [TestMethod]
    public void Extract_ParserThrows_OtherItemsParsedAndItemIsCountedInTheTotal()
    {
        // arrange
        _bannerParser.Parse("BannerB").Returns(_ => throw new InvalidOperationException("test error"));

        DataExtractorService service = CreateService();

        // act
        SortedDictionary<string, Banner> banners = service.Extract<Banner, IDataParser<Banner>>(_bannerParser);

        // assert
        banners.Keys.Should().BeEquivalentTo(["BannerA", "BannerC"]);
        _resultSummaryService.Received(1).AddSummaryDataItem(BannerDataObjectType, 2, 3, StormLocale.ENUS, null);
        _console.Output.Should().Contain("2 / 3");

        List<ICall> errorLogCalls = GetLogCalls(LogLevel.Error);
        errorLogCalls.Should().ContainSingle();
        errorLogCalls[0].GetArguments()[3].Should().BeOfType<InvalidOperationException>();
        errorLogCalls[0].GetArguments()[2]!.ToString().Should().Contain("BannerB");
    }

    [TestMethod]
    public void Extract_DuplicateElementId_DuplicateIsDroppedAndWarningLogged()
    {
        // arrange
        // BannerC parses into an element with the id of BannerA
        _bannerParser.Parse("BannerC").Returns(new Banner("BannerA"));

        DataExtractorService service = CreateService();

        // act
        SortedDictionary<string, Banner> banners = service.Extract<Banner, IDataParser<Banner>>(_bannerParser);

        // assert
        banners.Keys.Should().BeEquivalentTo(["BannerA", "BannerB"]);
        _resultSummaryService.Received(1).AddSummaryDataItem(BannerDataObjectType, 2, 3, StormLocale.ENUS, null);

        List<ICall> warningLogCalls = GetLogCalls(LogLevel.Warning);
        warningLogCalls.Should().ContainSingle();
        warningLogCalls[0].GetArguments()[2]!.ToString().Should().Be("Duplicate id BannerA for data object type Banner, not adding");
    }

    [TestMethod]
    public void Extract_ItemNotAllowed_ItemIsNotParsed()
    {
        // arrange
        _parsingConfigurationService.FilterAllowedItems(Arg.Any<string>(), Arg.Any<IEnumerable<string>>())
            .Returns(callInfo => callInfo.ArgAt<IEnumerable<string>>(1).Where(x => x != "BannerB"));

        DataExtractorService service = CreateService();

        // act
        SortedDictionary<string, Banner> banners = service.Extract<Banner, IDataParser<Banner>>(_bannerParser);

        // assert
        banners.Keys.Should().BeEquivalentTo(["BannerA", "BannerC"]);
        _bannerParser.DidNotReceive().Parse("BannerB");
        _parsingConfigurationService.Received(1).FilterAllowedItems(nameof(Banner), Arg.Any<IEnumerable<string>>());
        _resultSummaryService.Received(1).AddSummaryDataItem(BannerDataObjectType, 2, 2, StormLocale.ENUS, null);
    }

    [TestMethod]
    public void Extract_ItemFilter_IsRunOnlyOnce()
    {
        // arrange
        int filteredCount = 0;

        _parsingConfigurationService.FilterAllowedItems(Arg.Any<string>(), Arg.Any<IEnumerable<string>>())
            .Returns(callInfo => callInfo.ArgAt<IEnumerable<string>>(1).Select(x =>
            {
                Interlocked.Increment(ref filteredCount);
                return x;
            }));

        // a logger that formats its messages, so the debug log of the item ids goes through the items, as a real logger does
        DataExtractorService service = CreateService(new FormattingLogger());

        // act
        _ = service.Extract<Banner, IDataParser<Banner>>(_bannerParser);

        // assert
        filteredCount.Should().Be(3);
    }

    [TestMethod]
    public void Extract_NoItems_NoSummaryAdded()
    {
        // arrange
        _parsingConfigurationService.FilterAllowedItems(Arg.Any<string>(), Arg.Any<IEnumerable<string>>())
            .Returns(Array.Empty<string>());

        DataExtractorService service = CreateService();

        // act
        SortedDictionary<string, Banner> banners = service.Extract<Banner, IDataParser<Banner>>(_bannerParser);

        // assert
        banners.Should().BeEmpty();
        _bannerParser.DidNotReceive().Parse(Arg.Any<string>());
        _resultSummaryService.DidNotReceive().AddSummaryDataItem(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<StormLocale>(), Arg.Any<string?>());
        _console.Output.ReplaceLineEndings("\n").Should().Be("[enus|(base)] Parsing 'Banner' data...No items found to parse\n");
    }

    [TestMethod]
    public void Extract_WithMap_SummaryHasTheUntranslatedMapTitle()
    {
        // arrange
        Map map = new("Map One")
        {
            Name = new GameStringText("Carte Un", StormLocale.FRFR),
        };

        DataExtractorService service = CreateService();

        // act
        _ = service.Extract<Banner, IDataParser<Banner>>(_bannerParser, map);

        // assert
        _resultSummaryService.Received(1).AddSummaryDataItem(BannerDataObjectType, 3, 3, StormLocale.ENUS, "Map One");
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    public void Extract_ThreadsGiven_ParsesNoMoreThanThreadsAtOnce(int threads)
    {
        // arrange
        _options.Value.Threads = threads;

        string elements = string.Concat(Enumerable.Range(0, 20).Select(x => $"<CBanner id=\"Parallel{x:00}\" />"));

        HeroesLoader parallelHeroesLoader = HeroesLoader.LoadWithEmpty();
        parallelHeroesLoader.LoadCustomMod(new ManualModLoader("parallel banners").AddElements(elements));

        _heroesStormLoaderService.HeroesLoader.Returns(parallelHeroesLoader);

        int runningCount = 0;
        int maxRunningCount = 0;

        _bannerParser.Parse(Arg.Any<string>()).Returns(callInfo =>
        {
            int running = Interlocked.Increment(ref runningCount);
            InterlockedMax(ref maxRunningCount, running);

            Thread.Sleep(10);

            Interlocked.Decrement(ref runningCount);

            return new Banner(callInfo.Arg<string>());
        });

        DataExtractorService service = CreateService();

        // act
        SortedDictionary<string, Banner> banners = service.Extract<Banner, IDataParser<Banner>>(_bannerParser);

        // assert
        banners.Should().HaveCount(20);
        maxRunningCount.Should().BeInRange(1, threads);
        _resultSummaryService.Received(1).AddSummaryDataItem(BannerDataObjectType, 20, 20, StormLocale.ENUS, null);
    }

    [TestMethod]
    public void ExtractAbilLinks_Parsed_ReturnsAbilLinksAndAddsSummary()
    {
        // arrange
        IAbilLinkParser abilLinkParser = Substitute.For<IAbilLinkParser>();
        abilLinkParser.DataObjectType.Returns("AbilLink");
        abilLinkParser.Parse().Returns(new SortedDictionary<int, string>()
        {
            [1] = "AbilOne",
            [2] = "AbilTwo",
        });

        DataExtractorService service = CreateService();

        // act
        SortedDictionary<int, string> idsByAbilLink = service.ExtractAbilLinks(abilLinkParser);

        // assert
        idsByAbilLink.Should().HaveCount(2);
        _resultSummaryService.Received(1).AddSummaryDataItem("AbilLink", 2, 2, StormLocale.ENUS, null);
        _console.Output.Should().Contain("[enus|(base)] Parsing 'AbilLink' data...2 / 2");
    }

    [TestMethod]
    public void ExtractAbilLinks_ParserThrows_ReturnsEmptyAndNoSummaryAdded()
    {
        // arrange
        IAbilLinkParser abilLinkParser = Substitute.For<IAbilLinkParser>();
        abilLinkParser.DataObjectType.Returns("AbilLink");
        abilLinkParser.Parse().Returns(_ => throw new InvalidOperationException("test error"));

        DataExtractorService service = CreateService();

        // act
        SortedDictionary<int, string> idsByAbilLink = service.ExtractAbilLinks(abilLinkParser);

        // assert
        idsByAbilLink.Should().BeEmpty();
        GetLogCalls(LogLevel.Error).Should().ContainSingle();
        _resultSummaryService.DidNotReceive().AddSummaryDataItem(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<StormLocale>(), Arg.Any<string?>());
        _console.Output.Should().Contain("No items found to parse");
    }

    private static void InterlockedMax(ref int location, int value)
    {
        int current = Volatile.Read(ref location);

        while (value > current)
        {
            int previous = Interlocked.CompareExchange(ref location, value, current);
            if (previous == current)
                return;

            current = previous;
        }
    }

    // the calls of ILogger.Log<TState> at the level, the arguments are the level, event id, state (the message), exception and formatter
    private List<ICall> GetLogCalls(LogLevel logLevel) =>
        [.. _logger.ReceivedCalls().Where(x => x.GetMethodInfo().Name == nameof(ILogger.Log) && x.GetArguments()[0] is LogLevel level && level == logLevel)];

    private DataExtractorService CreateService(ILogger<DataExtractorService>? logger = null) => new(
        logger ?? _logger,
        _options,
        _console,
        _heroesStormLoaderService,
        _parsingConfigurationService,
        _resultSummaryService);

    // formats every message, which goes through the items of an enumerable argument
    private sealed class FormattingLogger : ILogger<DataExtractorService>
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            _ = formatter(state, exception);
        }
    }
}
