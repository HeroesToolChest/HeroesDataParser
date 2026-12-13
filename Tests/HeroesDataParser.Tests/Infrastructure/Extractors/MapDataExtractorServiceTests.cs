using Spectre.Console;

namespace HeroesDataParser.Infrastructure.Extractors.Tests;

[TestClass]
public class MapDataExtractorServiceTests
{
    private readonly ILogger<MapDataExtractorService> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly IAnsiConsole _console;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IDataParser<Map> _mapDataParser;
    private readonly IResultSummaryService _resultSummaryService;

    private readonly HeroesLoader _heroesLoader;

    public MapDataExtractorServiceTests()
    {
        _logger = Substitute.For<ILogger<MapDataExtractorService>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _options.Value.Returns(new RootOptions());
        _console = new TestConsole();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _mapDataParser = Substitute.For<IDataParser<Map>>();
        _resultSummaryService = Substitute.For<IResultSummaryService>();

        // two custom maps without map files, which load no data
        _heroesLoader = HeroesLoader.LoadWithEmpty();
        _heroesLoader.LoadCustomMod(new ManualModLoader("maps")
            .AddStormMaps(
            [
                CreateStormMap("Map One"),
                CreateStormMap("Map Two"),
            ]));

        _heroesStormLoaderService.HeroesLoader.Returns(_heroesLoader);

        _mapDataParser.Parse(Arg.Any<string>()).Returns(callInfo => new Map(callInfo.Arg<string>()));
    }

    [TestMethod]
    public async Task Extract_NotCancelled_ParsesEveryMapAndUnloadsTheLastOne()
    {
        // arrange
        MapDataExtractorService service = CreateService();

        // act
        SortedDictionary<string, Map> maps = await service.Extract(_ => Task.CompletedTask);

        // assert
        maps.Keys.Should().BeEquivalentTo(["Map One", "Map Two"]);
        _heroesLoader.LoadedMapTitle.Should().BeNull();
    }

    [TestMethod]
    public async Task Extract_CancelledDuringFirstMap_DoesNotLoadNextMapAndUnloadsTheMap()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();

        string? loadedMapTitleWhenCancelled = null;

        MapDataExtractorService service = CreateService();

        // act
        Func<Task> act = () => service.Extract(
            _ =>
            {
                loadedMapTitleWhenCancelled = _heroesLoader.LoadedMapTitle;
                cancellationTokenSource.Cancel();

                return Task.CompletedTask;
            },
            cancellationTokenSource.Token);

        // assert
        await act.Should().ThrowAsync<OperationCanceledException>();

        loadedMapTitleWhenCancelled.Should().Be("Map One");
        _mapDataParser.Received(1).Parse("Map One");
        _mapDataParser.DidNotReceive().Parse("Map Two");
        _heroesLoader.LoadedMapTitle.Should().BeNull();
        _resultSummaryService.DidNotReceive().AddSummaryDataItem(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<StormLocale>(), Arg.Any<string?>());
    }

    [TestMethod]
    public async Task Extract_AlreadyCancelled_LoadsNoMap()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();
        cancellationTokenSource.Cancel();

        MapDataExtractorService service = CreateService();

        // act
        Func<Task> act = () => service.Extract(_ => Task.CompletedTask, cancellationTokenSource.Token);

        // assert
        await act.Should().ThrowAsync<OperationCanceledException>();

        _mapDataParser.DidNotReceive().Parse(Arg.Any<string>());
        _heroesLoader.LoadedMapTitle.Should().BeNull();
    }

    private static StormMap CreateStormMap(string name)
    {
        string id = name.Replace(" ", string.Empty, StringComparison.Ordinal);

        return new StormMap
        {
            Name = name,
            MapId = id,
            MapLink = id,
            MapSize = new(100, 100),
            NameByLocale = new Dictionary<StormLocale, string>
            {
                [StormLocale.ENUS] = name,
            },
            LoadingScreenImagePath = Path.Join("Assets", "Textures", "test-default.dds"),
            LayoutFilePath = "TestLayoutFiles/NonExists.StormLayout",
            LayoutLoadingScreenFrame = "ScreenMapLoading",
            ReplayPreviewImagePath = Path.Join("Textures", "test-default.dds"),
            S2MAFilePath = $"Maps/{id}/{id}.s2ma",
            S2MVFilePath = $"Maps/{id}/{id}.s2mv",
        };
    }

    private MapDataExtractorService CreateService() => new(
        _logger,
        _options,
        _console,
        _heroesStormLoaderService,
        _mapDataParser,
        _resultSummaryService);
}
